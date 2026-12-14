using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace M4SConverter
{
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(245, 246, 250);
        public static readonly Color Card = Color.White;
        public static readonly Color CardBorder = Color.FromArgb(231, 233, 241);
        public static readonly Color Text = Color.FromArgb(31, 36, 48);
        public static readonly Color Muted = Color.FromArgb(122, 129, 148);
        public static readonly Color Faint = Color.FromArgb(154, 161, 178);
        public static readonly Color Accent = Color.FromArgb(251, 114, 153);
        public static readonly Color AccentHover = Color.FromArgb(242, 92, 135);
        public static readonly Color AccentPressed = Color.FromArgb(224, 74, 118);
        public static readonly Color Field = Color.FromArgb(244, 245, 249);
        public static readonly Color Border = Color.FromArgb(228, 231, 239);
        public static readonly Color Disabled = Color.FromArgb(216, 220, 230);

        public static readonly Color LogBackground = Color.FromArgb(20, 23, 34);
        public static readonly Color LogBorder = Color.FromArgb(35, 40, 55);
        public static readonly Color LogText = Color.FromArgb(201, 206, 218);
        public static readonly Color LogDim = Color.FromArgb(138, 146, 166);
        public static readonly Color LogSuccess = Color.FromArgb(94, 211, 154);
        public static readonly Color LogWarn = Color.FromArgb(245, 184, 76);
        public static readonly Color LogError = Color.FromArgb(255, 107, 129);
        public static readonly Color LogTime = Color.FromArgb(104, 112, 132);

        public static GraphicsPath RoundRect(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = Math.Max(1, radius * 2);
            if (bounds.Width <= diameter || bounds.Height <= diameter)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class CardPanel : Panel
    {
        public int Radius { get; set; }
        public Color FillColor { get; set; }
        public Color BorderColor { get; set; }
        public bool DrawBorder { get; set; }

        public CardPanel()
        {
            Radius = 14;
            FillColor = Theme.Card;
            BorderColor = Theme.CardBorder;
            DrawBorder = true;
            BackColor = Theme.Background;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush back = new SolidBrush(BackColor))
            {
                e.Graphics.FillRectangle(back, ClientRectangle);
            }
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundRect(bounds, Radius))
            {
                using (SolidBrush fill = new SolidBrush(FillColor))
                {
                    e.Graphics.FillPath(fill, path);
                }
                if (DrawBorder)
                {
                    using (Pen pen = new Pen(BorderColor))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            }
        }
    }

    internal sealed class AccentButton : Button
    {
        private bool _hover;
        private bool _pressed;

        public Color NormalColor { get; set; }
        public Color HoverColor { get; set; }
        public Color PressedColor { get; set; }
        public int Radius { get; set; }

        public AccentButton()
        {
            NormalColor = Theme.Accent;
            HoverColor = Theme.AccentHover;
            PressedColor = Theme.AccentPressed;
            Radius = 10;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            ForeColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBack = Parent != null ? Parent.BackColor : Theme.Background;
            using (SolidBrush back = new SolidBrush(parentBack))
            {
                e.Graphics.FillRectangle(back, ClientRectangle);
            }

            Color fill = !Enabled
                ? Theme.Disabled
                : _pressed ? PressedColor : _hover ? HoverColor : NormalColor;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundRect(bounds, Radius))
            using (SolidBrush brush = new SolidBrush(fill))
            {
                e.Graphics.FillPath(brush, path);
            }

            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle,
                Enabled ? ForeColor : Color.FromArgb(150, 156, 172),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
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
            _pressed = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnEnabledChanged(e);
        }
    }

    internal sealed class GhostButton : Button
    {
        private bool _hover;
        private bool _pressed;

        public GhostButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            ForeColor = Theme.Text;
            Font = new Font("Microsoft YaHei UI", 9F);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBack = Parent != null ? Parent.BackColor : Theme.Card;
            using (SolidBrush back = new SolidBrush(parentBack))
            {
                e.Graphics.FillRectangle(back, ClientRectangle);
            }

            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill = !Enabled
                ? Color.FromArgb(246, 247, 250)
                : _pressed ? Color.FromArgb(235, 237, 244) : _hover ? Color.FromArgb(247, 248, 252) : Color.White;
            using (GraphicsPath path = Theme.RoundRect(bounds, 9))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(_hover && Enabled ? Color.FromArgb(214, 218, 230) : Theme.Border))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }

            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle,
                Enabled ? ForeColor : Theme.Faint,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine);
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
            _pressed = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }
    }

    internal sealed class ProgressStrip : Control
    {
        private int _value;

        public Color BarColor { get; set; }

        public int Value
        {
            get { return _value; }
            set
            {
                _value = Math.Max(0, Math.Min(100, value));
                Invalidate();
            }
        }

        public ProgressStrip()
        {
            BarColor = Theme.Accent;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush back = new SolidBrush(Parent != null ? Parent.BackColor : Theme.Background))
            {
                e.Graphics.FillRectangle(back, ClientRectangle);
            }
            Rectangle track = new Rectangle(0, 0, Width, Height);
            using (GraphicsPath path = Theme.RoundRect(track, Height / 2))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(232, 234, 242)))
            {
                e.Graphics.FillPath(brush, path);
            }
            if (Value <= 0)
            {
                return;
            }
            int width = Math.Max(Height, (int)Math.Round(Width * (Value / 100.0)));
            Rectangle fill = new Rectangle(0, 0, Math.Min(Width, width), Height);
            using (GraphicsPath path = Theme.RoundRect(fill, Height / 2))
            using (SolidBrush brush = new SolidBrush(BarColor))
            {
                e.Graphics.FillPath(brush, path);
            }
        }
    }

    internal sealed class HeaderPanel : Panel
    {
        public string VersionText { get; set; }

        public HeaderPanel()
        {
            VersionText = "";
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush brush = new LinearGradientBrush(
                       ClientRectangle,
                       Color.FromArgb(250, 108, 148),
                       Color.FromArgb(255, 158, 190),
                       15F))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }

            using (SolidBrush glow = new SolidBrush(Color.FromArgb(26, 255, 255, 255)))
            {
                e.Graphics.FillEllipse(glow, Width - 230, -120, 360, 360);
                e.Graphics.FillEllipse(glow, Width - 380, 40, 210, 210);
            }

            int iconSize = 46;
            int iconX = 30;
            int iconY = 32;
            Rectangle icon = new Rectangle(iconX, iconY, iconSize, iconSize);
            using (GraphicsPath path = Theme.RoundRect(icon, 13))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(45, 255, 255, 255)))
            using (Pen pen = new Pen(Color.FromArgb(90, 255, 255, 255)))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }

            PointF[] triangle =
            {
                new PointF(iconX + 18, iconY + 13),
                new PointF(iconX + 18, iconY + 33),
                new PointF(iconX + 34, iconY + 23)
            };
            using (SolidBrush white = new SolidBrush(Color.White))
            {
                e.Graphics.FillPolygon(white, triangle);
            }

            using (Font titleFont = new Font("Microsoft YaHei UI", 19F, FontStyle.Bold))
            using (Font subFont = new Font("Microsoft YaHei UI", 9F))
            using (Font versionFont = new Font("Segoe UI", 8.5F))
            {
                TextRenderer.DrawText(e.Graphics, "M4S 视频转换器", titleFont,
                    new Rectangle(iconX + iconSize + 14, 24, Width - 280, 38),
                    Color.White,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine);
                TextRenderer.DrawText(e.Graphics, "Bilibili 缓存音视频合并 · 全程本地处理",
                    subFont,
                    new Rectangle(iconX + iconSize + 16, 60, Width - 280, 24),
                    Color.FromArgb(220, 255, 255, 255),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine);
                if (!string.IsNullOrEmpty(VersionText))
                {
                    TextRenderer.DrawText(e.Graphics, VersionText, versionFont,
                        new Rectangle(Width - 180, Height - 34, 150, 20),
                        Color.FromArgb(195, 255, 255, 255),
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.SingleLine);
                }
            }
        }
    }
}
