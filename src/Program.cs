using RobloxAccountManager.Models;
using RobloxAccountManager.Services;
using RobloxAccountManager.UI;
using System;
using System.Collections.Generic;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;

namespace RobloxAccountManager
{
    internal static class Program
    {
        private static Mutex AppMutex;

        [STAThread]
        private static void Main(string[] args)
        {
            if (args != null && args.Length > 0 &&
                string.Equals(args[0], "--deep-clean-ram", StringComparison.OrdinalIgnoreCase))
            {
                GameOptimizerService.ExecuteElevatedDeepRamClean(args.Length > 1 ? args[1] : null);
                return;
            }

            try
            {
                ServicePointManager.Expect100Continue = true;
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)12288; } catch { }
            }
            catch { }

            AppSettings settings = StorageService.LoadSettings();
            L.SetLanguage(settings.Language);
            ThemeManager.CurrentSettings = settings;

            AppMutex = new Mutex(true, "RobloxMultiManager_SingleInstance_v1", out bool createdNew);
            if (!createdNew)
            {
                MessageBox.Show(L.T("prog.already_running"), L.T("common.notice"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                List<Account> accounts = new List<Account>();
                string masterPassword = null;

                if (StorageService.IsPasswordProtected())
                {
                    while (true)
                    {
                        using var dlg = new PasswordDialog(L.T("prog.unlock_title"), L.T("prog.unlock_msg"));
                        if (dlg.ShowDialog() != DialogResult.OK)
                            return;

                        try
                        {
                            accounts = StorageService.LoadAccounts(dlg.EnteredPassword);
                            masterPassword = dlg.EnteredPassword;
                            break;
                        }
                        catch (CryptographicException)
                        {
                            MessageBox.Show(L.T("prog.unlock_wrong_msg"), L.T("prog.unlock_wrong_title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
                else
                {
                    try { accounts = StorageService.LoadAccounts(); }
                    catch { accounts = new List<Account>(); }
                }

                Application.Run(new MainForm(settings, accounts, masterPassword));
            }
            finally
            {
                AfkAutomationService.Shutdown();
                GameOptimizerService.Shutdown();
                MultiInstanceService.Shutdown();
                try { AppMutex?.ReleaseMutex(); } catch { }
                AppMutex?.Dispose();
            }
        }
    }
}
