using RobloxAccountManager.Models;
using RobloxAccountManager.Services;
using RobloxAccountManager.UI.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace RobloxAccountManager.UI
{
    public class SettingsForm : Form
    {
        private class VersionOption
        {
            public string Mode { get; set; }
            public string Path { get; set; }
            public string Label { get; set; }
            public override string ToString() => Label;
        }

        private readonly AppSettings _settings;
        private readonly List<Account> _accounts;
        private readonly Action<string> _onMasterPasswordChanged;
        private readonly Action _onSettingsChanged;
        private readonly Action _onLanguageChanged;
        private string _currentMasterPassword;
        private bool _initializingLang;
        private bool _populatingVersions;
        private string _selectedClientMode;
        private string _selectedCustomPath;

        private readonly Label _lblLangTitle;
        private readonly Label _lblLang;
        private readonly Label _lblLangHint;
        private readonly ComboBox _cmbLanguage;

        private readonly Label _lblVerTitle;
        private readonly ComboBox _cmbVersion;
        private readonly ModernButton _btnBrowseExe;
        private readonly ModernButton _btnRefreshVer;
        private readonly Label _lblVersionPath;

        private readonly Label _lblMultiTitle;
        private readonly CheckBox _chkMultiRoblox;
        private readonly CheckBox _chkDirectJoin;
        private readonly CheckBox _chkAutoCloseSame;
        private readonly CheckBox _chkLockCookies;
        private readonly Label _lblDelay;
        private readonly NumericUpDown _numDelay;

        private readonly Label _lblFpsTitle;
        private readonly CheckBox _chkUnlockFps;
        private readonly NumericUpDown _numMaxFps;
        private readonly ModernButton _btnOptimizer;

        private readonly Label _lblSecTitle;
        private readonly Label _lblSecurityStatus;
        private readonly ModernButton _btnSec;

        private readonly ModernButton _btnSave;
        private readonly ModernButton _btnCancel;

        private readonly Font _sectionFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);

        public SettingsForm(
            AppSettings settings,
            List<Account> accounts,
            string currentMasterPassword,
            Action<string> onMasterPasswordChanged,
            Action onSettingsChanged,
            Action onLanguageChanged = null)
        {
            _settings = settings;
            _accounts = accounts;
            _currentMasterPassword = currentMasterPassword;
            _onMasterPasswordChanged = onMasterPasswordChanged;
            _onSettingsChanged = onSettingsChanged;
            _onLanguageChanged = onLanguageChanged;
            _selectedClientMode = string.IsNullOrWhiteSpace(settings.RobloxClientMode) ? "AutoGlobal" : settings.RobloxClientMode;
            _selectedCustomPath = settings.CustomRobloxExePath ?? string.Empty;

            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(460, 610);
            Font = new Font("Segoe UI", 9f);

            // Card 1: Language (top & prominent)
            var cardLang = new ModernCardPanel { Location = new Point(12, 12), Size = new Size(436, 90) };
            _lblLangTitle = new Label { Location = new Point(14, 10), AutoSize = true, Font = _sectionFont };
            _lblLang = new Label { Location = new Point(14, 38), AutoSize = true };
            _cmbLanguage = new ComboBox
            {
                Location = new Point(185, 34),
                Size = new Size(236, 26),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbLanguage.Items.Add("English");
            _cmbLanguage.Items.Add("Tiếng Việt");
            _initializingLang = true;
            _cmbLanguage.SelectedIndex = string.Equals(_settings.Language, "vi", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            _initializingLang = false;
            _cmbLanguage.SelectedIndexChanged += (s, e) =>
            {
                if (_initializingLang) return;
                string newLang = _cmbLanguage.SelectedIndex == 1 ? "vi" : "en";
                _settings.Language = newLang;
                L.SetLanguage(newLang);
                StorageService.SaveSettings(_settings);
                ApplyLanguage();
                _onLanguageChanged?.Invoke();
            };
            _lblLangHint = new Label { Location = new Point(14, 65), AutoSize = true, Tag = "Muted", Font = new Font("Segoe UI", 8.2f) };
            cardLang.Controls.AddRange(new Control[] { _lblLangTitle, _lblLang, _cmbLanguage, _lblLangHint });
            Controls.Add(cardLang);

            // Card 2: Roblox Version / Client Selector
            var cardVersion = new ModernCardPanel { Location = new Point(12, 114), Size = new Size(436, 96) };
            _lblVerTitle = new Label { Location = new Point(14, 10), AutoSize = true, Font = _sectionFont, UseMnemonic = false };
            _cmbVersion = new ComboBox
            {
                Location = new Point(14, 36),
                Size = new Size(298, 26),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbVersion.SelectedIndexChanged += (s, e) =>
            {
                if (_populatingVersions) return;
                if (_cmbVersion.SelectedItem is VersionOption opt)
                {
                    _selectedClientMode = opt.Mode;
                    _selectedCustomPath = opt.Path ?? string.Empty;
                    UpdateVersionPathPreview();
                }
            };
            _btnBrowseExe = new ModernButton
            {
                Location = new Point(318, 34),
                Size = new Size(70, 26),
                Variant = ButtonVariant.SecondaryCyan,
                Font = new Font("Segoe UI", 8.1f, FontStyle.Bold)
            };
            _btnBrowseExe.Click += (s, e) => BrowseCustomRobloxExe();

            _btnRefreshVer = new ModernButton
            {
                Text = "↻",
                Location = new Point(394, 34),
                Size = new Size(28, 26),
                Variant = ButtonVariant.Neutral,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            _btnRefreshVer.Click += (s, e) => PopulateVersionDropdown();

            _lblVersionPath = new Label
            {
                Location = new Point(14, 67),
                Size = new Size(408, 20),
                AutoEllipsis = true,
                Tag = "KeepFore",
                Font = new Font("Segoe UI", 7.9f)
            };
            cardVersion.Controls.AddRange(new Control[] { _lblVerTitle, _cmbVersion, _btnBrowseExe, _btnRefreshVer, _lblVersionPath });
            Controls.Add(cardVersion);

            // Card 3: Multi-Instance & Launch
            var cardMulti = new ModernCardPanel { Location = new Point(12, 222), Size = new Size(436, 178) };
            _lblMultiTitle = new Label { Location = new Point(14, 10), AutoSize = true, Font = _sectionFont, UseMnemonic = false };
            _chkMultiRoblox = new CheckBox { Location = new Point(14, 36), AutoSize = true, Checked = settings.EnableMultiRoblox };
            _chkDirectJoin = new CheckBox { Location = new Point(14, 62), AutoSize = true, Checked = settings.DirectJoin };
            _chkAutoCloseSame = new CheckBox { Location = new Point(14, 88), AutoSize = true, Checked = settings.AutoCloseSameAccount };
            _chkLockCookies = new CheckBox { Location = new Point(14, 114), AutoSize = true, Checked = settings.LockCookiesFile };
            _lblDelay = new Label { Location = new Point(14, 144), AutoSize = true };
            _numDelay = new NumericUpDown
            {
                Location = new Point(250, 141),
                Size = new Size(72, 24),
                Minimum = 1,
                Maximum = 60,
                Value = Math.Max(1, Math.Min(60, settings.LaunchDelaySeconds))
            };
            cardMulti.Controls.AddRange(new Control[] { _lblMultiTitle, _chkMultiRoblox, _chkDirectJoin, _chkAutoCloseSame, _chkLockCookies, _lblDelay, _numDelay });
            Controls.Add(cardMulti);

            // Card 4: Performance (FPS Unlocker)
            var cardFps = new ModernCardPanel { Location = new Point(12, 412), Size = new Size(436, 68) };
            _lblFpsTitle = new Label { Location = new Point(14, 10), AutoSize = true, Font = _sectionFont };
            _chkUnlockFps = new CheckBox { Location = new Point(14, 36), AutoSize = true, Checked = settings.UnlockFps };
            _numMaxFps = new NumericUpDown
            {
                Location = new Point(182, 34),
                Size = new Size(64, 24),
                Minimum = 5,
                Maximum = 999,
                Value = Math.Max(5, Math.Min(999, settings.MaxFps))
            };
            _btnOptimizer = new ModernButton
            {
                Location = new Point(256, 30),
                Size = new Size(164, 28),
                Variant = ButtonVariant.SecondaryCyan,
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold)
            };
            _btnOptimizer.Click += (s, e) =>
            {
                using var f = new OptimizerForm(_settings, () =>
                {
                    _chkUnlockFps.Checked = _settings.UnlockFps;
                    _numMaxFps.Value = Math.Max(5, Math.Min(999, _settings.MaxFps));
                    _onSettingsChanged?.Invoke();
                });
                f.ShowDialog(this);
            };
            cardFps.Controls.AddRange(new Control[] { _lblFpsTitle, _chkUnlockFps, _numMaxFps, _btnOptimizer });
            Controls.Add(cardFps);

            // Card 5: Security
            var cardSec = new ModernCardPanel { Location = new Point(12, 492), Size = new Size(436, 68) };
            _lblSecTitle = new Label { Location = new Point(14, 10), AutoSize = true, Font = _sectionFont };
            _lblSecurityStatus = new Label { Location = new Point(14, 31), Size = new Size(254, 32), Tag = "Muted", Font = new Font("Segoe UI", 8.2f) };
            _btnSec = new ModernButton { Location = new Point(272, 26), Size = new Size(148, 30), Variant = ButtonVariant.SecondaryCyan };
            _btnSec.Click += (s, e) => ToggleMasterPassword();
            cardSec.Controls.AddRange(new Control[] { _lblSecTitle, _lblSecurityStatus, _btnSec });
            Controls.Add(cardSec);

            // Bottom buttons
            _btnSave = new ModernButton
            {
                Location = new Point(238, 570),
                Size = new Size(118, 30),
                Variant = ButtonVariant.PrimaryGradient,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            _btnCancel = new ModernButton
            {
                Location = new Point(364, 570),
                Size = new Size(84, 30),
                DialogResult = DialogResult.Cancel,
                Variant = ButtonVariant.Neutral
            };
            _btnSave.Click += (s, e) =>
            {
                _settings.Language = _cmbLanguage.SelectedIndex == 1 ? "vi" : "en";
                _settings.RobloxClientMode = string.IsNullOrWhiteSpace(_selectedClientMode) ? "AutoGlobal" : _selectedClientMode;
                _settings.CustomRobloxExePath = _selectedCustomPath ?? string.Empty;
                _settings.EnableMultiRoblox = _chkMultiRoblox.Checked;
                _settings.DirectJoin = _chkDirectJoin.Checked;
                _settings.AutoCloseSameAccount = _chkAutoCloseSame.Checked;
                _settings.LockCookiesFile = _chkLockCookies.Checked;
                _settings.LaunchDelaySeconds = (int)_numDelay.Value;
                _settings.UnlockFps = _chkUnlockFps.Checked;
                _settings.MaxFps = (int)_numMaxFps.Value;

                L.SetLanguage(_settings.Language);
                StorageService.SaveSettings(_settings);
                GameOptimizerService.ApplyClientOptimizations(_settings);
                GameOptimizerService.UpdateSettings(_settings);
                MultiInstanceService.SetLockCookiesPreference(_settings.LockCookiesFile);
                MultiInstanceService.SetEnabled(_settings.EnableMultiRoblox);
                _onLanguageChanged?.Invoke();
                _onSettingsChanged?.Invoke();
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.Add(_btnSave);
            Controls.Add(_btnCancel);

            ApplyLanguage();
            Load += (s, e) => ThemeManager.ApplyTheme(this);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _sectionFont?.Dispose();
            base.Dispose(disposing);
        }

        public void ApplyLanguage()
        {
            Text = L.T("settings.title");
            _lblLangTitle.Text = L.T("settings.grp_language");
            _lblLang.Text = L.T("settings.lbl_language");
            _lblLangHint.Text = L.T("settings.lang_hint");

            _lblVerTitle.Text = L.T("settings.grp_version");
            _btnBrowseExe.Text = L.T("settings.ver_browse");
            PopulateVersionDropdown();

            _lblMultiTitle.Text = L.T("settings.grp_multi");
            _chkMultiRoblox.Text = L.T("settings.chk_multi");
            _chkDirectJoin.Text = L.T("settings.chk_direct");
            _chkAutoCloseSame.Text = L.T("settings.chk_autoclose");
            _chkLockCookies.Text = L.T("settings.chk_lock_cookies");
            _lblDelay.Text = L.T("settings.lbl_delay");

            _lblFpsTitle.Text = L.T("settings.grp_fps");
            _chkUnlockFps.Text = L.T("settings.chk_fps");
            _btnOptimizer.Text = L.T("settings.btn_optimizer");

            _lblSecTitle.Text = L.T("settings.grp_security");
            UpdateSecurityControls();

            _btnSave.Text = L.T("settings.btn_save");
            _btnCancel.Text = L.T("common.close");
        }

        private void PopulateVersionDropdown()
        {
            _populatingVersions = true;
            try
            {
                _cmbVersion.Items.Clear();
                var options = new List<VersionOption>
                {
                    new VersionOption { Mode = "AutoGlobal", Path = string.Empty, Label = L.T("settings.ver_auto_global") },
                    new VersionOption { Mode = "Bloxstrap", Path = string.Empty, Label = L.T("settings.ver_auto_bloxstrap") },
                    new VersionOption { Mode = "Fishstrap", Path = string.Empty, Label = L.T("settings.ver_auto_fishstrap") },
                    new VersionOption { Mode = "Vng", Path = string.Empty, Label = L.T("settings.ver_auto_vng") }
                };

                var installs = RobloxLauncherService.DetectInstalledRobloxVersions();
                var listedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var inst in installs)
                {
                    options.Add(new VersionOption
                    {
                        Mode = "Custom",
                        Path = inst.ExecutablePath,
                        Label = inst.DisplayLabel
                    });
                    listedPaths.Add(inst.ExecutablePath);
                }

                if (!string.IsNullOrWhiteSpace(_selectedCustomPath) && !listedPaths.Contains(_selectedCustomPath))
                {
                    string folder = Path.GetFileName(Path.GetDirectoryName(_selectedCustomPath) ?? string.Empty);
                    string file = Path.GetFileName(_selectedCustomPath);
                    string lbl = string.IsNullOrEmpty(folder) ? $"[Custom] {file}" : $"[Custom] {folder}\\{file}";
                    options.Add(new VersionOption
                    {
                        Mode = "Custom",
                        Path = _selectedCustomPath,
                        Label = lbl
                    });
                }

                int selectedIdx = 0;
                for (int i = 0; i < options.Count; i++)
                {
                    _cmbVersion.Items.Add(options[i]);
                    if (string.Equals(_selectedClientMode, "Custom", StringComparison.OrdinalIgnoreCase))
                    {
                        if (options[i].Mode == "Custom" &&
                            string.Equals(options[i].Path, _selectedCustomPath, StringComparison.OrdinalIgnoreCase))
                        {
                            selectedIdx = i;
                        }
                    }
                    else if (string.Equals(options[i].Mode, _selectedClientMode, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIdx = i;
                    }
                }
                _cmbVersion.SelectedIndex = selectedIdx;
            }
            finally
            {
                _populatingVersions = false;
            }

            UpdateVersionPathPreview();
        }

        private void BrowseCustomRobloxExe()
        {
            using var ofd = new OpenFileDialog
            {
                Title = L.T("settings.ver_browse_title"),
                Filter = "RobloxPlayerBeta.exe|RobloxPlayerBeta.exe|Executable (*.exe)|*.exe",
                CheckFileExists = true
            };
            if (!string.IsNullOrWhiteSpace(_selectedCustomPath))
            {
                string dir = Path.GetDirectoryName(_selectedCustomPath);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    ofd.InitialDirectory = dir;
            }
            if (ofd.ShowDialog(this) == DialogResult.OK)
            {
                _selectedClientMode = "Custom";
                _selectedCustomPath = ofd.FileName;
                PopulateVersionDropdown();
            }
        }

        private void UpdateVersionPathPreview()
        {
            var probe = new AppSettings
            {
                RobloxClientMode = _selectedClientMode,
                CustomRobloxExePath = _selectedCustomPath
            };
            string resolved = RobloxLauncherService.ResolveRobloxExecutablePath(probe);
            if (!string.IsNullOrEmpty(resolved) && File.Exists(resolved))
            {
                _lblVersionPath.ForeColor = ThemeManager.MutedForeground;
                _lblVersionPath.Text = resolved;
            }
            else
            {
                _lblVersionPath.ForeColor = ThemeManager.StatusRed;
                _lblVersionPath.Text = L.T("settings.ver_not_found");
            }
        }

        private void UpdateSecurityControls()
        {
            if (StorageService.IsPasswordProtected() || !string.IsNullOrEmpty(_currentMasterPassword))
            {
                _lblSecurityStatus.Text = L.T("settings.sec_master");
                _btnSec.Text = L.T("settings.btn_remove_pwd");
            }
            else
            {
                _lblSecurityStatus.Text = L.T("settings.sec_dpapi");
                _btnSec.Text = L.T("settings.btn_set_pwd");
            }
        }

        private void ToggleMasterPassword()
        {
            if (!string.IsNullOrEmpty(_currentMasterPassword) || StorageService.IsPasswordProtected())
            {
                if (MessageBox.Show(L.T("settings.sec_remove_confirm"), L.T("settings.sec_title"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    StorageService.ClearMasterPassword(_accounts);
                    _currentMasterPassword = null;
                    _onMasterPasswordChanged?.Invoke(null);
                    UpdateSecurityControls();
                    MessageBox.Show(L.T("settings.sec_removed"), L.T("settings.sec_title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else
            {
                using var dlg = new PasswordDialog(L.T("settings.sec_set_title"), L.T("settings.sec_set_msg"), true);
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    StorageService.SetMasterPassword(dlg.EnteredPassword, _accounts);
                    _currentMasterPassword = dlg.EnteredPassword;
                    _onMasterPasswordChanged?.Invoke(_currentMasterPassword);
                    UpdateSecurityControls();
                    MessageBox.Show(L.T("settings.sec_set_done"), L.T("settings.sec_title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }
    }
}
