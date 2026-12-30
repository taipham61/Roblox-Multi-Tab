using RobloxAccountManager.Models;
using RobloxAccountManager.UI.Controls;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RobloxAccountManager.UI
{
    public static class ThemeManager
    {
        public static AppSettings CurrentSettings { get; set; } = new AppSettings();

        public static Color Background => ParseHex(CurrentSettings.BackgroundHex, Color.FromArgb(14, 17, 24));
        public static Color Surface => ParseHex(CurrentSettings.SurfaceHex, Color.FromArgb(21, 26, 37));
        public static Color InputBg => ParseHex(CurrentSettings.InputBgHex, Color.FromArgb(11, 14, 20));
        public static Color Foreground => ParseHex(CurrentSettings.ForegroundHex, Color.FromArgb(248, 250, 252));
        public static Color Accent => ParseHex(CurrentSettings.AccentHex, Color.FromArgb(249, 115, 22));
        public static Color AccentCoral => Color.FromArgb(244, 63, 94);
        public static Color AccentOrangeWarm => Color.FromArgb(251, 146, 60);
        public static Color AccentSecondary => ParseHex(CurrentSettings.AccentSecondaryHex, Color.FromArgb(56, 189, 248));
        public static Color AccentBlue => Color.FromArgb(37, 99, 235);
        public static Color Border => ParseHex(CurrentSettings.BorderHex, Color.FromArgb(36, 45, 63));
        public static Color ButtonBg => ParseHex(CurrentSettings.ButtonBgHex, Color.FromArgb(27, 34, 48));

        public static Color MutedForeground => CurrentSettings.IsDarkMode
            ? Color.FromArgb(139, 149, 168)
            : Color.FromArgb(100, 116, 139);

        public static Color HeaderBg => CurrentSettings.IsDarkMode
            ? Color.FromArgb(17, 21, 32)
            : Color.FromArgb(255, 255, 255);

        public static Color ListHeaderBg => CurrentSettings.IsDarkMode
            ? Color.FromArgb(17, 22, 33)
            : Color.FromArgb(241, 245, 249);

        public static Color AltRowBg => CurrentSettings.IsDarkMode
            ? Color.FromArgb(18, 23, 34)
            : Color.FromArgb(248, 250, 252);

        public static Color SelectionBg => CurrentSettings.IsDarkMode
            ? Color.FromArgb(24, 43, 66)
            : Color.FromArgb(224, 242, 254);

        public static Color SelectionFg => CurrentSettings.IsDarkMode
            ? Color.FromArgb(248, 250, 252)
            : Color.FromArgb(15, 23, 42);

        public static Color CyanTintBg => CurrentSettings.IsDarkMode
            ? Color.FromArgb(19, 38, 58)
            : Color.FromArgb(224, 242, 254);

        public static Color CyanTintHoverBg => CurrentSettings.IsDarkMode
            ? Color.FromArgb(25, 53, 82)
            : Color.FromArgb(186, 230, 253);

        public static Color DangerBg => CurrentSettings.IsDarkMode
            ? Color.FromArgb(59, 25, 34)
            : Color.FromArgb(254, 226, 226);

        public static Color DangerBorder => CurrentSettings.IsDarkMode
            ? Color.FromArgb(127, 29, 29)
            : Color.FromArgb(252, 165, 165);

        public static Color DangerFg => CurrentSettings.IsDarkMode
            ? Color.FromArgb(251, 113, 133)
            : Color.FromArgb(220, 38, 38);

        public static Color StatusGreen => CurrentSettings.IsDarkMode
            ? Color.FromArgb(34, 197, 94)
            : Color.FromArgb(22, 163, 74);

        public static Color StatusRed => CurrentSettings.IsDarkMode
            ? Color.FromArgb(239, 68, 68)
            : Color.FromArgb(220, 38, 38);

        private static Image _logoEmblem;
        private static bool _logoAttempted;
        private static Icon _appIcon;
        private static bool _iconAttempted;

        public static Image LogoEmblem
        {
            get
            {
                if (!_logoAttempted)
                {
                    _logoAttempted = true;
                    try
                    {
                        var asm = Assembly.GetExecutingAssembly();
                        using Stream s = asm.GetManifestResourceStream("RobloxAccountManager.Assets.logo_emblem.png");
                        if (s != null)
                        {
                            using var tmp = Image.FromStream(s);
                            _logoEmblem = new Bitmap(tmp);
                        }
                    }
                    catch { _logoEmblem = null; }
                }
                return _logoEmblem;
            }
        }

        public static Icon AppIcon
        {
            get
            {
                if (!_iconAttempted)
                {
                    _iconAttempted = true;
                    try
                    {
                        var asm = Assembly.GetExecutingAssembly();
                        using Stream s = asm.GetManifestResourceStream("RobloxAccountManager.Assets.app.ico");
                        if (s != null)
                            _appIcon = new Icon(s);
                    }
                    catch { _appIcon = null; }
                }
                return _appIcon;
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, int[] attrValue, int attrSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        public static Color ParseHex(string hex, Color fallback)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(hex)) return fallback;
                return ColorTranslator.FromHtml(hex.Trim());
            }
            catch { return fallback; }
        }

        public static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        public static GraphicsPath CreateRoundedRectPath(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            int maxR = Math.Min(bounds.Width, bounds.Height) / 2;
            int r = Math.Max(0, Math.Min(radius, maxR));
            if (r == 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            int d = r * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void SetTitleBarTheme(IntPtr handle)
        {
            try
            {
                int val = CurrentSettings.IsDarkMode ? 1 : 0;
                if (DwmSetWindowAttribute(handle, 20, new[] { val }, 4) != 0)
                    DwmSetWindowAttribute(handle, 19, new[] { val }, 4);
            }
            catch { }
        }

        public static void ApplyScrollbarTheme(Control control)
        {
            if (control == null || !control.IsHandleCreated) return;
            try
            {
                SetWindowTheme(control.Handle, CurrentSettings.IsDarkMode ? "DarkMode_Explorer" : "", null);
            }
            catch { }
        }

        public static void ApplyTheme(Form form)
        {
            if (form == null) return;
            if (AppIcon != null)
            {
                try { form.Icon = AppIcon; } catch { }
            }
            if (form.IsHandleCreated)
                SetTitleBarTheme(form.Handle);
            form.BackColor = Background;
            form.ForeColor = Foreground;
            ApplyToControls(form.Controls);
            form.Invalidate(true);
        }

        public static void ApplyMenuTheme(ContextMenuStrip menu)
        {
            if (menu == null) return;
            bool hasCheckItems = Equals(menu.Tag, "CheckMenu");
            if (!hasCheckItems)
            {
                foreach (ToolStripItem checkItem in menu.Items)
                {
                    if (checkItem is ToolStripMenuItem cmi && (cmi.Checked || Equals(cmi.Tag, "Toggle")))
                    {
                        hasCheckItems = true;
                        break;
                    }
                }
            }

            menu.Renderer = new ThemedMenuRenderer();
            menu.BackColor = Surface;
            menu.ForeColor = Foreground;
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = hasCheckItems;
            menu.Padding = new Padding(4);
            foreach (ToolStripItem item in menu.Items)
            {
                item.BackColor = Surface;
                item.ForeColor = Foreground;
                if (item is ToolStripMenuItem mi)
                {
                    mi.Padding = new Padding(hasCheckItems ? 6 : 8, 5, 10, 5);
                    if (mi.HasDropDownItems)
                    {
                        foreach (ToolStripItem sub in mi.DropDownItems)
                        {
                            sub.BackColor = Surface;
                            sub.ForeColor = Foreground;
                        }
                    }
                }
            }
        }

        private static void ApplyToControls(Control.ControlCollection controls)
        {
            foreach (Control c in controls)
            {
                if (c is ModernCardPanel card)
                {
                    card.Invalidate();
                    ApplyToControls(card.Controls);
                }
                else if (c is ModernTextBox mt)
                {
                    mt.ApplyTheme();
                }
                else if (c is ModernButton mb)
                {
                    mb.Invalidate();
                }
                else if (c is DarkListView lv)
                {
                    lv.ApplyTheme();
                }
                else if (c is Button btn)
                {
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.BackColor = ButtonBg;
                    btn.ForeColor = Foreground;
                    btn.FlatAppearance.BorderSize = 1;
                    btn.FlatAppearance.BorderColor = Border;
                    btn.FlatAppearance.MouseOverBackColor = CurrentSettings.IsDarkMode
                        ? ControlPaint.Light(ButtonBg, 0.22f)
                        : ControlPaint.Dark(ButtonBg, 0.08f);
                    btn.FlatAppearance.MouseDownBackColor = Accent;
                }
                else if (c is TextBox tb)
                {
                    tb.BackColor = InputBg;
                    tb.ForeColor = Foreground;
                    tb.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (c is NumericUpDown nud)
                {
                    nud.BackColor = InputBg;
                    nud.ForeColor = Foreground;
                    nud.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (c is ComboBox cb)
                {
                    ThemeComboBox(cb);
                }
                else if (c is CheckBox chk)
                {
                    chk.BackColor = Color.Transparent;
                    chk.ForeColor = Foreground;
                }
                else if (c is Label lbl)
                {
                    if (!Equals(lbl.Tag, "KeepFore"))
                        lbl.ForeColor = Equals(lbl.Tag, "Muted") ? MutedForeground : Foreground;
                    if (!Equals(lbl.Tag, "KeepBack"))
                        lbl.BackColor = Color.Transparent;
                }
                else if (c is Panel pnl)
                {
                    if (Equals(pnl.Tag, "Header"))
                        pnl.BackColor = HeaderBg;
                    else if (Equals(pnl.Tag, "Surface"))
                        pnl.BackColor = Surface;
                    else if (Equals(pnl.Tag, "Transparent"))
                        pnl.BackColor = Color.Transparent;
                    else if (Equals(pnl.Tag, "KeepBack"))
                    {
                        // keep custom painted / assigned bg
                    }
                    else
                        pnl.BackColor = Background;
                    ApplyToControls(pnl.Controls);
                }
                else if (c is GroupBox gb)
                {
                    gb.BackColor = Surface;
                    gb.ForeColor = AccentSecondary;
                    ApplyToControls(gb.Controls);
                }
                else if (c.HasChildren)
                {
                    ApplyToControls(c.Controls);
                }
            }
        }

        public static void ThemeComboBox(ComboBox cb)
        {
            if (cb == null) return;
            cb.FlatStyle = FlatStyle.Flat;
            cb.BackColor = InputBg;
            cb.ForeColor = Foreground;
            if (cb.DrawMode != DrawMode.OwnerDrawFixed)
            {
                cb.DrawMode = DrawMode.OwnerDrawFixed;
                cb.ItemHeight = Math.Max(cb.ItemHeight, 18);
                cb.DrawItem += ComboBox_DrawItem;
            }
            cb.Invalidate();
        }

        private static void ComboBox_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (!(sender is ComboBox cb)) return;
            bool isEdit = (e.State & DrawItemState.ComboBoxEdit) != 0;
            bool selected = !isEdit && (e.State & DrawItemState.Selected) != 0;
            Color bg = selected ? SelectionBg : InputBg;
            using (var b = new SolidBrush(bg))
                e.Graphics.FillRectangle(b, e.Bounds);
            if (isEdit)
            {
                using var bp = new Pen(Border, 1f);
                e.Graphics.DrawRectangle(bp, e.Bounds.X, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 1), Math.Max(0, e.Bounds.Height - 1));
            }
            if (selected)
            {
                using var bar = new SolidBrush(AccentSecondary);
                e.Graphics.FillRectangle(bar, e.Bounds.X, e.Bounds.Y + 2, 3, Math.Max(0, e.Bounds.Height - 4));
            }
            if (e.Index >= 0 && e.Index < cb.Items.Count)
            {
                var r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 8), e.Bounds.Height);
                Color fg = !cb.Enabled ? MutedForeground : (selected ? SelectionFg : Foreground);
                TextRenderer.DrawText(e.Graphics, cb.GetItemText(cb.Items[e.Index]), cb.Font, r, fg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private class ThemedMenuRenderer : ToolStripProfessionalRenderer
        {
            public ThemedMenuRenderer() : base(new ThemedColorTable()) { }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using var b = new SolidBrush(Surface);
                e.Graphics.FillRectangle(b, e.AffectedBounds);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                var r = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
                using var pen = new Pen(Border);
                e.Graphics.DrawRectangle(pen, r);
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Selected ? SelectionFg : Foreground;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                if (e.Item.Selected)
                {
                    var rect = new Rectangle(2, 1, e.Item.Width - 5, e.Item.Height - 3);
                    using var path = CreateRoundedRectPath(rect, 5);
                    using var b = new SolidBrush(SelectionBg);
                    using var p = new Pen(Color.FromArgb(140, AccentSecondary));
                    e.Graphics.FillPath(b, path);
                    e.Graphics.DrawPath(p, path);
                }

                if (e.Item is ToolStripMenuItem mi && Equals(mi.Tag, "Toggle") && !mi.Checked)
                {
                    var box = new Rectangle(8, Math.Max(2, (mi.Height - 14) / 2), 14, 14);
                    using var bp = CreateRoundedRectPath(box, 4);
                    using var bg = new SolidBrush(InputBg);
                    using var pen = new Pen(Color.FromArgb(150, MutedForeground), 1.2f);
                    e.Graphics.FillPath(bg, bp);
                    e.Graphics.DrawPath(pen, bp);
                }
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                int y = e.Item.Height / 2;
                using var pen = new Pen(Border);
                e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int x = e.Item != null && Equals(e.Item.Tag, "Toggle")
                    ? 8
                    : Math.Max(4, e.ImageRectangle.X + (e.ImageRectangle.Width - 14) / 2);
                int y = e.Item != null
                    ? Math.Max(2, (e.Item.Height - 14) / 2)
                    : e.ImageRectangle.Y + 2;
                var r = new Rectangle(x, y, 14, 14);
                using var path = CreateRoundedRectPath(r, 4);
                using var b = new SolidBrush(AccentSecondary);
                e.Graphics.FillPath(b, path);
                using var pen = new Pen(Color.White, 1.8f);
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                e.Graphics.DrawLines(pen, new[]
                {
                    new Point(r.X + 3, r.Y + 7),
                    new Point(r.X + 6, r.Y + 10),
                    new Point(r.X + 11, r.Y + 4)
                });
            }
        }

        private class ThemedColorTable : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground => Surface;
            public override Color MenuBorder => Border;
            public override Color MenuItemBorder => AccentSecondary;
            public override Color MenuItemSelected => SelectionBg;
            public override Color ImageMarginGradientBegin => Surface;
            public override Color ImageMarginGradientMiddle => Surface;
            public override Color ImageMarginGradientEnd => Surface;
            public override Color CheckBackground => AccentSecondary;
            public override Color CheckSelectedBackground => AccentSecondary;
        }
    }
}
