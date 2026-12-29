using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RobloxAccountManager.UI.Controls
{
    public class ModernCardPanel : Panel
    {
        private int _cornerRadius = 10;

        public int CornerRadius
        {
            get => _cornerRadius;
            set { _cornerRadius = value; Invalidate(); }
        }

        public ModernCardPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            if (rect.Width <= 1 || rect.Height <= 1) return;

            using GraphicsPath path = ThemeManager.CreateRoundedRectPath(rect, _cornerRadius);
            using var fill = new SolidBrush(ThemeManager.Surface);
            using var pen = new Pen(ThemeManager.Border, 1f);
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        }
    }
}
