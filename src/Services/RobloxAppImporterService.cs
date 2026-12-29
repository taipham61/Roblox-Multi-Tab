using RobloxAccountManager.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace RobloxAccountManager.Services
{
    public static class RobloxAppImporterService
    {
        public static string GetRobloxCookiesFilePath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Roblox\LocalStorage\RobloxCookies.dat");
        }

        public static List<string> ReadTokensFromRobloxCookiesFile(string filePath = null)
        {
            var results = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            string path = string.IsNullOrEmpty(filePath) ? GetRobloxCookiesFilePath() : filePath;

            if (!File.Exists(path))
                return results;

            try
            {
                string content;
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var sr = new StreamReader(fs, Encoding.UTF8))
                {
                    content = sr.ReadToEnd();
                }

                Match m = Regex.Match(content, @"""CookiesData""\s*:\s*""([^""]+)""");
                if (!m.Success) return results;

                byte[] blob = Convert.FromBase64String(m.Groups[1].Value);
                byte[] plain = ProtectedData.Unprotect(blob, null, DataProtectionScope.CurrentUser);
                string text = Encoding.UTF8.GetString(plain);

                foreach (Match cm in Regex.Matches(text, @"\.ROBLOSECURITY\t([^\s;""]+)"))
                {
                    string tok = RobloxApiService.ExtractRobloSecurityToken(cm.Groups[1].Value);
                    if (!string.IsNullOrEmpty(tok) && seen.Add(tok))
                        results.Add(tok);
                }

                foreach (Match wm in Regex.Matches(text, @"(_\|WARNING:-DO-NOT-SHARE-THIS\.[^;\s""'<>]+)"))
                {
                    string tok = RobloxApiService.ExtractRobloSecurityToken(wm.Groups[1].Value);
                    if (!string.IsNullOrEmpty(tok) && seen.Add(tok))
                        results.Add(tok);
                }
            }
            catch { }

            return results;
        }

        public static async Task<(List<Account> accounts, string message)> ImportExistingFromRobloxAppAsync()
        {
            var added = new List<Account>();
            try
            {
                MultiInstanceService.PauseCookiesLock();
                List<string> tokens = ReadTokensFromRobloxCookiesFile();
                if (tokens.Count == 0)
                    return (added, L.T("importer.no_session"));

                foreach (string tok in tokens)
                {
                    var (ok, uid, uname, display, _) = await RobloxApiService.ValidateCookieAsync(tok);
                    if (ok)
                    {
                        var acc = new Account
                        {
                            UserId = uid,
                            Username = uname,
                            DisplayName = display,
                            SecurityToken = tok,
                            LastUsed = DateTime.Now
                        };
                        acc.EnsureBrowserTrackerId();
                        added.Add(acc);
                    }
                }

                if (added.Count > 0)
                    return (added, L.F("importer.success_fmt", added.Count, string.Join(", ", added.Select(a => a.Username))));

                return (added, L.T("importer.expired"));
            }
            finally
            {
                MultiInstanceService.ResumeCookiesLock();
            }
        }

        public static Task<Account> LoginNewAccountViaRobloxAppAsync(CancellationToken token = default)
        {
            return LoginNewAccountViaRobloxAppAsync(null, token);
        }

        public static async Task<Account> LoginNewAccountViaRobloxAppAsync(AppSettings settings, CancellationToken token = default)
        {
            string exe = string.Empty;
            if (settings != null && !string.Equals(settings.RobloxClientMode, "Vng", StringComparison.OrdinalIgnoreCase))
            {
                string preferred = RobloxLauncherService.ResolveRobloxExecutablePath(settings);
                if (!string.IsNullOrEmpty(preferred) && File.Exists(preferred) &&
                    preferred.IndexOf("RobloxPCVNG", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    exe = preferred;
                }
            }
            if (string.IsNullOrEmpty(exe))
                exe = RobloxLauncherService.ResolveRobloxExecutablePath(null);
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
                throw new FileNotFoundException(L.T("launch.global_exe_not_found"));

            string cookiesPath = GetRobloxCookiesFilePath();
            byte[] backup = null;
            bool deletedExisting = false;
            var previousTokens = new HashSet<string>(StringComparer.Ordinal);
            var rejectedTokens = new HashSet<string>(StringComparer.Ordinal);
            Account newAcc = null;

            try
            {
                // Pause cookies file lock FIRST so BackgroundSweep cannot re-lock/truncate RobloxCookies.dat during login
                MultiInstanceService.PauseCookiesLock();
                await MultiInstanceService.PrepareForLaunchAsync(token);

                if (File.Exists(cookiesPath))
                {
                    try
                    {
                        if (new FileInfo(cookiesPath).Length > 0)
                            backup = File.ReadAllBytes(cookiesPath);
                    }
                    catch { }
                    foreach (string t in ReadTokensFromRobloxCookiesFile(cookiesPath))
                        previousTokens.Add(t);
                    try
                    {
                        File.Delete(cookiesPath);
                        deletedExisting = true;
                    }
                    catch { }
                }

                HashSet<int> beforePids = MultiInstanceService.SnapshotRobloxPids();
                DateTime launchTimeUtc = DateTime.UtcNow;

                var psi = new ProcessStartInfo(exe, "--app")
                {
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(exe)
                };

                using Process proc = Process.Start(psi);
                if (proc == null) return null;

                Process activeProc = proc;
                bool ownsReplacement = false;

                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        if (activeProc.HasExited)
                        {
                            // If Roblox spawned a replacement process shortly after launch, follow it
                            if ((DateTime.UtcNow - launchTimeUtc).TotalSeconds < 20)
                            {
                                await Task.Delay(500, token);
                                Process replacement = null;
                                foreach (Process p in Process.GetProcessesByName("RobloxPlayerBeta"))
                                {
                                    if (!beforePids.Contains(p.Id) && p.Id != activeProc.Id)
                                    {
                                        replacement = p;
                                        break;
                                    }
                                    p.Dispose();
                                }
                                if (replacement != null)
                                {
                                    if (ownsReplacement) activeProc.Dispose();
                                    activeProc = replacement;
                                    ownsReplacement = true;
                                    continue;
                                }
                            }
                            break;
                        }

                        await Task.Delay(800, token);
                        var current = ReadTokensFromRobloxCookiesFile(cookiesPath);
                        string candidate = deletedExisting
                            ? current.FirstOrDefault(t => !string.IsNullOrEmpty(t) && !rejectedTokens.Contains(t))
                            : current.FirstOrDefault(t => !string.IsNullOrEmpty(t) && !previousTokens.Contains(t) && !rejectedTokens.Contains(t));

                        if (string.IsNullOrEmpty(candidate)) continue;

                        await Task.Delay(600, token);
                        var (ok, uid, uname, display, _) = await RobloxApiService.ValidateCookieAsync(candidate);
                        if (ok)
                        {
                            newAcc = new Account
                            {
                                UserId = uid,
                                Username = uname,
                                DisplayName = display,
                                SecurityToken = candidate,
                                LastUsed = DateTime.Now
                            };
                            newAcc.EnsureBrowserTrackerId();

                            try
                            {
                                activeProc.CloseMainWindow();
                                await Task.Delay(400);
                                if (!activeProc.HasExited) activeProc.Kill();
                            }
                            catch { }

                            return newAcc;
                        }
                        else
                        {
                            rejectedTokens.Add(candidate);
                        }
                    }
                }
                finally
                {
                    if (ownsReplacement)
                    {
                        try { activeProc.Dispose(); } catch { }
                    }
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (newAcc == null && backup != null && backup.Length > 0)
                {
                    try
                    {
                        if (!File.Exists(cookiesPath) || new FileInfo(cookiesPath).Length == 0)
                            File.WriteAllBytes(cookiesPath, backup);
                    }
                    catch { }
                }
                MultiInstanceService.ResumeCookiesLock();
            }

            return newAcc;
        }
    }
}
