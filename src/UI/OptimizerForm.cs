using RobloxAccountManager.Models;
using RobloxAccountManager.Services;
using RobloxAccountManager.UI.Controls;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace RobloxAccountManager.UI
{
    public class OptimizerForm : Form
    {
        private readonly AppSettings _settings;
        private readonly Action _onApplied;
        private readonly System.Windows.Forms.Timer _memTimer;

        private string _activePreset;
        private bool _loadingControls;
        private readonly ModernButton _btnPresetDefault;
        private readonly ModernButton _btnPresetBalanced;
        private readonly ModernButton _btnPresetLow;
        private readonly ModernButton _btnPresetUltra;
        private readonly Label _lblPresetSummary;

        private readonly CheckBox _chkShadows;
        private readonly CheckBox _chkPostFx;
        private readonly CheckBox _chkGrass;
        private readonly CheckBox _chkTextures;
        private readonly CheckBox _chkDpi;
        private readonly CheckBox _chkMute;
        private readonly ComboBox _cmbQuality;
        private readonly ComboBox _cmbRenderer;
        private readonly CheckBox _chkFps;
        private readonly NumericUpDown _numFps;

        private readonly Label _lblRamBadge;
        private readonly CheckBox _chkAutoTrim;
        private readonly NumericUpDown _numInterval;
        private readonly CheckBox _chkHardRamCap;
        private readonly NumericUpDown _numRamCapMb;
        private readonly CheckBox _chkVeryLowMem;
        private readonly ComboBox _cmbPriority;
        private readonly CheckBox _chkCompact;
        private readonly NumericUpDown _numTileW;
        private readonly NumericUpDown _numTileH;
        private readonly CheckBox _chkBorderless;
        private readonly CheckBox _chkMaxAlts;

        private readonly Label _lblAfkStatus;
        private readonly CheckBox _chkAntiAfk;
        private readonly NumericUpDown _numAntiAfkMin;
        private readonly ComboBox _cmbAntiAfkMode;
        private readonly CheckBox _chkAutoRelaunch;
        private readonly NumericUpDown _numRelaunchSec;
        private readonly ModernButton _btnClearWatch;
        private readonly CheckBox _chkRenameWindows;

        private readonly Font _sectionFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);

        public OptimizerForm(AppSettings settings, Action onApplied = null)
        {
            _settings = settings ?? new AppSettings();
            _onApplied = onApplied;
            _activePreset = string.IsNullOrWhiteSpace(_settings.GraphicsPreset) ? "Default" : _settings.GraphicsPreset;

            Text = L.T("opt.title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(536, 704);
            Font = new Font("Segoe UI", 9f);

            // --- CARD 1: PRESETS ---
            var cardPresets = new ModernCardPanel { Location = new Point(12, 10), Size = new Size(512, 88) };
            var lblPresetTitle = new Label
            {
                Text = L.T("opt.grp_presets"),
                Location = new Point(14, 8),
                AutoSize = true,
                Font = _sectionFont,
                UseMnemonic = false
            };

            _btnPresetDefault = new ModernButton { Text = L.T("opt.preset_default"), Location = new Point(14, 32), Size = new Size(115, 28) };
            _btnPresetBalanced = new ModernButton { Text = L.T("opt.preset_balanced"), Location = new Point(137, 32), Size = new Size(115, 28) };
            _btnPresetLow = new ModernButton { Text = L.T("opt.preset_low"), Location = new Point(260, 32), Size = new Size(115, 28) };
            _btnPresetUltra = new ModernButton { Text = L.T("opt.preset_ultra"), Location = new Point(383, 32), Size = new Size(115, 28) };

            _btnPresetDefault.Click += (s, e) => SelectPreset("Default");
            _btnPresetBalanced.Click += (s, e) => SelectPreset("Balanced");
            _btnPresetLow.Click += (s, e) => SelectPreset("LowMultiTab");
            _btnPresetUltra.Click += (s, e) => SelectPreset("UltraAfk");

            _lblPresetSummary = new Label
            {
                Location = new Point(14, 65),
                Size = new Size(484, 18),
                Tag = "Muted",
                Font = new Font("Segoe UI", 8.1f),
                AutoEllipsis = true,
                UseMnemonic = false
            };
            cardPresets.Controls.AddRange(new Control[] { lblPresetTitle, _btnPresetDefault, _btnPresetBalanced, _btnPresetLow, _btnPresetUltra, _lblPresetSummary });
            Controls.Add(cardPresets);

            // --- CARD 2: GRAPHICS & FPS ---
            var cardGfx = new ModernCardPanel { Location = new Point(12, 106), Size = new Size(512, 190) };
            var lblGfxTitle = new Label
            {
                Text = L.T("opt.grp_graphics"),
                Location = new Point(14, 8),
                AutoSize = true,
                Font = _sectionFont,
                UseMnemonic = false
            };

            _chkShadows = new CheckBox { Text = L.T("opt.chk_shadows"), Location = new Point(14, 33), AutoSize = true, UseMnemonic = false };
            _chkPostFx = new CheckBox { Text = L.T("opt.chk_postfx"), Location = new Point(14, 59), AutoSize = true, UseMnemonic = false };
            _chkGrass = new CheckBox { Text = L.T("opt.chk_grass"), Location = new Point(14, 85), AutoSize = true, UseMnemonic = false };
            _chkTextures = new CheckBox { Text = L.T("opt.chk_textures"), Location = new Point(14, 111), AutoSize = true, UseMnemonic = false };
            _chkDpi = new CheckBox { Text = L.T("opt.chk_dpi"), Location = new Point(14, 137), AutoSize = true, UseMnemonic = false };
            _chkMute = new CheckBox { Text = L.T("opt.chk_mute"), Location = new Point(14, 163), AutoSize = true, UseMnemonic = false };

            var lblQuality = new Label { Text = L.T("opt.lbl_quality"), Location = new Point(304, 33), AutoSize = true, Tag = "Muted", Font = new Font("Segoe UI", 8.3f, FontStyle.Bold) };
            _cmbQuality = new ComboBox { Location = new Point(304, 52), Size = new Size(192, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbQuality.Items.Add(L.T("opt.quality_auto"));
            _cmbQuality.Items.Add(L.T("opt.quality_lowest"));
            for (int i = 2; i <= 9; i++) _cmbQuality.Items.Add(i.ToString());
            _cmbQuality.Items.Add(L.T("opt.quality_max"));

            var lblRenderer = new Label { Text = L.T("opt.lbl_renderer"), Location = new Point(304, 85), AutoSize = true, Tag = "Muted", Font = new Font("Segoe UI", 8.3f, FontStyle.Bold) };
            _cmbRenderer = new ComboBox { Location = new Point(304, 104), Size = new Size(192, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbRenderer.Items.AddRange(new object[] { L.T("opt.renderer_auto"), "Direct3D 11", "Vulkan", "OpenGL" });

            _chkFps = new CheckBox { Text = L.T("opt.chk_fps"), Location = new Point(304, 137), AutoSize = true, UseMnemonic = false };
            _numFps = new NumericUpDown { Location = new Point(416, 134), Size = new Size(80, 24), Minimum = 5, Maximum = 999, Value = 120 };

            // Quick FPS chips: 15, 30, 60, 120
            int[] presets = { 15, 30, 60, 120 };
            for (int i = 0; i < presets.Length; i++)
            {
                int val = presets[i];
                var chip = new ModernButton
                {
                    Text = val.ToString(),
                    Location = new Point(304 + i * 49, 162),
                    Size = new Size(44, 22),
                    CornerRadius = 5,
                    Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                    Variant = ButtonVariant.Neutral
                };
                chip.Click += (s, e) => { _chkFps.Checked = true; _numFps.Value = val; };
                cardGfx.Controls.Add(chip);
            }

            cardGfx.Controls.AddRange(new Control[]
            {
                lblGfxTitle, _chkShadows, _chkPostFx, _chkGrass, _chkTextures, _chkDpi, _chkMute,
                lblQuality, _cmbQuality, lblRenderer, _cmbRenderer, _chkFps, _numFps
            });
            Controls.Add(cardGfx);

            // --- CARD 3: RAM & CPU AFK OPTIMIZER ---
            var cardRam = new ModernCardPanel { Location = new Point(12, 304), Size = new Size(512, 218) };
            var lblRamTitle = new Label
            {
                Text = L.T("opt.grp_ram"),
                Location = new Point(14, 9),
                AutoSize = true,
                Font = _sectionFont,
                UseMnemonic = false
            };
            _lblRamBadge = new Label
            {
                Location = new Point(290, 10),
                Size = new Size(206, 20),
                TextAlign = ContentAlignment.MiddleRight,
                Tag = "KeepFore",
                ForeColor = ThemeManager.AccentSecondary,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };

            _chkAutoTrim = new CheckBox { Text = L.T("opt.chk_autotrim"), Location = new Point(14, 34), AutoSize = true, UseMnemonic = false };
            var lblInterval = new Label { Text = L.T("opt.lbl_interval"), Location = new Point(304, 36), AutoSize = true, Tag = "Muted" };
            _numInterval = new NumericUpDown { Location = new Point(422, 33), Size = new Size(74, 24), Minimum = 15, Maximum = 600, Value = 60 };

            _chkHardRamCap = new CheckBox { Text = L.T("opt.chk_hard_ram_cap"), Location = new Point(14, 64), AutoSize = true, UseMnemonic = false };
            _numRamCapMb = new NumericUpDown { Location = new Point(206, 61), Size = new Size(66, 24), Minimum = 250, Maximum = 2048, Value = 450 };
            int[] ramChips = { 350, 450, 600, 800 };
            for (int i = 0; i < ramChips.Length; i++)
            {
                int val = ramChips[i];
                var rChip = new ModernButton
                {
                    Text = val.ToString(),
                    Location = new Point(280 + i * 54, 62),
                    Size = new Size(48, 22),
                    CornerRadius = 5,
                    Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                    Variant = ButtonVariant.Neutral
                };
                rChip.Click += (s, e) => { _chkHardRamCap.Checked = true; _numRamCapMb.Value = val; };
                cardRam.Controls.Add(rChip);
            }

            var lblPriority = new Label { Text = L.T("opt.lbl_priority"), Location = new Point(14, 94), AutoSize = true };
            _cmbPriority = new ComboBox { Location = new Point(154, 90), Size = new Size(176, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbPriority.Items.AddRange(new object[] { L.T("opt.prio_normal"), L.T("opt.prio_below"), L.T("opt.prio_idle") });
            _chkVeryLowMem = new CheckBox { Text = L.T("opt.chk_very_low_mem"), Location = new Point(340, 94), AutoSize = true, UseMnemonic = false };

            _chkCompact = new CheckBox { Text = L.T("opt.chk_compact"), Location = new Point(14, 122), AutoSize = true, UseMnemonic = false };
            _numTileW = new NumericUpDown { Location = new Point(166, 119), Size = new Size(54, 24), Minimum = 160, Maximum = 800, Value = 320 };
            var lblTileX = new Label { Text = "×", Location = new Point(223, 122), AutoSize = true, Tag = "Muted" };
            _numTileH = new NumericUpDown { Location = new Point(236, 119), Size = new Size(54, 24), Minimum = 120, Maximum = 600, Value = 200 };
            _chkBorderless = new CheckBox { Text = L.T("opt.chk_borderless"), Location = new Point(298, 122), AutoSize = true, UseMnemonic = false };
            _chkMaxAlts = new CheckBox { Text = L.T("opt.chk_max_alts"), Location = new Point(14, 148), AutoSize = true, UseMnemonic = false };

            var btnTrimNow = new ModernButton
            {
                Text = L.T("opt.btn_trim_now"),
                Location = new Point(14, 178),
                Size = new Size(92, 30),
                Variant = ButtonVariant.SecondaryCyan,
                Font = new Font("Segoe UI", 8.1f, FontStyle.Bold)
            };
            btnTrimNow.Click += (s, e) =>
            {
                var (count, before, after, freed) = GameOptimizerService.TrimRobloxRamNow();
                RefreshRamBadge();
                if (count == 0)
                    MessageBox.Show(L.T("opt.msg_trim_none"), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(L.F("opt.msg_trim_done_fmt", count, before, after, freed), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            var btnDeepRam = new ModernButton
            {
                Text = L.T("opt.btn_deep_ram"),
                Location = new Point(112, 178),
                Size = new Size(92, 30),
                Variant = ButtonVariant.PrimaryGradient,
                Font = new Font("Segoe UI", 8.0f, FontStyle.Bold)
            };
            btnDeepRam.Click += async (s, e) =>
            {
                btnDeepRam.Enabled = false;
                try
                {
                    var res = await GameOptimizerService.RunDeepSystemRamCleanWithElevationAsync();
                    RefreshRamBadge();
                    if (res.cancelled)
                        MessageBox.Show(L.T("opt.msg_deep_ram_cancelled"), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    else if (!res.ok)
                        MessageBox.Show(L.F("opt.msg_deep_ram_err_fmt", res.error), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    else
                        MessageBox.Show(L.F("opt.msg_deep_ram_done_fmt", res.loadBefore, res.loadAfter, res.availBeforeMb, res.availAfterMb, res.freedMb), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                finally
                {
                    if (!IsDisposed) btnDeepRam.Enabled = true;
                }
            };

            var btnAfkGrid = new ModernButton
            {
                Text = L.T("opt.btn_afk_grid"),
                Location = new Point(210, 178),
                Size = new Size(92, 30),
                Variant = ButtonVariant.Neutral,
                Font = new Font("Segoe UI", 8.0f)
            };
            btnAfkGrid.Click += (s, e) =>
            {
                int tw = (int)_numTileW.Value;
                int th = (int)_numTileH.Value;
                bool borderless = _chkBorderless.Checked;
                if (GameOptimizerService.ArrangeAfkCompactTiles(Screen.FromControl(this), tw, th, borderless) == 0)
                    MessageBox.Show(L.T("multi.no_tabs_arrange"), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            var btnRestoreWin = new ModernButton
            {
                Text = L.T("opt.btn_restore_win"),
                Location = new Point(308, 178),
                Size = new Size(92, 30),
                Variant = ButtonVariant.Neutral,
                Font = new Font("Segoe UI", 8.0f)
            };
            btnRestoreWin.Click += (s, e) =>
            {
                int restored = GameOptimizerService.RestoreWindowBorders(Screen.FromControl(this));
                MessageBox.Show(
                    restored > 0 ? L.F("multi.restore_borders_done_fmt", restored) : L.T("multi.restore_borders_none"),
                    L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            var btnCleanCache = new ModernButton
            {
                Text = L.T("opt.btn_clean_cache"),
                Location = new Point(406, 178),
                Size = new Size(92, 30),
                Variant = ButtonVariant.Neutral,
                Font = new Font("Segoe UI", 8.0f)
            };
            btnCleanCache.Click += (s, e) =>
            {
                var (files, mb) = GameOptimizerService.CleanRobloxCache();
                MessageBox.Show(L.F("opt.msg_cache_done_fmt", files, mb), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            cardRam.Controls.AddRange(new Control[]
            {
                lblRamTitle, _lblRamBadge, _chkAutoTrim, lblInterval, _numInterval,
                _chkHardRamCap, _numRamCapMb,
                lblPriority, _cmbPriority, _chkVeryLowMem,
                _chkCompact, _numTileW, lblTileX, _numTileH, _chkBorderless, _chkMaxAlts,
                btnTrimNow, btnDeepRam, btnAfkGrid, btnRestoreWin, btnCleanCache
            });
            Controls.Add(cardRam);

            // --- CARD 4: AFK AUTOMATION (v1.1.0) ---
            var cardAfk = new ModernCardPanel { Location = new Point(12, 530), Size = new Size(512, 122) };
            var lblAfkTitle = new Label
            {
                Text = L.T("opt.grp_afk_auto"),
                Location = new Point(14, 9),
                AutoSize = true,
                Font = _sectionFont,
                UseMnemonic = false
            };
            _lblAfkStatus = new Label
            {
                Location = new Point(310, 10),
                Size = new Size(188, 19),
                TextAlign = ContentAlignment.MiddleRight,
                Tag = "KeepFore",
                ForeColor = ThemeManager.AccentSecondary,
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold)
            };

            _chkAntiAfk = new CheckBox { Text = L.T("opt.chk_anti_afk"), Location = new Point(14, 38), AutoSize = true, UseMnemonic = false };
            _numAntiAfkMin = new NumericUpDown { Location = new Point(168, 35), Size = new Size(54, 24), Minimum = 1, Maximum = 19, Value = 12 };
            _cmbAntiAfkMode = new ComboBox { Location = new Point(230, 35), Size = new Size(174, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbAntiAfkMode.Items.AddRange(new object[]
            {
                L.T("opt.afk_mode_nudge"),
                L.T("opt.afk_mode_jump"),
                L.T("opt.afk_mode_zoom")
            });
            var btnTestAntiAfk = new ModernButton
            {
                Text = L.T("opt.btn_test_afk"),
                Location = new Point(412, 34),
                Size = new Size(86, 26),
                Variant = ButtonVariant.SecondaryCyan,
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold)
            };
            btnTestAntiAfk.Click += async (s, e) =>
            {
                btnTestAntiAfk.Enabled = false;
                try
                {
                    var probe = new AppSettings { AntiAfkMode = IndexToAntiAfkMode(_cmbAntiAfkMode.SelectedIndex) };
                    int pulsed = await AfkAutomationService.PulseAntiAfkAsync(probe, includeForeground: false);
                    RefreshRamBadge();
                    MessageBox.Show(
                        pulsed > 0 ? L.F("opt.msg_afk_tested_fmt", pulsed) : L.T("opt.msg_afk_none"),
                        L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                finally
                {
                    if (!IsDisposed) btnTestAntiAfk.Enabled = true;
                }
            };

            _chkAutoRelaunch = new CheckBox { Text = L.T("opt.chk_auto_relaunch"), Location = new Point(14, 70), AutoSize = true, UseMnemonic = false };
            _numRelaunchSec = new NumericUpDown { Location = new Point(278, 67), Size = new Size(60, 24), Minimum = 10, Maximum = 300, Value = 25 };
            _btnClearWatch = new ModernButton
            {
                Text = L.F("opt.btn_clear_watch_fmt", AfkAutomationService.TrackedSessionCount),
                Location = new Point(348, 66),
                Size = new Size(150, 26),
                Variant = ButtonVariant.Neutral,
                Font = new Font("Segoe UI", 8.1f)
            };
            _btnClearWatch.Click += (s, e) =>
            {
                AfkAutomationService.ClearTrackedSessions();
                RefreshRamBadge();
                MessageBox.Show(L.T("multi.watch_cleared"), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            _chkRenameWindows = new CheckBox { Text = L.T("opt.chk_rename_win"), Location = new Point(14, 97), AutoSize = true, UseMnemonic = false };

            cardAfk.Controls.AddRange(new Control[]
            {
                lblAfkTitle, _lblAfkStatus,
                _chkAntiAfk, _numAntiAfkMin, _cmbAntiAfkMode, btnTestAntiAfk,
                _chkAutoRelaunch, _numRelaunchSec, _btnClearWatch,
                _chkRenameWindows
            });
            Controls.Add(cardAfk);

            // --- FOOTER BUTTONS ---
            var btnRestore = new ModernButton
            {
                Text = L.T("opt.btn_restore"),
                Location = new Point(12, 662),
                Size = new Size(134, 32),
                Variant = ButtonVariant.Danger
            };
            btnRestore.Click += (s, e) =>
            {
                if (MessageBox.Show(L.T("opt.msg_restore_confirm"), L.T("opt.title"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    GameOptimizerService.RestoreRobloxDefaults(_settings);
                    StorageService.SaveSettings(_settings);
                    LoadFromSettings(_settings);
                    AfkAutomationService.UpdateSettings(_settings);
                    _onApplied?.Invoke();
                    MessageBox.Show(L.T("opt.msg_restore_done"), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };

            var btnApply = new ModernButton
            {
                Text = L.T("opt.btn_apply"),
                Location = new Point(292, 662),
                Size = new Size(138, 32),
                Variant = ButtonVariant.PrimaryGradient,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            btnApply.Click += (s, e) =>
            {
                SaveToSettings(_settings);
                StorageService.SaveSettings(_settings);
                GameOptimizerService.ApplyClientOptimizations(_settings);
                GameOptimizerService.UpdateSettings(_settings);
                AfkAutomationService.UpdateSettings(_settings);
                if (_settings.EnableMaxAlts)
                    GameOptimizerService.ApplyMaxAltsTick(_settings);
                else
                    GameOptimizerService.ResetEfficiencyModeAll(_settings.CpuPriorityMode);
                if (_settings.MaxRamPerTabMb >= 250 || _settings.VeryLowMemoryPriority || _settings.EnableMaxAlts)
                    GameOptimizerService.ApplyMemoryLimitsTick(_settings, bypassGracePeriod: true);
                else
                    GameOptimizerService.ResetMemoryLimitsAll();
                if (_settings.RenameWindowsToAccount)
                    AfkAutomationService.RefreshWindowTitlesNow(_settings);
                _onApplied?.Invoke();
                MessageBox.Show(L.T("opt.msg_apply_done"), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            };

            var btnClose = new ModernButton
            {
                Text = L.T("common.close"),
                Location = new Point(438, 662),
                Size = new Size(86, 32),
                DialogResult = DialogResult.Cancel,
                Variant = ButtonVariant.Neutral
            };

            Controls.AddRange(new Control[] { btnRestore, btnApply, btnClose });

            LoadFromSettings(_settings);

            // Switch preset indicator to Custom when user tweaks any setting manually
            EventHandler markCustom = (s, e) =>
            {
                if (_loadingControls || _activePreset == "Custom") return;
                _activePreset = "Custom";
                RefreshPresetButtons();
            };
            _chkShadows.CheckedChanged += markCustom;
            _chkPostFx.CheckedChanged += markCustom;
            _chkGrass.CheckedChanged += markCustom;
            _chkTextures.CheckedChanged += markCustom;
            _chkDpi.CheckedChanged += markCustom;
            _chkMute.CheckedChanged += markCustom;
            _cmbQuality.SelectedIndexChanged += markCustom;
            _cmbRenderer.SelectedIndexChanged += markCustom;
            _chkFps.CheckedChanged += markCustom;
            _numFps.ValueChanged += markCustom;
            _chkAutoTrim.CheckedChanged += markCustom;
            _numInterval.ValueChanged += markCustom;
            _chkHardRamCap.CheckedChanged += markCustom;
            _numRamCapMb.ValueChanged += markCustom;
            _chkVeryLowMem.CheckedChanged += markCustom;
            _cmbPriority.SelectedIndexChanged += markCustom;
            _chkCompact.CheckedChanged += markCustom;
            _numTileW.ValueChanged += markCustom;
            _numTileH.ValueChanged += markCustom;
            _chkBorderless.CheckedChanged += markCustom;
            _chkMaxAlts.CheckedChanged += markCustom;

            _memTimer = new System.Windows.Forms.Timer { Interval = 2000, Enabled = true };
            _memTimer.Tick += (s, e) => RefreshRamBadge();
            FormClosing += (s, e) => _memTimer.Stop();

            Load += (s, e) =>
            {
                ThemeManager.ApplyTheme(this);
                _lblRamBadge.ForeColor = ThemeManager.AccentSecondary;
                _lblAfkStatus.ForeColor = ThemeManager.AccentSecondary;
                RefreshPresetButtons();
                RefreshRamBadge();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _sectionFont?.Dispose();
                _memTimer?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void SelectPreset(string preset)
        {
            var temp = new AppSettings
            {
                RendererMode = _settings.RendererMode,
                EnableAntiAfk = _chkAntiAfk.Checked,
                AntiAfkIntervalMinutes = (int)_numAntiAfkMin.Value,
                AntiAfkMode = IndexToAntiAfkMode(_cmbAntiAfkMode.SelectedIndex),
                EnableAutoRelaunch = _chkAutoRelaunch.Checked,
                AutoRelaunchCheckSeconds = (int)_numRelaunchSec.Value,
                RenameWindowsToAccount = _chkRenameWindows.Checked
            };
            GameOptimizerService.ApplyPresetToSettings(temp, preset);
            temp.RendererMode = preset == "Default" ? "Auto" : GetSelectedRendererCode();
            if (string.Equals(preset, "UltraAfk", StringComparison.OrdinalIgnoreCase))
                temp.EnableAntiAfk = true;
            LoadFromSettings(temp);
        }

        private void LoadFromSettings(AppSettings s)
        {
            _loadingControls = true;
            try
            {
                _activePreset = string.IsNullOrWhiteSpace(s.GraphicsPreset) ? "Default" : s.GraphicsPreset;
                _chkShadows.Checked = s.DisableShadows;
                _chkPostFx.Checked = s.DisablePostFx;
                _chkGrass.Checked = s.DisableGrass;
                _chkTextures.Checked = s.LowTextureQuality;
                _chkDpi.Checked = s.DisableDpiScale;
                _chkMute.Checked = s.MuteAfkAudio;

                _cmbQuality.SelectedIndex = Math.Max(0, Math.Min(10, s.GraphicsQualityLevel));
                _cmbRenderer.SelectedIndex = RendererToIndex(s.RendererMode);

                _chkFps.Checked = s.UnlockFps;
                _numFps.Value = Math.Max(5, Math.Min(999, s.MaxFps));

                _chkAutoTrim.Checked = s.AutoTrimRam;
                _numInterval.Value = Math.Max(15, Math.Min(600, s.RamTrimIntervalSeconds));
                _chkHardRamCap.Checked = s.MaxRamPerTabMb >= 250;
                _numRamCapMb.Value = s.MaxRamPerTabMb >= 250 ? Math.Max(250, Math.Min(2048, s.MaxRamPerTabMb)) : 450;
                _chkVeryLowMem.Checked = s.VeryLowMemoryPriority;
                _cmbPriority.SelectedIndex = PriorityToIndex(s.CpuPriorityMode);
                _chkCompact.Checked = s.CompactAfkWindow;
                _numTileW.Value = Math.Max(160, Math.Min(800, s.AfkTileWidth <= 0 ? 320 : s.AfkTileWidth));
                _numTileH.Value = Math.Max(120, Math.Min(600, s.AfkTileHeight <= 0 ? 200 : s.AfkTileHeight));
                _chkBorderless.Checked = s.AfkBorderlessCompact;
                _chkMaxAlts.Checked = s.EnableMaxAlts;

                _chkAntiAfk.Checked = s.EnableAntiAfk;
                _numAntiAfkMin.Value = Math.Max(1, Math.Min(19, s.AntiAfkIntervalMinutes));
                _cmbAntiAfkMode.SelectedIndex = AntiAfkModeToIndex(s.AntiAfkMode);
                _chkAutoRelaunch.Checked = s.EnableAutoRelaunch;
                _numRelaunchSec.Value = Math.Max(10, Math.Min(300, s.AutoRelaunchCheckSeconds));
                _chkRenameWindows.Checked = s.RenameWindowsToAccount;
            }
            finally
            {
                _loadingControls = false;
            }

            RefreshPresetButtons();
        }

        private void SaveToSettings(AppSettings s)
        {
            s.GraphicsPreset = _activePreset;
            s.DisableShadows = _chkShadows.Checked;
            s.DisablePostFx = _chkPostFx.Checked;
            s.DisableGrass = _chkGrass.Checked;
            s.LowTextureQuality = _chkTextures.Checked;
            s.DisableDpiScale = _chkDpi.Checked;
            s.MuteAfkAudio = _chkMute.Checked;
            s.GraphicsQualityLevel = Math.Max(0, Math.Min(10, _cmbQuality.SelectedIndex));
            s.RendererMode = GetSelectedRendererCode();
            s.UnlockFps = _chkFps.Checked;
            s.MaxFps = (int)_numFps.Value;
            s.AutoTrimRam = _chkAutoTrim.Checked;
            s.RamTrimIntervalSeconds = (int)_numInterval.Value;
            s.MaxRamPerTabMb = _chkHardRamCap.Checked ? (int)_numRamCapMb.Value : 0;
            s.VeryLowMemoryPriority = _chkVeryLowMem.Checked;
            s.CpuPriorityMode = IndexToPriority(_cmbPriority.SelectedIndex);
            s.CompactAfkWindow = _chkCompact.Checked;
            s.AfkTileWidth = (int)_numTileW.Value;
            s.AfkTileHeight = (int)_numTileH.Value;
            s.AfkBorderlessCompact = _chkBorderless.Checked;
            s.EnableMaxAlts = _chkMaxAlts.Checked;

            s.EnableAntiAfk = _chkAntiAfk.Checked;
            s.AntiAfkIntervalMinutes = (int)_numAntiAfkMin.Value;
            s.AntiAfkMode = IndexToAntiAfkMode(_cmbAntiAfkMode.SelectedIndex);
            s.EnableAutoRelaunch = _chkAutoRelaunch.Checked;
            s.AutoRelaunchCheckSeconds = (int)_numRelaunchSec.Value;
            s.RenameWindowsToAccount = _chkRenameWindows.Checked;
        }

        private void RefreshPresetButtons()
        {
            _btnPresetDefault.Variant = _activePreset == "Default" ? ButtonVariant.SecondaryCyan : ButtonVariant.Neutral;
            _btnPresetBalanced.Variant = _activePreset == "Balanced" ? ButtonVariant.SecondaryCyan : ButtonVariant.Neutral;
            _btnPresetLow.Variant = _activePreset == "LowMultiTab" ? ButtonVariant.PrimaryGradient : ButtonVariant.Neutral;
            _btnPresetUltra.Variant = _activePreset == "UltraAfk" ? ButtonVariant.PrimaryGradient : ButtonVariant.Neutral;

            _lblPresetSummary.Text = _activePreset switch
            {
                "Balanced" => L.T("opt.sum_balanced"),
                "LowMultiTab" => L.T("opt.sum_low"),
                "UltraAfk" => L.T("opt.sum_ultra"),
                "Custom" => L.T("opt.sum_custom"),
                _ => L.T("opt.sum_default")
            };
        }

        private void RefreshRamBadge()
        {
            var (count, mb) = GameOptimizerService.GetRobloxMemoryStats();
            _lblRamBadge.Text = L.F("opt.ram_badge_fmt", count, mb);
            int watched = AfkAutomationService.TrackedSessionCount;
            _lblAfkStatus.Text = L.F("opt.afk_status_fmt", watched, AfkAutomationService.TotalAntiAfkPulses);
            _btnClearWatch.Text = L.F("opt.btn_clear_watch_fmt", watched);
        }

        private int AntiAfkModeToIndex(string mode)
        {
            if (string.Equals(mode, "SpaceJump", StringComparison.OrdinalIgnoreCase)) return 1;
            if (string.Equals(mode, "CameraZoom", StringComparison.OrdinalIgnoreCase)) return 2;
            return 0;
        }

        private string IndexToAntiAfkMode(int idx)
        {
            return idx switch
            {
                1 => "SpaceJump",
                2 => "CameraZoom",
                _ => "MouseNudge"
            };
        }

        private int RendererToIndex(string mode)
        {
            if (string.Equals(mode, "D3D11", StringComparison.OrdinalIgnoreCase)) return 1;
            if (string.Equals(mode, "Vulkan", StringComparison.OrdinalIgnoreCase)) return 2;
            if (string.Equals(mode, "OpenGL", StringComparison.OrdinalIgnoreCase)) return 3;
            return 0;
        }

        private string GetSelectedRendererCode()
        {
            return _cmbRenderer.SelectedIndex switch
            {
                1 => "D3D11",
                2 => "Vulkan",
                3 => "OpenGL",
                _ => "Auto"
            };
        }

        private int PriorityToIndex(string mode)
        {
            if (string.Equals(mode, "BelowNormal", StringComparison.OrdinalIgnoreCase)) return 1;
            if (string.Equals(mode, "Idle", StringComparison.OrdinalIgnoreCase)) return 2;
            return 0;
        }

        private string IndexToPriority(int idx)
        {
            return idx switch
            {
                1 => "BelowNormal",
                2 => "Idle",
                _ => "Normal"
            };
        }
    }
}
