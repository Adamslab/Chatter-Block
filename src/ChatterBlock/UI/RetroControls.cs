using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    internal static class RoundedShape
    {
        internal static GraphicsPath Path(Rectangle r, int radius)
        {
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        internal static void Clip(Control c)
        {
            if (c.Width < 16 || c.Height < 16)
                return;
            using (var p = Path(c.ClientRectangle, 8))
            {
                var old = c.Region;
                c.Region = new Region(p);
                old?.Dispose();
            }
        }
    }

    internal class RetroButton : Button
    {
        internal RetroButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // The native flat-button background paints a square border behind our rounded outline.
            e.Graphics.Clear(Parent?.BackColor ?? BackColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? BackColor);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = RoundedShape.Path(new Rectangle(1, 1, Width - 3, Height - 3), 9))
            using (var fill = new SolidBrush(Enabled ? BackColor : RetroTheme.ShellEdge))
            using (var pen = new Pen(RetroTheme.Ink, 2))
            {
                e.Graphics.FillPath(fill, p);
                e.Graphics.DrawPath(pen, p);
            }

            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? ForeColor : Color.DimGray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (Focused)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -5, -5));
        }
    }

    internal sealed class ProtectionSwitch : CheckBox
    {
        internal ProtectionSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            AccessibleRole = AccessibleRole.CheckButton;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var track = new Rectangle(2, 5, 64, 24);
            using (var p = RoundedShape.Path(track, 12))
            using (var b = new SolidBrush(Checked ? Color.FromArgb(48, 130, 65) : Color.FromArgb(178, 50, 60)))
            using (var pen = new Pen(RetroTheme.Ink, 2))
            {
                e.Graphics.FillPath(b, p);
                e.Graphics.DrawPath(pen, p);
            }

            e.Graphics.FillEllipse(Brushes.White, Checked ? 45 : 5, 8, 18, 18);
            TextRenderer.DrawText(e.Graphics, Checked ? "ON" : "OFF", Font, new Rectangle(Checked ? 7 : 25, 6, 36, 23), Color.White, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(74, 0, Width - 74, Height), ForeColor, TextFormatFlags.VerticalCenter);
            if (Focused)
                ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle);
        }
    }
}
