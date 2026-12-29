using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RobloxAccountManager.UI.Controls
{
    public class ModernTextBox : Control
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private readonly TextBox _inner;
        private readonly bool _multiline;
        private string _placeholder = string.Empty;
        private bool _focused;
        private int _cornerRadius = 6;

        public TextBox InnerTextBox => _inner;

        public int CornerRadius
        {
            get => _cornerRadius;
            set { _cornerRadius = value; Invalidate(); }
        }

        public string Placeholder
        {
            get => _placeholder;
            set
            {
                _placeholder = value ?? string.Empty;
                UpdateCueBanner();
            }
        }

        public override string Text
        {
            get => _inner.Text;
            set => _inner.Text = value ?? string.Empty;
        }

        public bool UseSystemPasswordChar
        {
            get => _inner.UseSystemPasswordChar;
            set => _inner.UseSystemPasswordChar = value;
        }

        public bool ReadOnly
        {
            get => _inner.ReadOnly;
            set => _inner.ReadOnly = value;
        }

        public new event EventHandler TextChanged
        {
            add => _inner.TextChanged += value;
            remove => _inner.TextChanged -= value;
        }

        public ModernTextBox() : this(false) { }

        public ModernTextBox(bool multiline)
        {
            _multiline = multiline;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;
            Size = multiline ? new Size(200, 90) : new Size(160, 28);

            _inner = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Multiline = multiline,
                ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
                AcceptsReturn = multiline,
                Font = new Font("Segoe UI", 9f)
            };
            _inner.GotFocus += (s, e) => { _focused = true; Invalidate(); };
            _inner.LostFocus += (s, e) => { _focused = false; Invalidate(); };
            _inner.HandleCreated += (s, e) =>
            {
                UpdateCueBanner();
                ThemeManager.ApplyScrollbarTheme(_inner);
            };
            Controls.Add(_inner);

            Click += (s, e) => _inner.Focus();
            LayoutInner();
            ApplyTheme();
        }

        public void ApplyTheme()
        {
            _inner.BackColor = ThemeManager.InputBg;
            _inner.ForeColor = ThemeManager.Foreground;
            ThemeManager.ApplyScrollbarTheme(_inner);
            Invalidate();
        }

        private void UpdateCueBanner()
        {
            if (!_multiline && _inner.IsHandleCreated)
            {
                try { SendMessage(_inner.Handle, EM_SETCUEBANNER, (IntPtr)1, _placeholder); }
                catch { }
            }
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (_inner != null)
            {
                _inner.Font = Font;
                LayoutInner();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutInner();
        }

        private void LayoutInner()
        {
            if (_inner == null) return;
            if (_multiline)
            {
                _inner.SetBounds(8, 6, Math.Max(10, Width - 16), Math.Max(10, Height - 12));
            }
            else
            {
                int textH = _inner.PreferredHeight;
                int y = Math.Max(2, (Height - textH) / 2);
                _inner.SetBounds(9, y, Math.Max(10, Width - 18), textH);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            if (rect.Width <= 1 || rect.Height <= 1) return;

            using GraphicsPath path = ThemeManager.CreateRoundedRectPath(rect, _cornerRadius);
            using var bg = new SolidBrush(ThemeManager.InputBg);
            Color borderColor = _focused ? ThemeManager.AccentSecondary : ThemeManager.Border;
            using var pen = new Pen(borderColor, _focused ? 1.3f : 1f);
            g.FillPath(bg, path);
            g.DrawPath(pen, path);
        }
    }
}
