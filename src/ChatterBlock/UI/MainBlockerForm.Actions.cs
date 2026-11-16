using System;
using System.Linq;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public partial class MainBlockerForm
    {
        private bool recoveryAvailable;

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == Program.RestoreMessage) { ShowForm(); return; }
            base.WndProc(ref message);
        }

        private void RegisterRecoveryHotkey()
        {
            recoveryAvailable = HotKeys.Register("control + alt + f12", ShowForm) != 0;
            if (Program.BackgroundMode == BackgroundMode.Silent && !recoveryAvailable)
            {
                Program.BackgroundMode = BackgroundMode.Tray;
                MessageBox.Show(this, "Ctrl + Alt + F12 is in use. System tray mode is enabled instead. Launching Chatter Block again also restores its window.", "Recovery shortcut unavailable");
            }
        }

        private void BackgroundModeChanged(object sender, EventArgs e)
        {
            if (Loading || BackgroundModeBox.SelectedIndex < 0) return;
            if (BackgroundModeBox.SelectedIndex == (int)BackgroundMode.Silent && !recoveryAvailable)
            {
                MessageBox.Show(this, "Ctrl + Alt + F12 is unavailable. Free that shortcut and restart before choosing silent mode.", "Recovery shortcut unavailable");
                BackgroundModeBox.SelectedIndex = (int)BackgroundMode.Tray;
                return;
            }
            Program.BackgroundMode = (BackgroundMode)BackgroundModeBox.SelectedIndex;
            TrayIcon.Visible = Program.BackgroundMode == BackgroundMode.Tray;
            Program.Blocker.SaveConfig(true);
        }

        private void RefreshStatus()
        {
            string state = !Program.Blocker.IsEnabled ? "OFF" : Program.Blocker.TempDisable || Program.Blocker.IsAutoDisabled ? "PAUSED" : "ACTIVE";
            bool hookFailed = state == "ACTIVE" && Program.Interceptor != null && Program.Interceptor.KeyboardHookID == IntPtr.Zero;
            if (hookFailed) state = "ERROR";
            mascot?.SetActive(Program.Blocker.IsEnabled);
            statusLabel.Text = state == "ACTIVE" || state == "OFF" ? "" : state;
            statusLabel.ForeColor = state == "ACTIVE" ? RetroTheme.Ink : RetroTheme.Accent;
            TrayIcon.Text = "Chatter Block // " + state;
            if (hookFailed) EnableNoteLabel.Text = "Keyboard hook unavailable. Restart Chatter Block to retry.";
            else if (Program.Blocker.TempDisable)
                EnableNoteLabel.Text = "Paused temporarily";
            else if (!Program.Blocker.IsAutoDisabled)
                EnableNoteLabel.Text = "";
        }

        private void OpenCalibration(object sender, EventArgs e)
        {
            BeginCalibration();
        }

        private void UpdateKeyButton_Click(object sender, EventArgs e)
        {
            if (!Program.Blocker.KeysToChatterTime.MainDictionary.Any(p => p.Value.HasValue))
            {
                MessageBox.Show(this, "Add an input first, then use Update key to jump to its timing.", "No configured inputs");
                return;
            }
            Keys? key = SelectInput(KeySelectionMode.Update);
            if (key.HasValue) FocusKeyEntry(key.Value);
        }

        private Keys? SelectInput(KeySelectionMode mode)
        {
            SetAutoDisable(false, "input selection");
            Program.Interceptor.EnableKeyboardHook();
            try
            {
                using (var selector = new KeySelectionForm(mode))
                {
                    return selector.ShowDialog(this) == DialogResult.OK ? selector.SelectedKey : null;
                }
            }
            finally
            {
                Program.Interceptor.InputCapture = null;
                Program.Blocker.ResetInputState();
                Program.Blocker.SyncHooks();
                CheckAutoDisable();
                RefreshStatus();
            }
        }
    }
}
