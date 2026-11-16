using System;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public partial class KeyConfigurationForm : RetroForm
    {
        public KeyConfigurationForm()
        {
            InitializeComponent();
            RetroTheme.Apply(this);
            numericUpDown1.Maximum = uint.MaxValue;
        }

        public Keys Key;
        public Action<uint> SetResult;
        public void KeyConfigurationForm_Load(object sender, EventArgs e)
        {
            ConfigureKeyLabel.Text = "Configure Key: " + Key.Stringify();
            GlobalLabel.Text = "Global Default: " + Program.Blocker.GlobalChatterTimeLimit;
            uint curVal = Program.Blocker.KeysToChatterTime[Key] ?? Program.Blocker.GlobalChatterTimeLimit;
            WasLabel.Text = "Was: " + curVal;
            numericUpDown1.Value = curVal;
        }

        public void DoneButton_Click(object sender, EventArgs e)
        {
            SetResult((uint)numericUpDown1.Value);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
