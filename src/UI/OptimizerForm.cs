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
        private readonly ComboBox _cmbPriority;
        private readonly CheckBox _chkCompact;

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
            ClientSize = new Size(536, 566);
            Font = new Font("Segoe UI", 9f);

            // --- CARD 1: PRESETS ---
            var cardPresets = new ModernCardPanel { Location = new Point(12, 12), Size = new Size(512, 98) };
            var lblPresetTitle = new Label
            {
                Text = L.T("opt.grp_presets"),
                Location = new Point(14, 10),
                AutoSize = true,
                Font = _sectionFont,
                UseMnemonic = false
            };

            _btnPresetDefault = new ModernButton { Text = L.T("opt.preset_default"), Location = new Point(14, 36), Size = new Size(115, 30) };
            _btnPresetBalanced = new ModernButton { Text = L.T("opt.preset_balanced"), Location = new Point(137, 36), Size = new Size(115, 30) };
            _btnPresetLow = new ModernButton { Text = L.T("opt.preset_low"), Location = new Point(260, 36), Size = new Size(115, 30) };
            _btnPresetUltra = new ModernButton { Text = L.T("opt.preset_ultra"), Location = new Point(383, 36), Size = new Size(115, 30) };

            _btnPresetDefault.Click += (s, e) => SelectPreset("Default");
            _btnPresetBalanced.Click += (s, e) => SelectPreset("Balanced");
            _btnPresetLow.Click += (s, e) => SelectPreset("LowMultiTab");
            _btnPresetUltra.Click += (s, e) => SelectPreset("UltraAfk");

            _lblPresetSummary = new Label
            {
                Location = new Point(14, 72),
                Size = new Size(484, 20),
                Tag = "Muted",
                Font = new Font("Segoe UI", 8.2f),
                AutoEllipsis = true,
                UseMnemonic = false
            };
            cardPresets.Controls.AddRange(new Control[] { lblPresetTitle, _btnPresetDefault, _btnPresetBalanced, _btnPresetLow, _btnPresetUltra, _lblPresetSummary });
            Controls.Add(cardPresets);

            // --- CARD 2: GRAPHICS & FPS ---
            var cardGfx = new ModernCardPanel { Location = new Point(12, 122), Size = new Size(512, 198) };
            var lblGfxTitle = new Label
            {
                Text = L.T("opt.grp_graphics"),
                Location = new Point(14, 10),
                AutoSize = true,
                Font = _sectionFont,
                UseMnemonic = false
            };

            _chkShadows = new CheckBox { Text = L.T("opt.chk_shadows"), Location = new Point(14, 38), AutoSize = true, UseMnemonic = false };
            _chkPostFx = new CheckBox { Text = L.T("opt.chk_postfx"), Location = new Point(14, 64), AutoSize = true, UseMnemonic = false };
            _chkGrass = new CheckBox { Text = L.T("opt.chk_grass"), Location = new Point(14, 90), AutoSize = true, UseMnemonic = false };
            _chkTextures = new CheckBox { Text = L.T("opt.chk_textures"), Location = new Point(14, 116), AutoSize = true, UseMnemonic = false };
            _chkDpi = new CheckBox { Text = L.T("opt.chk_dpi"), Location = new Point(14, 142), AutoSize = true, UseMnemonic = false };
            _chkMute = new CheckBox { Text = L.T("opt.chk_mute"), Location = new Point(14, 168), AutoSize = true, UseMnemonic = false };

            var lblQuality = new Label { Text = L.T("opt.lbl_quality"), Location = new Point(304, 38), AutoSize = true, Tag = "Muted", Font = new Font("Segoe UI", 8.3f, FontStyle.Bold) };
            _cmbQuality = new ComboBox { Location = new Point(304, 57), Size = new Size(192, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbQuality.Items.Add(L.T("opt.quality_auto"));
            _cmbQuality.Items.Add(L.T("opt.quality_lowest"));
            for (int i = 2; i <= 9; i++) _cmbQuality.Items.Add(i.ToString());
            _cmbQuality.Items.Add(L.T("opt.quality_max"));

            var lblRenderer = new Label { Text = L.T("opt.lbl_renderer"), Location = new Point(304, 90), AutoSize = true, Tag = "Muted", Font = new Font("Segoe UI", 8.3f, FontStyle.Bold) };
            _cmbRenderer = new ComboBox { Location = new Point(304, 109), Size = new Size(192, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbRenderer.Items.AddRange(new object[] { L.T("opt.renderer_auto"), "Direct3D 11", "Vulkan", "OpenGL" });

            _chkFps = new CheckBox { Text = L.T("opt.chk_fps"), Location = new Point(304, 143), AutoSize = true, UseMnemonic = false };
            _numFps = new NumericUpDown { Location = new Point(416, 140), Size = new Size(80, 24), Minimum = 5, Maximum = 999, Value = 120 };

            // Quick FPS chips: 15, 30, 60, 120
            int[] presets = { 15, 30, 60, 120 };
            for (int i = 0; i < presets.Length; i++)
            {
                int val = presets[i];
                var chip = new ModernButton
                {
                    Text = val.ToString(),
                    Location = new Point(304 + i * 49, 168),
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
            var cardRam = new ModernCardPanel { Location = new Point(12, 332), Size = new Size(512, 178) };
            var lblRamTitle = new Label
            {
                Text = L.T("opt.grp_ram"),
                Location = new Point(14, 10),
                AutoSize = true,
                Font = _sectionFont,
                UseMnemonic = false
            };
            _lblRamBadge = new Label
            {
                Location = new Point(290, 12),
                Size = new Size(206, 20),
                TextAlign = ContentAlignment.MiddleRight,
                Tag = "KeepFore",
                ForeColor = ThemeManager.AccentSecondary,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };

            _chkAutoTrim = new CheckBox { Text = L.T("opt.chk_autotrim"), Location = new Point(14, 40), AutoSize = true, UseMnemonic = false };
            var lblInterval = new Label { Text = L.T("opt.lbl_interval"), Location = new Point(304, 42), AutoSize = true, Tag = "Muted" };
            _numInterval = new NumericUpDown { Location = new Point(422, 39), Size = new Size(74, 24), Minimum = 15, Maximum = 600, Value = 60 };

            var lblPriority = new Label { Text = L.T("opt.lbl_priority"), Location = new Point(14, 72), AutoSize = true };
            _cmbPriority = new ComboBox { Location = new Point(182, 68), Size = new Size(216, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbPriority.Items.AddRange(new object[] { L.T("opt.prio_normal"), L.T("opt.prio_below"), L.T("opt.prio_idle") });

            _chkCompact = new CheckBox { Text = L.T("opt.chk_compact"), Location = new Point(14, 102), AutoSize = true, UseMnemonic = false };

            var btnTrimNow = new ModernButton
            {
                Text = L.T("opt.btn_trim_now"),
                Location = new Point(14, 134),
                Size = new Size(154, 32),
                Variant = ButtonVariant.SecondaryCyan,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold)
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

            var btnAfkGrid = new ModernButton
            {
                Text = L.T("opt.btn_afk_grid"),
                Location = new Point(179, 134),
                Size = new Size(154, 32),
                Variant = ButtonVariant.Neutral
            };
            btnAfkGrid.Click += (s, e) =>
            {
                if (GameOptimizerService.ArrangeAfkCompactTiles(Screen.FromControl(this)) == 0)
                    MessageBox.Show(L.T("multi.no_tabs_arrange"), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            var btnCleanCache = new ModernButton
            {
                Text = L.T("opt.btn_clean_cache"),
                Location = new Point(344, 134),
                Size = new Size(154, 32),
                Variant = ButtonVariant.Neutral
            };
            btnCleanCache.Click += (s, e) =>
            {
                var (files, mb) = GameOptimizerService.CleanRobloxCache();
                MessageBox.Show(L.F("opt.msg_cache_done_fmt", files, mb), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            cardRam.Controls.AddRange(new Control[]
            {
                lblRamTitle, _lblRamBadge, _chkAutoTrim, lblInterval, _numInterval,
                lblPriority, _cmbPriority, _chkCompact,
                btnTrimNow, btnAfkGrid, btnCleanCache
            });
            Controls.Add(cardRam);

            // --- FOOTER BUTTONS ---
            var btnRestore = new ModernButton
            {
                Text = L.T("opt.btn_restore"),
                Location = new Point(12, 522),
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
                    _onApplied?.Invoke();
                    MessageBox.Show(L.T("opt.msg_restore_done"), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };

            var btnApply = new ModernButton
            {
                Text = L.T("opt.btn_apply"),
                Location = new Point(292, 522),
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
                GameOptimizerService.ApplyCpuPriorityToRunningTabs(_settings.CpuPriorityMode);
                _onApplied?.Invoke();
                MessageBox.Show(L.T("opt.msg_apply_done"), L.T("opt.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            };

            var btnClose = new ModernButton
            {
                Text = L.T("common.close"),
                Location = new Point(438, 522),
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
            _cmbPriority.SelectedIndexChanged += markCustom;
            _chkCompact.CheckedChanged += markCustom;

            _memTimer = new System.Windows.Forms.Timer { Interval = 2000, Enabled = true };
            _memTimer.Tick += (s, e) => RefreshRamBadge();
            FormClosing += (s, e) => _memTimer.Stop();

            Load += (s, e) =>
            {
                ThemeManager.ApplyTheme(this);
                _lblRamBadge.ForeColor = ThemeManager.AccentSecondary;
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
            var temp = new AppSettings { RendererMode = _settings.RendererMode };
            GameOptimizerService.ApplyPresetToSettings(temp, preset);
            temp.RendererMode = preset == "Default" ? "Auto" : GetSelectedRendererCode();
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
                _cmbPriority.SelectedIndex = PriorityToIndex(s.CpuPriorityMode);
                _chkCompact.Checked = s.CompactAfkWindow;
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
            s.CpuPriorityMode = IndexToPriority(_cmbPriority.SelectedIndex);
            s.CompactAfkWindow = _chkCompact.Checked;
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
