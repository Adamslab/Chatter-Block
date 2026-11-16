using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public partial class MainBlockerForm
    {

        public void SetAutoDisable(bool disable, string reason)
        {
            if (Program.Blocker.IsAutoDisabled == disable)
            {
                if (disable)
                {
                    string disableText = $"(Automatically disabled due to {reason})";
                    if (EnableNoteLabel.Text != disableText)
                    {
                        EnableNoteLabel.Text = disableText;
                    }
                }
                return;
            }
            Program.Blocker.ResetInputState();
            Program.Blocker.IsAutoDisabled = disable;
            if (disable)
            {
                Program.Blocker.Interceptor.DisableKeyboardHook();
                Program.Blocker.Interceptor.DisableMouseHook();
                EnableNoteLabel.Text = $"(Automatically disabled due to {reason})";
                EnableNoteLabel.BackColor = Color.FromArgb(64, 255, 0, 0);
            }
            else
            {
                Program.Blocker.SyncHooks();
                EnableNoteLabel.Text = "";
                EnableNoteLabel.BackColor = Color.Transparent;
                foreach (string notBlocking in Program.Blocker.AutoDisablePrograms)
                {
                    SetAutoDisableProgramHighlight(notBlocking, false);
                }
            }
        }

        public void SetAutoDisableProgramHighlight(string program, bool isBlocking)
        {
            foreach (ListViewItem item in AutoDisableProgramsList.Items)
            {
                if (item.Text == program)
                {
                    item.BackColor = isBlocking ? Color.FromArgb(255, 128, 128) : Color.Transparent;
                }
            }
        }

        public void CheckAutoDisable()
        {
            if (Program.Interceptor.InputCapture != null) return;
            if (Program.Blocker.AutoDisableOnFullscreen)
            {
                if (FullScreenDetector.IsFullscreen())
                {
                    SetAutoDisable(true, "fullscreen application");
                    foreach (ListViewItem item in AutoDisableProgramsList.Items)
                    {
                        item.BackColor = Color.Transparent;
                    }
                    return;
                }
            }
            HashSet<string> programsToCheck = new HashSet<string>(Program.Blocker.AutoDisablePrograms);
            if (programsToCheck.Count == 0)
            {
                SetAutoDisable(false, "none");
                return;
            }
            bool any = false;
            IEnumerable<string> processes;
            if (Program.Blocker.DisableOnlyIfFocus)
            {
                processes = new string[] { ProcessDetection.GetActiveProcessName().ToLowerInvariant() };
            }
            else
            {
                processes = ProcessDetection.GetProcessNames(true);
            }
            foreach (string proc in processes)
            {
                if (programsToCheck.Contains(proc))
                {
                    SetAutoDisableProgramHighlight(proc, true);
                    programsToCheck.Remove(proc);
                    SetAutoDisable(true, $"open process ({proc})");
                    any = true;
                }
            }
            if (!any)
            {
                SetAutoDisable(false, "none");
            }
            else
            {
                foreach (string notBlocking in programsToCheck)
                {
                    SetAutoDisableProgramHighlight(notBlocking, false);
                }
            }
        }

        private void AddProgramTextBox_Enter(object sender, EventArgs e)
        {
            if (AddProgramTextBox.Text == "Program Name")
            {
                AddProgramTextBox.Text = "";
            }
        }

        private void AddProgramTextBox_Leave(object sender, EventArgs e)
        {
            if (AddProgramTextBox.Text == "")
            {
                AddProgramTextBox.Text = "Program Name";
            }
        }
private void ShowProgramListButton_Click(object sender, EventArgs e)
        {
            HashSet<string> excludeProcessNames = new HashSet<string>(Program.Blocker.AutoDisablePrograms);
            var processes = ProcessDetection.GetProcessNames(true).Where(name => !excludeProcessNames.Contains(name)).OrderBy(name => name).ToList();
            MenuItem[] items = processes.Select(name => new MenuItem(name, (s, a) => AddProgramTextBox.Text = name)).ToArray();
            using (var menu = new ContextMenu(items)) menu.Show(ShowProgramListButton, Point.Empty);
        }

        private void AddToListButton_Click(object sender, EventArgs e)
        {
            if (AddProgramTextBox.Text.Trim().Length == 0)
            {
                return;
            }
            string program = AddProgramTextBox.Text.ToLowerInvariant().Trim();
            if (Program.Blocker.AutoDisablePrograms.Contains(program))
            {
                return;
            }
            Program.Blocker.AutoDisablePrograms.Add(program);
            Program.Blocker.SaveConfig();
            AutoDisableProgramsList.Items.Add(new ListViewItem(program));
            AddProgramTextBox_TextChanged(null, null);
        }

        private void AddProgramTextBox_TextChanged(object sender, EventArgs e)
        {
            bool eitherEnabled = AddProgramTextBox.Text.Trim().Length != 0 && AddProgramTextBox.Text != "Program Name";
            bool isExistingProgram = Program.Blocker.AutoDisablePrograms.Contains(AddProgramTextBox.Text.ToLowerInvariant().Trim());
            AddToListButton.Enabled = eitherEnabled && !isExistingProgram;
            RemoveProgramButton.Enabled = eitherEnabled && isExistingProgram;
        }

        private void RemoveProgramButton_Click(object sender, EventArgs e)
        {
            if (AddProgramTextBox.Text.Trim().Length == 0)
            {
                return;
            }
            string program = AddProgramTextBox.Text.ToLowerInvariant().Trim();
            if (!Program.Blocker.AutoDisablePrograms.Contains(program))
            {
                return;
            }
            Program.Blocker.AutoDisablePrograms.Remove(program);
            Program.Blocker.SaveConfig();
            foreach (ListViewItem item in AutoDisableProgramsList.Items)
            {
                if (item.Text == program)
                {
                    AutoDisableProgramsList.Items.Remove(item);
                    break;
                }
            }
            AddProgramTextBox_TextChanged(null, null);
        }

        private void AutoDisableProgramsList_Click(object sender, EventArgs e)
        {
            ListViewItem selected = AutoDisableProgramsList.SelectedItems.OfType<ListViewItem>().FirstOrDefault();
            if (selected != null)
            {
                AddProgramTextBox.Text = selected.Text;
            }
        }

        private void AutoDisableOnFullscreenCheckbox_CheckedChanged(object sender, EventArgs e)
        {
            if (Loading)
            {
                return;
            }
            Program.Blocker.AutoDisableOnFullscreen = AutoDisableOnFullscreenCheckbox.Checked;
            Program.Blocker.SaveConfig();
        }

        private void DisableOnFocusCheckbox_CheckedChanged(object sender, EventArgs e)
        {
            if (Loading)
            {
                return;
            }
            Program.Blocker.DisableOnlyIfFocus = DisableOnFocusCheckbox.Checked;
            Program.Blocker.SaveConfig();
        }
    }
}
