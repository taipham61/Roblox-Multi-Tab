using RobloxAccountManager.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace RobloxAccountManager.Services
{
    public static class StorageService
    {
        private static readonly byte[] MagicHeader = Encoding.ASCII.GetBytes("RAMX64\x01");
        private const byte ModeDpapi = 0x01;
        private const byte ModePassword = 0x02;
        private const int SaltSize = 16;
        private const int IvSize = 16;
        private const int KeySize = 32;
        private const int MacSize = 32;
        private const int Pbkdf2Iterations = 150000;

        private static readonly byte[] DpapiEntropy = Encoding.UTF8.GetBytes("RAMX64::Vietnam::DPAPI::v1");
        private static readonly object FileLock = new object();

        public static string BaseDir => AppDomain.CurrentDomain.BaseDirectory;
        public static string SettingsPath => Path.Combine(BaseDir, "settings.json");
        public static string AccountsPath => Path.Combine(BaseDir, "accounts.dat");
        public static string BackupPath => Path.Combine(BaseDir, "accounts.dat.bak");

        private static JavaScriptSerializer CreateSerializer() => new JavaScriptSerializer { MaxJsonLength = 50 * 1024 * 1024 };

        public static AppSettings LoadSettings()
        {
            lock (FileLock)
            {
                try
                {
                    if (File.Exists(SettingsPath))
                    {
                        string json = File.ReadAllText(SettingsPath, Encoding.UTF8);
                        var loaded = CreateSerializer().Deserialize<AppSettings>(json);
                        if (loaded != null)
                        {
                            bool migrated = false;
                            if (loaded.ThemeSchemaVersion < 2)
                            {
                                if (loaded.IsDarkMode) loaded.ApplyDarkPreset();
                                else loaded.ApplyLightPreset();
                                migrated = true;
                            }
                            if (string.IsNullOrWhiteSpace(loaded.Language))
                            {
                                loaded.Language = "en";
                                migrated = true;
                            }
                            if (loaded.OptimizerSafetyVersion < 2)
                            {
                                if ((string.Equals(loaded.GraphicsPreset, "UltraAfk", StringComparison.OrdinalIgnoreCase) && loaded.MaxRamPerTabMb <= 300) ||
                                    (string.Equals(loaded.GraphicsPreset, "LowMultiTab", StringComparison.OrdinalIgnoreCase) && loaded.MaxRamPerTabMb <= 400))
                                {
                                    loaded.MaxRamPerTabMb = 0;
                                }
                                if (loaded.LaunchDelaySeconds == 5)
                                    loaded.LaunchDelaySeconds = 8;
                                loaded.OptimizerSafetyVersion = 2;
                                migrated = true;
                            }
                            if (loaded.OptimizerSafetyVersion < 3)
                            {
                                loaded.DirectJoin = false;
                                loaded.OptimizerSafetyVersion = 3;
                                migrated = true;
                            }
                            if (migrated)
                            {
                                try { File.WriteAllText(SettingsPath, CreateSerializer().Serialize(loaded), Encoding.UTF8); } catch { }
                            }
                            return loaded;
                        }
                    }
                }
                catch { }
                return new AppSettings();
            }
        }

        public static void SaveSettings(AppSettings settings)
        {
            if (settings == null) return;
            lock (FileLock)
            {
                try
                {
                    string json = CreateSerializer().Serialize(settings);
                    File.WriteAllText(SettingsPath, json, Encoding.UTF8);
                }
                catch { }
            }
        }

        public static bool IsPasswordProtected()
        {
            lock (FileLock)
            {
                if (!File.Exists(AccountsPath)) return false;
                try
                {
                    byte[] data = File.ReadAllBytes(AccountsPath);
                    if (data.Length < MagicHeader.Length + 1) return false;
                    return HasHeader(data) && data[MagicHeader.Length] == ModePassword;
                }
                catch { return false; }
            }
        }

        public static List<Account> LoadAccounts(string masterPassword = null)
        {
            lock (FileLock)
            {
                if (!File.Exists(AccountsPath))
                    return new List<Account>();

                byte[] data = File.ReadAllBytes(AccountsPath);
                if (data.Length == 0)
                    return new List<Account>();

                if (!HasHeader(data) || data.Length <= MagicHeader.Length)
                    throw new InvalidDataException(L.T("err.invalid_accounts_format"));

                byte mode = data[MagicHeader.Length];
                byte[] payload = new byte[data.Length - MagicHeader.Length - 1];
                Buffer.BlockCopy(data, MagicHeader.Length + 1, payload, 0, payload.Length);

                byte[] plainBytes;
                if (mode == ModeDpapi)
                {
                    plainBytes = DecryptWithDpapi(payload);
                }
                else if (mode == ModePassword)
                {
                    if (string.IsNullOrEmpty(masterPassword))
                        throw new CryptographicException(L.T("err.master_password_required"));
                    plainBytes = DecryptWithPassword(payload, masterPassword);
                }
                else
                {
                    throw new InvalidDataException(L.T("err.unsupported_encryption"));
                }

                string json = Encoding.UTF8.GetString(plainBytes);
                return CreateSerializer().Deserialize<List<Account>>(json) ?? new List<Account>();
            }
        }

        public static void SaveAccounts(List<Account> accounts, string masterPassword = null)
        {
            lock (FileLock)
            {
                string json = CreateSerializer().Serialize(accounts ?? new List<Account>());
                byte[] plainBytes = Encoding.UTF8.GetBytes(json);

                bool usePassword = !string.IsNullOrEmpty(masterPassword);
                byte mode = usePassword ? ModePassword : ModeDpapi;
                byte[] payload = usePassword ? EncryptWithPassword(plainBytes, masterPassword) : EncryptWithDpapi(plainBytes);

                byte[] output = new byte[MagicHeader.Length + 1 + payload.Length];
                Buffer.BlockCopy(MagicHeader, 0, output, 0, MagicHeader.Length);
                output[MagicHeader.Length] = mode;
                Buffer.BlockCopy(payload, 0, output, MagicHeader.Length + 1, payload.Length);

                if (File.Exists(AccountsPath) && accounts != null && accounts.Count > 0)
                {
                    try { File.Copy(AccountsPath, BackupPath, true); } catch { }
                }

                string tempPath = AccountsPath + ".tmp";
                File.WriteAllBytes(tempPath, output);
                if (File.Exists(AccountsPath))
                    File.Replace(tempPath, AccountsPath, null);
                else
                    File.Move(tempPath, AccountsPath);
            }
        }

        public static void SetMasterPassword(string newPassword, List<Account> accounts)
        {
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 4)
                throw new ArgumentException(L.T("err.password_too_short"));
            SaveAccounts(accounts, newPassword);
        }

        public static void ClearMasterPassword(List<Account> accounts)
        {
            SaveAccounts(accounts, null);
        }

        public static byte[] EncryptWithDpapi(byte[] plainBytes)
        {
            return ProtectedData.Protect(plainBytes, DpapiEntropy, DataProtectionScope.CurrentUser);
        }

        public static byte[] DecryptWithDpapi(byte[] protectedBytes)
        {
            return ProtectedData.Unprotect(protectedBytes, DpapiEntropy, DataProtectionScope.CurrentUser);
        }

        public static byte[] EncryptWithPassword(byte[] plainBytes, string password)
        {
            byte[] salt = new byte[SaltSize];
            byte[] iv = new byte[IvSize];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(salt);
                rng.GetBytes(iv);
            }

            DeriveKeys(password, salt, out byte[] encKey, out byte[] macKey);

            byte[] cipherBytes;
            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = encKey;
                aes.IV = iv;
                using var ms = new MemoryStream();
                using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                {
                    cs.Write(plainBytes, 0, plainBytes.Length);
                    cs.FlushFinalBlock();
                }
                cipherBytes = ms.ToArray();
            }

            // Encrypt-then-MAC: HMAC-SHA256 over salt || iv || cipher
            byte[] signed = new byte[SaltSize + IvSize + cipherBytes.Length];
            Buffer.BlockCopy(salt, 0, signed, 0, SaltSize);
            Buffer.BlockCopy(iv, 0, signed, SaltSize, IvSize);
            Buffer.BlockCopy(cipherBytes, 0, signed, SaltSize + IvSize, cipherBytes.Length);

            byte[] mac;
            using (var hmac = new HMACSHA256(macKey))
                mac = hmac.ComputeHash(signed);

            byte[] result = new byte[signed.Length + MacSize];
            Buffer.BlockCopy(signed, 0, result, 0, signed.Length);
            Buffer.BlockCopy(mac, 0, result, signed.Length, MacSize);
            return result;
        }

        public static byte[] DecryptWithPassword(byte[] blob, string password)
        {
            if (blob == null || blob.Length < SaltSize + IvSize + MacSize + 1)
                throw new CryptographicException(L.T("err.invalid_encrypted_data"));

            int signedLen = blob.Length - MacSize;
            byte[] signed = new byte[signedLen];
            byte[] storedMac = new byte[MacSize];
            Buffer.BlockCopy(blob, 0, signed, 0, signedLen);
            Buffer.BlockCopy(blob, signedLen, storedMac, 0, MacSize);

            byte[] salt = new byte[SaltSize];
            byte[] iv = new byte[IvSize];
            int cipherLen = signedLen - SaltSize - IvSize;
            byte[] cipherBytes = new byte[cipherLen];
            Buffer.BlockCopy(signed, 0, salt, 0, SaltSize);
            Buffer.BlockCopy(signed, SaltSize, iv, 0, IvSize);
            Buffer.BlockCopy(signed, SaltSize + IvSize, cipherBytes, 0, cipherLen);

            DeriveKeys(password, salt, out byte[] encKey, out byte[] macKey);

            byte[] computedMac;
            using (var hmac = new HMACSHA256(macKey))
                computedMac = hmac.ComputeHash(signed);

            if (!FixedTimeEquals(storedMac, computedMac))
                throw new CryptographicException(L.T("err.wrong_password_or_tampered"));

            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = encKey;
                aes.IV = iv;
                using var ms = new MemoryStream();
                using (var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Write))
                {
                    cs.Write(cipherBytes, 0, cipherBytes.Length);
                    cs.FlushFinalBlock();
                }
                return ms.ToArray();
            }
        }

        private static void DeriveKeys(string password, byte[] salt, out byte[] encKey, out byte[] macKey)
        {
            using var kdf = new Rfc2898DeriveBytes(password, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256);
            encKey = kdf.GetBytes(KeySize);
            macKey = kdf.GetBytes(KeySize);
        }

        private static bool HasHeader(byte[] data)
        {
            if (data.Length < MagicHeader.Length) return false;
            return data.Take(MagicHeader.Length).SequenceEqual(MagicHeader);
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}
