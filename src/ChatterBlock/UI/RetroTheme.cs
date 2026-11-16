using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    internal static class RetroTheme
    {
        internal static readonly Color Shell = Color.FromArgb(211, 209, 221);
        internal static readonly Color ShellEdge = Color.FromArgb(160, 157, 176);
        internal static readonly Color ShellLight = Color.FromArgb(241, 239, 247);
        internal static readonly Color CaptionInk = Color.FromArgb(75, 79, 111);
        internal static readonly Color Screen = Color.FromArgb(173, 191, 114);
        internal static readonly Color Ink = Color.FromArgb(39, 57, 37);
        internal static readonly Color Accent = Color.FromArgb(157, 44, 92);
        internal static readonly Font Body = new Font("Consolas", 10F, FontStyle.Bold);
        internal static readonly Font Heading = new Font("Consolas", 17F, FontStyle.Bold);
        internal static readonly Font Display = new Font("Consolas", 26F, FontStyle.Bold);

        internal static void Apply(Control root, bool screen = false)
        {
            screen = screen || root is TabPage;
            root.BackColor = screen ? Screen : Shell;
            root.ForeColor = screen ? Ink : CaptionInk;
            root.Font = Body;
            if (root is Label)
                root.Margin = new Padding(root.Margin.Left, 1, root.Margin.Right, 1);
            foreach (Control child in root.Controls) Apply(child, screen);
            var button = root as Button;
            if (button != null)
            {
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = button is RetroButton ? 0 : 2;
                button.BackColor = Shell;
                button.ForeColor = Accent;
                button.AutoSize = true;
                button.MinimumSize = new Size(0, 32);
                button.Cursor = Cursors.Hand;
            }
            if (root is TabPage) { root.SizeChanged += (s,e) => RoundedShape.Clip(root); RoundedShape.Clip(root); }
            var grid = root as DataGridView;
            if (grid != null)
            {
                grid.BackgroundColor = Screen;
                grid.BorderStyle = BorderStyle.None;
                grid.GridColor = Color.FromArgb(168, 184, 126);
                grid.EnableHeadersVisualStyles = false;
                grid.ColumnHeadersDefaultCellStyle.BackColor = Ink;
                grid.ColumnHeadersDefaultCellStyle.ForeColor = Screen;
                grid.ColumnHeadersDefaultCellStyle.Font = root.Font;
                grid.DefaultCellStyle.BackColor = Screen;
                grid.DefaultCellStyle.ForeColor = Ink;
                grid.DefaultCellStyle.SelectionBackColor = Ink;
                grid.DefaultCellStyle.SelectionForeColor = Screen;
                grid.RowHeadersVisible = false;
                grid.RowTemplate.Height = 24;
                grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            }
        }
    }

    internal sealed class AlignedFlowPanel : FlowLayoutPanel
    {
        private bool aligning;

        protected override void OnLayout(LayoutEventArgs e)
        {
            if (aligning) return;
            base.OnLayout(e);
            if (FlowDirection != FlowDirection.LeftToRight) return;
            aligning = true;
            SuspendLayout();
            try
            {
                var row = new List<Control>();
                Control previous = null;
                foreach (Control child in Controls)
                {
                    if (previous != null && child.Left < previous.Right)
                    {
                        CenterRow(row);
                        row.Clear();
                    }
                    row.Add(child);
                    previous = child;
                }
                CenterRow(row);
            }
            finally { ResumeLayout(false); aligning = false; }
        }

        private static void CenterRow(List<Control> row)
        {
            if (row.Count == 0) return;
            int top = int.MaxValue, height = 0;
            foreach (Control child in row)
            {
                top = System.Math.Min(top, child.Top - child.Margin.Top);
                height = System.Math.Max(height, child.Height + child.Margin.Vertical);
            }
            foreach (Control child in row) child.Top = top + (height - child.Height) / 2;
        }
    }
}
