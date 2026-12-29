using RobloxAccountManager.Models;
using RobloxAccountManager.Services;
using RobloxAccountManager.UI.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace RobloxAccountManager.UI
{
    public class ThemeEditorForm : Form
    {
        private readonly AppSettings _settings;
        private readonly Action _onThemeChanged;
        private readonly List<(Panel Swatch, Func<Color> Getter)> _swatches = new List<(Panel, Func<Color>)>();

        public ThemeEditorForm(AppSettings settings, Action onThemeChanged)
        {
            _settings = settings;
            _onThemeChanged = onThemeChanged;

            Text = L.T("theme.title");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(374, 412);
            Font = new Font("Segoe UI", 9f);

            var cardPresets = new ModernCardPanel { Location = new Point(12, 12), Size = new Size(350, 78) };
            var lblPreset = new Label { Text = L.T("theme.lbl_presets"), Location = new Point(14, 10), AutoSize = true, Font = new Font("Segoe UI", 9.2f, FontStyle.Bold) };
            var btnDark = new ModernButton { Text = L.T("theme.btn_dark"), Location = new Point(14, 35), Size = new Size(156, 30), Variant = ButtonVariant.PrimaryGradient };
            var btnLight = new ModernButton { Text = L.T("theme.btn_light"), Location = new Point(180, 35), Size = new Size(156, 30), Variant = ButtonVariant.SecondaryCyan };
            btnDark.Click += (s, e) => { _settings.ApplyDarkPreset(); ApplyAndSave(); };
            btnLight.Click += (s, e) => { _settings.ApplyLightPreset(); ApplyAndSave(); };
            cardPresets.Controls.AddRange(new Control[] { lblPreset, btnDark, btnLight });
            Controls.Add(cardPresets);

            var cardColors = new ModernCardPanel { Location = new Point(12, 102), Size = new Size(350, 260) };
            var lblCustom = new Label { Text = L.T("theme.lbl_custom"), Location = new Point(14, 10), AutoSize = true, Font = new Font("Segoe UI", 9.2f, FontStyle.Bold) };
            cardColors.Controls.Add(lblCustom);

            AddColorRow(cardColors, L.T("theme.color_bg"), 36, () => ThemeManager.Background, c => _settings.BackgroundHex = ThemeManager.ToHex(c));
            AddColorRow(cardColors, L.T("theme.color_surface"), 67, () => ThemeManager.Surface, c => _settings.SurfaceHex = ThemeManager.ToHex(c));
            AddColorRow(cardColors, L.T("theme.color_input"), 98, () => ThemeManager.InputBg, c => _settings.InputBgHex = ThemeManager.ToHex(c));
            AddColorRow(cardColors, L.T("theme.color_fg"), 129, () => ThemeManager.Foreground, c => _settings.ForegroundHex = ThemeManager.ToHex(c));
            AddColorRow(cardColors, L.T("theme.color_accent"), 160, () => ThemeManager.Accent, c => _settings.AccentHex = ThemeManager.ToHex(c));
            AddColorRow(cardColors, L.T("theme.color_accent2"), 191, () => ThemeManager.AccentSecondary, c => _settings.AccentSecondaryHex = ThemeManager.ToHex(c));
            AddColorRow(cardColors, L.T("theme.color_border"), 222, () => ThemeManager.Border, c => _settings.BorderHex = ThemeManager.ToHex(c));
            Controls.Add(cardColors);

            var btnClose = new ModernButton { Text = L.T("common.close"), Location = new Point(268, 372), Size = new Size(94, 30), Variant = ButtonVariant.Neutral };
            btnClose.Click += (s, e) => Close();
            Controls.Add(btnClose);

            Load += (s, e) => { RefreshSwatches(); ThemeManager.ApplyTheme(this); };
        }

        private void AddColorRow(Control parent, string label, int y, Func<Color> getter, Action<Color> setter)
        {
            var swatch = new Panel
            {
                Location = new Point(14, y + 4),
                Size = new Size(18, 18),
                Tag = "KeepBack"
            };
            swatch.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var path = ThemeManager.CreateRoundedRectPath(new Rectangle(0, 0, swatch.Width - 1, swatch.Height - 1), 4);
                using var b = new SolidBrush(getter());
                using var p = new Pen(ThemeManager.Border);
                e.Graphics.FillPath(b, path);
                e.Graphics.DrawPath(p, path);
            };
            _swatches.Add((swatch, getter));

            var btn = new ModernButton
            {
                Text = label,
                Location = new Point(40, y),
                Size = new Size(296, 26),
                TextAlign = ContentAlignment.MiddleLeft,
                Variant = ButtonVariant.Neutral
            };
            btn.Click += (s, e) =>
            {
                using var cd = new ColorDialog { Color = getter(), FullOpen = true };
                if (cd.ShowDialog(this) == DialogResult.OK)
                {
                    setter(cd.Color);
                    ApplyAndSave();
                }
            };
            parent.Controls.Add(swatch);
            parent.Controls.Add(btn);
        }

        private void RefreshSwatches()
        {
            foreach (var item in _swatches)
                item.Swatch.Invalidate();
        }

        private void ApplyAndSave()
        {
            StorageService.SaveSettings(_settings);
            _onThemeChanged?.Invoke();
            RefreshSwatches();
            ThemeManager.ApplyTheme(this);
        }
    }
}
