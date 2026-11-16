using System.Drawing;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    partial class KeyConfigurationForm
    {
        private System.ComponentModel.IContainer components;
        private NumericUpDown numericUpDown1;
        private Label ConfigureKeyLabel, GlobalLabel, WasLabel;
        private Button DoneButton;
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            Text = "Chatter Block // manual setting";
            ClientSize = new Size(510, 175);
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1, RowCount = 5 };
            ConfigureKeyLabel = new Label { Text = "Configure key", AutoSize = true };
            GlobalLabel = new Label { AutoSize = true };
            WasLabel = new Label { AutoSize = true };
            numericUpDown1 = new NumericUpDown { Maximum = uint.MaxValue, Increment = 5, Width = 180, AccessibleName = "Blocking window in milliseconds" };
            var value = new AlignedFlowPanel { AutoSize = true, Dock = DockStyle.Fill };
            value.Controls.AddRange(new Control[] { new Label { Text = "Window (ms)", AutoSize = true, Padding = Padding.Empty }, numericUpDown1 });
            DoneButton = new RetroButton { Text = "Save" };
            DoneButton.Click += DoneButton_Click;
            var cancel = new RetroButton { Text = "Cancel", DialogResult = DialogResult.Cancel };
            var actions = new AlignedFlowPanel { Dock = DockStyle.Fill, AutoSize = true };
            actions.Controls.AddRange(new Control[] { DoneButton, cancel });
            layout.Controls.Add(ConfigureKeyLabel, 0, 0);
            layout.Controls.Add(GlobalLabel, 0, 1);
            layout.Controls.Add(WasLabel, 0, 2);
            layout.Controls.Add(value, 0, 3);
            layout.Controls.Add(actions, 0, 4);
            Controls.Add(layout);
            AcceptButton = DoneButton; CancelButton = cancel;
            Load += KeyConfigurationForm_Load;
        }
    }
}
