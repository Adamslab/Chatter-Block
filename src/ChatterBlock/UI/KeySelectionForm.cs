using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public enum KeySelectionMode { Add, Update }

    public sealed class KeySelectionForm : RetroForm
    {
        private readonly Label prompt = new Label { AutoSize = true, MaximumSize = new Size(480, 0),
            Text = "Press and release the key you want to update.\nOr choose a configured input below." };
        private readonly ComboBox inputs = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 350 };
        private Func<Keys, bool, bool, bool> previousCapture;
        private Keys? heldKey;
        private bool completing, noticePending;
        private readonly KeySelectionMode mode;
        public Keys? SelectedKey { get; private set; }

        public KeySelectionForm(KeySelectionMode mode)
        {
            this.mode = mode;
            Text = mode == KeySelectionMode.Add ? "Chatter Block // add input" : "Chatter Block // update key";
            prompt.Text = mode == KeySelectionMode.Add
                ? "Press and release a key to add it.\nChoose mouse and special inputs from the list."
                : "Press and release the key you want to update.\nOr choose a configured input below.";
            ClientSize = new Size(530, 175);
            AutoScaleDimensions = new SizeF(7, 15);
            AutoScaleMode = AutoScaleMode.Font;
            MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1, RowCount = 3 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var candidates = mode == KeySelectionMode.Add ? KeysHelper.GetSelectableInputs()
                : Program.Blocker.KeysToChatterTime.MainDictionary.Keys.OrderBy(key => key.Stringify());
            foreach (Keys key in candidates.Where(IsEligible)) inputs.Items.Add(key);
            inputs.FormattingEnabled = true;
            inputs.Format += (s, e) => e.Value = ((Keys)e.ListItem).Stringify();
            inputs.SelectedIndexChanged += (s, e) => { if (inputs.SelectedItem is Keys) Complete((Keys)inputs.SelectedItem); };
            var cancel = new RetroButton { Text = "Cancel", DialogResult = DialogResult.Cancel };
            cancel.Click += (s, e) => Close();
            CancelButton = cancel;
            layout.Controls.Add(prompt, 0, 0);
            layout.Controls.Add(inputs, 0, 1);
            layout.Controls.Add(cancel, 0, 2);
            Controls.Add(layout);
            RetroTheme.Apply(this);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Program.Interceptor == null) return;
            previousCapture = Program.Interceptor.InputCapture;
            Program.Interceptor.InputCapture = HandleInput;
            Program.Blocker.SyncHooks();
        }

        private bool IsEligible(Keys key)
        {
            bool configured = Program.Blocker.KeysToChatterTime[key].HasValue;
            return mode == KeySelectionMode.Update ? configured : !configured;
        }

        internal bool HandleInput(Keys key, bool isDown, bool injected)
        {
            if (injected || (int)key < 8 || (int)key > 254) return false;
            if (heldKey.HasValue)
            {
                // Wait for release so the chosen key cannot activate the main window.
                if (key != heldKey.Value) return false;
                if (!isDown && !completing)
                {
                    completing = true;
                    BeginInvoke(new Action(() => Complete(key)));
                }
                return true;
            }
            if (!isDown) return false;
            if (IsEligible(key)) heldKey = key;
            else if (!noticePending)
            {
                noticePending = true;
                BeginInvoke(new Action(() =>
                {
                    if (IsDisposed || Disposing) return;
                    prompt.Text = mode == KeySelectionMode.Add
                        ? "That key is already configured. Choose another,\nor use Update key to adjust its timing."
                        : "That key is not in the list. Press another key,\nor use Add input to configure it first.";
                    noticePending = false;
                }));
            }
            return true;
        }

        private void Complete(Keys key)
        {
            if (IsDisposed || Disposing) return;
            SelectedKey = key;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            ReleaseInputCapture();
            base.OnFormClosed(e);
        }

        private void ReleaseInputCapture()
        {
            if (Program.Interceptor != null && Program.Interceptor.InputCapture == HandleInput)
                Program.Interceptor.InputCapture = previousCapture;
            heldKey = null;
            previousCapture = null;
            Program.Blocker.ResetInputState();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ReleaseInputCapture();
            base.Dispose(disposing);
        }
    }
}
