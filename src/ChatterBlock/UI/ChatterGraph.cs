using System;
using System.Drawing;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    internal sealed class ChatterGraph : Control
    {
        internal KeyChatterSummary Summary;
        private int selected = -1;
        internal ChatterGraph()
        {
            DoubleBuffered = true;
            TabStop = true;
            AccessibleName = "Chatter timing histogram; hover or click a bar for details";
            MinimumSize = new Size(300, 120);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            selected = Math.Max(0, Math.Min(7, (e.X - 40) * 8 / Math.Max(1, Width - 60)));
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            selected = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            selected = Math.Max(0, Math.Min(7, (e.X - 40) * 8 / Math.Max(1, Width - 60)));
            Focus();
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right)
            {
                selected = Math.Max(0, Math.Min(7, selected + (e.KeyCode == Keys.Left ? -1 : 1)));
                e.Handled = true;
                Invalidate();
            }

            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Summary == null)
            {
                TextRenderer.DrawText(e.Graphics, "Select a key above to inspect its timing distribution.", Font, new Point(8, 16), ForeColor);
                return;
            }

            var bins = Summary.Buckets;
            long max = 1;
            foreach (long n in bins)
                max = Math.Max(max, n);
            int w = Math.Max(1, (Width - 60) / 8), h = Height - 70;
            for (int i = 0; i < 8; i++)
            {
                int bh = (int)(bins[i] * (double)h / max);
                using (var b = new SolidBrush(i == selected ? RetroTheme.Accent : RetroTheme.Ink))
                    e.Graphics.FillRectangle(b, 40 + i * w, 20 + h - bh, w - 6, Math.Max(1, bh));
                TextRenderer.DrawText(e.Graphics, i == 7 ? "175+" : (i * 25).ToString(), Font, new Point(40 + i * w, 25 + h), ForeColor);
            }

            string detail = selected < 0 ? Summary.Key.Stringify() + " / rounded gaps (ms) - hover a bar" : string.Format("{0}: {1} blocked repeats", selected == 7 ? "175+ ms" : (selected * 25) + "-" + (selected * 25 + 24) + " ms", bins[selected]);
            TextRenderer.DrawText(e.Graphics, detail, Font, new Point(8, Height - 24), ForeColor);
        }
    }
}
