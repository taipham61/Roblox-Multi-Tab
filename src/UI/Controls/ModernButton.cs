using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RobloxAccountManager.UI.Controls
{
    public enum ButtonVariant
    {
        Neutral,
        PrimaryGradient,
        SecondaryCyan,
        Danger,
        ToggleActive
    }

    public class ModernButton : Control, IButtonControl
    {
        private bool _hover;
        private bool _pressed;
        private bool _isDefault;
        private ButtonVariant _variant = ButtonVariant.Neutral;
        private int _cornerRadius = 7;

        public ButtonVariant Variant
        {
            get => _variant;
            set { _variant = value; Invalidate(); }
        }

        public int CornerRadius
        {
            get => _cornerRadius;
            set { _cornerRadius = value; Invalidate(); }
        }

        public ContentAlignment TextAlign { get; set; } = ContentAlignment.MiddleCenter;
        public DialogResult DialogResult { get; set; } = DialogResult.None;

        public ModernButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.Selectable |
                ControlStyles.StandardClick,
                true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(100, 30);
        }

        public void NotifyDefault(bool value)
        {
            if (_isDefault != value)
            {
                _isDefault = value;
                Invalidate();
            }
        }

        public void PerformClick()
        {
            if (CanSelect && Enabled)
                OnClick(EventArgs.Empty);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_pressed)
            {
                _pressed = false;
                Invalidate();
            }
            base.OnMouseUp(e);
        }

        protected override void OnClick(EventArgs e)
        {
            if (!Enabled) return;
            base.OnClick(e);
            if (DialogResult != DialogResult.None)
            {
                Form f = FindForm();
                if (f != null) f.DialogResult = DialogResult;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                _pressed = true;
                Invalidate();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && _pressed)
            {
                _pressed = false;
                Invalidate();
                PerformClick();
                e.Handled = true;
            }
            base.OnKeyUp(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            if (rect.Width <= 1 || rect.Height <= 1) return;

            using GraphicsPath path = ThemeManager.CreateRoundedRectPath(rect, _cornerRadius);

            Color fg = ThemeManager.Foreground;
            Color borderColor = ThemeManager.Border;
            bool drawBorder = true;

            if (!Enabled)
            {
                using var disabledBg = new SolidBrush(Color.FromArgb(120, ThemeManager.ButtonBg));
                g.FillPath(disabledBg, path);
                borderColor = Color.FromArgb(90, ThemeManager.Border);
                fg = ThemeManager.MutedForeground;
            }
            else if (_variant == ButtonVariant.PrimaryGradient)
            {
                Color c1 = ThemeManager.AccentCoral;
                Color c2 = ThemeManager.Accent;
                if (_pressed)
                {
                    c1 = ControlPaint.Dark(c1, 0.14f);
                    c2 = ControlPaint.Dark(c2, 0.14f);
                }
                else if (_hover)
                {
                    c1 = ControlPaint.Light(c1, 0.12f);
                    c2 = ControlPaint.Light(c2, 0.12f);
                }
                using var grad = new LinearGradientBrush(rect, c1, c2, LinearGradientMode.Horizontal);
                g.FillPath(grad, path);
                fg = Color.White;
                drawBorder = _isDefault || Focused;
                borderColor = Color.FromArgb(160, Color.White);
            }
            else if (_variant == ButtonVariant.SecondaryCyan)
            {
                Color fill = _pressed
                    ? Color.FromArgb(220, ThemeManager.AccentBlue)
                    : (_hover ? ThemeManager.CyanTintHoverBg : ThemeManager.CyanTintBg);
                using var b = new SolidBrush(fill);
                g.FillPath(b, path);
                borderColor = _hover || Focused
                    ? ThemeManager.AccentSecondary
                    : Color.FromArgb(ThemeManager.CurrentSettings.IsDarkMode ? 130 : 180, ThemeManager.AccentSecondary);
                fg = _pressed
                    ? Color.White
                    : (ThemeManager.CurrentSettings.IsDarkMode ? ThemeManager.AccentSecondary : ThemeManager.AccentBlue);
            }
            else if (_variant == ButtonVariant.Danger)
            {
                Color fill = _pressed
                    ? ControlPaint.Dark(ThemeManager.DangerBg, 0.15f)
                    : (_hover ? (ThemeManager.CurrentSettings.IsDarkMode ? ControlPaint.Light(ThemeManager.DangerBg, 0.18f) : ControlPaint.Dark(ThemeManager.DangerBg, 0.08f)) : ThemeManager.DangerBg);
                using var b = new SolidBrush(fill);
                g.FillPath(b, path);
                borderColor = _hover ? ThemeManager.DangerFg : ThemeManager.DangerBorder;
                fg = ThemeManager.DangerFg;
            }
            else if (_variant == ButtonVariant.ToggleActive)
            {
                Color fill = _pressed
                    ? ControlPaint.Dark(ThemeManager.Accent, 0.15f)
                    : (_hover ? ControlPaint.Light(ThemeManager.Accent, 0.12f) : ThemeManager.Accent);
                using var b = new SolidBrush(fill);
                g.FillPath(b, path);
                fg = Color.White;
                borderColor = ThemeManager.AccentOrangeWarm;
            }
            else
            {
                Color fill = _pressed
                    ? Color.FromArgb(220, ThemeManager.SelectionBg)
                    : (_hover
                        ? (ThemeManager.CurrentSettings.IsDarkMode ? ControlPaint.Light(ThemeManager.ButtonBg, 0.16f) : ControlPaint.Dark(ThemeManager.ButtonBg, 0.06f))
                        : ThemeManager.ButtonBg);
                using var b = new SolidBrush(fill);
                g.FillPath(b, path);
                borderColor = _hover || Focused ? ThemeManager.AccentSecondary : ThemeManager.Border;
            }

            if (drawBorder)
            {
                using var pen = new Pen(borderColor, 1f);
                g.DrawPath(pen, path);
            }

            Rectangle textRect = GetTextRectangle();
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            if (TextAlign == ContentAlignment.MiddleLeft || TextAlign == ContentAlignment.TopLeft || TextAlign == ContentAlignment.BottomLeft)
                flags |= TextFormatFlags.Left;
            else
                flags |= TextFormatFlags.HorizontalCenter;

            TextRenderer.DrawText(g, Text, Font, textRect, fg, flags);
            PaintOverlay(g, rect, fg);
        }

        protected virtual Rectangle GetTextRectangle()
        {
            int pad = Width <= 56 ? 3 : 8;
            return new Rectangle(pad, 0, Math.Max(0, Width - pad * 2), Height);
        }

        protected virtual void PaintOverlay(Graphics g, Rectangle rect, Color fg) { }
    }

    public class ModernDropdownButton : ModernButton
    {
        public ContextMenuStrip Menu { get; set; }
        public bool OpenMenuOnWholeClick { get; set; } = false;
        private const int ChevronZoneWidth = 24;
        private bool _suppressNextClick;

        protected override Rectangle GetTextRectangle()
        {
            int rightReserve = OpenMenuOnWholeClick ? 20 : ChevronZoneWidth + 4;
            return new Rectangle(8, 0, Math.Max(0, Width - rightReserve - 8), Height);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            _suppressNextClick = false;
            if (e.Button == MouseButtons.Left && Menu != null && Enabled &&
                (OpenMenuOnWholeClick || e.X >= Width - ChevronZoneWidth))
            {
                _suppressNextClick = true;
                ThemeManager.ApplyMenuTheme(Menu);
                Menu.Show(this, new Point(0, Height + 2));
                return;
            }
            base.OnMouseDown(e);
        }

        protected override void OnClick(EventArgs e)
        {
            if (_suppressNextClick)
            {
                _suppressNextClick = false;
                return;
            }
            if (OpenMenuOnWholeClick && Menu != null)
            {
                ThemeManager.ApplyMenuTheme(Menu);
                Menu.Show(this, new Point(0, Height + 2));
                return;
            }
            base.OnClick(e);
        }

        protected override void PaintOverlay(Graphics g, Rectangle rect, Color fg)
        {
            int divX = Width - ChevronZoneWidth;
            if (!OpenMenuOnWholeClick)
            {
                using var divPen = new Pen(Color.FromArgb(65, fg), 1f);
                g.DrawLine(divPen, divX, 7, divX, Height - 8);
            }

            int cx = Width - (ChevronZoneWidth / 2);
            int cy = Height / 2;
            using var pen = new Pen(fg, 1.6f);
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            pen.LineJoin = LineJoin.Round;
            g.DrawLines(pen, new[]
            {
                new Point(cx - 4, cy - 2),
                new Point(cx, cy + 2),
                new Point(cx + 4, cy - 2)
            });
        }
    }
}
