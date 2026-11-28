using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public class RetroForm : Form
    {
        private const int CaptionHeight = 44;
        private const int EdgeWidth = 3;
        private readonly Panel caption;
        private readonly WindowFrame frame;
        private readonly Label captionText;
        private readonly Button minimize, maximize, close;
        private bool chromeReady;

        public RetroForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            Padding = new Padding(EdgeWidth, CaptionHeight + EdgeWidth, EdgeWidth, EdgeWidth);
            DoubleBuffered = true;
            frame = new WindowFrame();
            Controls.Add(frame);
            caption = new Panel { Height = CaptionHeight, BackColor = RetroTheme.Shell };
            captionText = new Label { AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(40, 0, 0, 0) };
            minimize = CaptionButton("_", "Minimize window", (s, e) => WindowState = FormWindowState.Minimized);
            maximize = CaptionButton("[]", "Maximize or restore window", (s, e) => ToggleMaximize());
            close = CaptionButton("X", "Close window", (s, e) => Close());
            caption.Controls.AddRange(new Control[] { captionText, minimize, maximize, close });
            Controls.Add(caption);
            caption.Paint += PaintCaption;
            caption.MouseDown += DragCaption;
            captionText.MouseDown += DragCaption;
            TextChanged += (s, e) => captionText.Text = Text.ToUpperInvariant();
        }

        private static Button CaptionButton(string text, string accessibleName, EventHandler click)
        {
            var button = new CircularCaptionButton { Text = text, AccessibleName = accessibleName, TabStop = true };
            button.Click += click;
            return button;
        }

        protected override void OnLoad(EventArgs e)
        {
            if (!chromeReady)
            {
                chromeReady = true;
                // Custom chrome must not shrink the controls below it.
                ClientSize = new Size(ClientSize.Width, ClientSize.Height + CaptionHeight + EdgeWidth * 2);
            }
            LayoutCaption();
            base.OnLoad(e);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (caption != null)
            {
                LayoutCaption();
                UpdateFrame();
            }
        }

        private void LayoutCaption()
        {
            caption.SetBounds(EdgeWidth, EdgeWidth, Math.Max(0, ClientSize.Width - EdgeWidth * 2), CaptionHeight);
            caption.BackColor = RetroTheme.Shell;
            captionText.BackColor = RetroTheme.Shell;
            captionText.ForeColor = RetroTheme.CaptionInk;
            captionText.Text = Text.ToUpperInvariant();
            captionText.Font = RetroTheme.Body;
            minimize.Visible = MinimizeBox;
            maximize.Visible = MaximizeBox;
            int right = caption.Width - 14;
            foreach (Button button in new[] { close, maximize, minimize })
            {
                button.AutoSize = false;
                button.MinimumSize = Size.Empty;
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.MouseOverBackColor = button == close ? Color.FromArgb(230, 200, 210) : RetroTheme.Screen;
                button.BackColor = RetroTheme.Shell;
                button.ForeColor = button == close ? RetroTheme.Accent : RetroTheme.Ink;
                button.Font = RetroTheme.Body;
                if (button == minimize && !MinimizeBox || button == maximize && !MaximizeBox) continue;
                right -= 32;
                button.SetBounds(right, 6, 32, 32);
                right -= 6;
            }
            captionText.SetBounds(36, 0, Math.Max(0, right - 36), CaptionHeight - 2);
            captionText.Padding = new Padding(3, 0, 0, 0);
        }

        private void PaintCaption(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var edge = new Pen(RetroTheme.ShellEdge))
            using (var light = new Pen(RetroTheme.ShellLight))
            using (var ink = new Pen(RetroTheme.CaptionInk, 1.4F))
            using (var lcd = new SolidBrush(RetroTheme.Screen))
            {
                e.Graphics.DrawLine(edge, 0, CaptionHeight - 2, caption.Width, CaptionHeight - 2);
                e.Graphics.DrawLine(light, 0, CaptionHeight - 1, caption.Width, CaptionHeight - 1);
                e.Graphics.FillRectangle(lcd, 17, 13, 12, 15);
                e.Graphics.DrawRectangle(ink, 16, 12, 14, 19);
                e.Graphics.DrawRectangle(ink, 19, 15, 8, 6);
                e.Graphics.DrawLine(ink, 19, 25, 23, 25);
                e.Graphics.DrawLine(ink, 21, 23, 21, 27);
                e.Graphics.DrawEllipse(ink, 25, 24, 2, 2);
            }
        }

        private void ToggleMaximize()
        {
            if (!MaximizeBox) return;
            MaximizedBounds = Screen.FromControl(this).WorkingArea;
            WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        }

        private void DragCaption(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (e.Clicks == 2) { ToggleMaximize(); return; }
            ReleaseCapture();
            SendMessage(Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // The custom frame owns the corner shape; a second DWM clip can trim its stroke.
            int round = 1;
            try { DwmSetWindowAttribute(Handle, 33, ref round, sizeof(int)); }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            UpdateCorners();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateCorners();
        }

        private void UpdateCorners()
        {
            Region old = Region;
            if (WindowState != FormWindowState.Normal || Width < 20 || Height < 20) Region = null;
            else
            {
                // Windows 10 cannot round a borderless window through DWM.
                using (var path = Outline(0)) Region = new Region(path);
            }
            old?.Dispose();
            UpdateFrame();
            Invalidate();
        }

        private GraphicsPath Outline(float inset)
        {
            var path = new GraphicsPath();
            float right = ClientSize.Width - inset, bottom = ClientSize.Height - inset;
            if (WindowState != FormWindowState.Normal)
                path.AddRectangle(new RectangleF(inset, inset, Math.Max(1, right - inset), Math.Max(1, bottom - inset)));
            else
            {
                float diameter = 44 - inset * 2;
                float lowerRight = Math.Min(96, Math.Min(ClientSize.Width, ClientSize.Height) / 2) - inset * 2;
                path.AddArc(inset, inset, diameter, diameter, 180, 90);
                path.AddArc(right - diameter, inset, diameter, diameter, 270, 90);
                path.AddArc(right - lowerRight, bottom - lowerRight, lowerRight, lowerRight, 0, 90);
                path.AddArc(inset, bottom - diameter, diameter, diameter, 90, 90);
                path.CloseFigure();
            }
            return path;
        }

        private void UpdateFrame()
        {
            if (frame == null || ClientSize.Width < 44 || ClientSize.Height < 44) return;
            frame.Bounds = ClientRectangle;
            using (var outer = Outline(0))
            using (var inner = Outline(EdgeWidth))
            {
                var border = new Region(outer);
                border.Exclude(inner);
                Region old = frame.Region;
                frame.Region = border;
                old?.Dispose();
            }
            if (Controls.GetChildIndex(frame) != 0) frame.BringToFront();
            frame.Invalidate();
            foreach (Control child in Controls)
            {
                if (child == frame || child.Width <= 0 || child.Height <= 0) continue;
                using (var path = Outline(EdgeWidth))
                using (var transform = new Matrix())
                {
                    transform.Translate(-child.Left, -child.Top);
                    path.Transform(transform);
                    var clipped = new Region(path);
                    clipped.Intersect(child.ClientRectangle);
                    Region old = child.Region;
                    child.Region = clipped;
                    old?.Dispose();
                }
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0084 && MaximizeBox && WindowState == FormWindowState.Normal)
            {
                long packed = message.LParam.ToInt64();
                Point point = PointToClient(new Point(unchecked((short)packed), unchecked((short)(packed >> 16))));
                bool left = point.X < 7, right = point.X >= ClientSize.Width - 7;
                bool top = point.Y < 7, bottom = point.Y >= ClientSize.Height - 7;
                int hit = top && left ? 13 : top && right ? 14 : bottom && left ? 16 : bottom && right ? 17
                    : left ? 10 : right ? 11 : top ? 12 : bottom ? 15 : 0;
                if (hit != 0) { message.Result = (IntPtr)hit; return; }
            }
            base.WndProc(ref message);
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
    }

    internal sealed class WindowFrame : Control
    {
        internal WindowFrame()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }

        // A separate top layer keeps child backgrounds from cutting into the curved edge.
        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Region != null) e.Graphics.FillRegion(Brushes.Black, Region);
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0084) { message.Result = (IntPtr)(-1); return; }
            base.WndProc(ref message);
        }
    }

    internal sealed class CircularCaptionButton : Button
    {
        private bool hovered, pressed;

        internal CircularCaptionButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = e.Button == MouseButtons.Left; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var graphics = e.Graphics;
            graphics.Clear(RetroTheme.Shell);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            bool isClose = AccessibleName == "Close window";
            var circle = new RectangleF(2, pressed ? 3 : 2, Width - 5, Height - 5);
            Color fill = isClose ? RetroTheme.Accent : hovered ? RetroTheme.ShellLight : RetroTheme.Shell;
            using (var shadow = new SolidBrush(RetroTheme.ShellEdge))
            using (var brush = new LinearGradientBrush(circle, ControlPaint.Light(fill, 0.12F), fill, LinearGradientMode.Vertical))
            using (var edge = new Pen(isClose ? Color.FromArgb(115, 34, 70) : RetroTheme.ShellEdge, 1))
            using (var highlight = new Pen(Color.FromArgb(170, RetroTheme.ShellLight), 1))
            using (var icon = new Pen(isClose ? Color.White : RetroTheme.CaptionInk, 1.6F))
            {
                graphics.FillEllipse(shadow, circle.X, circle.Y + 2, circle.Width, circle.Height);
                graphics.FillEllipse(brush, circle);
                graphics.DrawEllipse(edge, circle);
                graphics.DrawArc(highlight, circle.X + 1, circle.Y + 1, circle.Width - 2, circle.Height - 2, 190, 150);
                float centerX = Width / 2F, centerY = Height / 2F + (pressed ? 1 : 0);
                if (isClose)
                {
                    graphics.DrawLine(icon, centerX - 3, centerY - 3, centerX + 3, centerY + 3);
                    graphics.DrawLine(icon, centerX + 3, centerY - 3, centerX - 3, centerY + 3);
                }
                else if (AccessibleName == "Minimize window") graphics.DrawLine(icon, centerX - 4, centerY + 3, centerX + 4, centerY + 3);
                else graphics.DrawRectangle(icon, centerX - 3, centerY - 3, 6, 6);
                if (Focused && ShowFocusCues) graphics.DrawEllipse(icon, circle.X + 4, circle.Y + 4, circle.Width - 8, circle.Height - 8);
            }
        }
    }
}
