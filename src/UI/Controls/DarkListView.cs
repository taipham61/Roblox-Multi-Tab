using RobloxAccountManager.Models;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RobloxAccountManager.UI.Controls
{
    public class DarkListView : ListView
    {
        public bool EnableStatusDot { get; set; } = false;
        public int StatusColumnIndex { get; set; } = 3;

        private readonly ImageList _rowHeightSpacer;
        private Font _headerFont;

        public DarkListView()
        {
            View = View.Details;
            FullRowSelect = true;
            HideSelection = false;
            OwnerDraw = true;
            DoubleBuffered = true;
            BorderStyle = BorderStyle.None;
            GridLines = false;
            HeaderStyle = ColumnHeaderStyle.Nonclickable;

            _rowHeightSpacer = new ImageList
            {
                ImageSize = new Size(1, 30),
                ColorDepth = ColorDepth.Depth32Bit
            };
            SmallImageList = _rowHeightSpacer;
            _headerFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        }

        public void StretchColumnToFill(int columnIndex)
        {
            if (Columns.Count == 0 || columnIndex < 0 || columnIndex >= Columns.Count) return;
            int otherWidth = 0;
            for (int i = 0; i < Columns.Count; i++)
            {
                if (i != columnIndex)
                    otherWidth += Columns[i].Width;
            }
            int avail = ClientSize.Width - otherWidth;
            if (avail >= 80)
                Columns[columnIndex].Width = avail;
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            using var b = new SolidBrush(ThemeManager.Surface);
            pevent.Graphics.FillRectangle(b, pevent.ClipRectangle);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _headerFont?.Dispose();
                _rowHeightSpacer?.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemeManager.ApplyScrollbarTheme(this);
        }

        public void ApplyTheme()
        {
            BackColor = ThemeManager.Surface;
            ForeColor = ThemeManager.Foreground;
            ThemeManager.ApplyScrollbarTheme(this);
            Invalidate();
        }

        protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
        {
            using (var b = new SolidBrush(ThemeManager.ListHeaderBg))
                e.Graphics.FillRectangle(b, e.Bounds);

            using (var pen = new Pen(ThemeManager.Border))
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

            Rectangle textRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 14), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, _headerFont ?? Font, textRect,
                ThemeManager.MutedForeground, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        protected override void OnDrawItem(DrawListViewItemEventArgs e)
        {
            // Handled in OnDrawSubItem
        }

        protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
        {
            bool selected = e.Item.Selected;
            Color bg = selected
                ? ThemeManager.SelectionBg
                : (e.ItemIndex % 2 == 1 ? ThemeManager.AltRowBg : ThemeManager.Surface);
            Color fg = selected ? ThemeManager.SelectionFg : ThemeManager.Foreground;

            using (var b = new SolidBrush(bg))
                e.Graphics.FillRectangle(b, e.Bounds);

            using (var pen = new Pen(Color.FromArgb(26, ThemeManager.Border)))
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

            if (selected && e.ColumnIndex == 0)
            {
                using var bar = new SolidBrush(ThemeManager.AccentSecondary);
                e.Graphics.FillRectangle(bar, e.Bounds.X, e.Bounds.Y + 2, 3, Math.Max(0, e.Bounds.Height - 4));
            }

            int textOffsetX = 10;
            if (EnableStatusDot && e.ColumnIndex == StatusColumnIndex && e.Item.Tag is Account acc)
            {
                Color dotColor = acc.PresenceType switch
                {
                    2 => Color.FromArgb(34, 197, 94),   // In Game
                    1 => Color.FromArgb(56, 189, 248),  // Online
                    3 => Color.FromArgb(168, 85, 247),  // Studio
                    _ => Color.FromArgb(100, 116, 139)  // Offline / Unknown
                };
                var prevSmooth = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int dy = e.Bounds.Y + (e.Bounds.Height - 8) / 2;
                using (var glow = new SolidBrush(Color.FromArgb(55, dotColor)))
                    e.Graphics.FillEllipse(glow, e.Bounds.X + 7, dy - 3, 14, 14);
                using (var db = new SolidBrush(dotColor))
                    e.Graphics.FillEllipse(db, e.Bounds.X + 10, dy, 8, 8);
                e.Graphics.SmoothingMode = prevSmooth;
                textOffsetX = 24;
            }

            Rectangle rect = new Rectangle(e.Bounds.X + textOffsetX, e.Bounds.Y, Math.Max(0, e.Bounds.Width - textOffsetX - 6), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Font, rect, fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }
}
