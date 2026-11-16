using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public partial class MainBlockerForm
    {

        public void PushKeysToGrid()
        {
            ConfigureKeysGrid.SuspendLayout();
            ConfigureKeysGrid.Rows.Clear();
            foreach (KeyValuePair<Keys, uint?> keyData in Program.Blocker.KeysToChatterTime.MainDictionary)
            {
                if (!keyData.Value.HasValue)
                {
                    continue;
                }
                ConfigureKeysGrid.Rows.Add(keyData.Key.Stringify(), keyData.Value.Value, "Reset");
            }
            ConfigureKeysGrid.ResumeLayout(true);
        }

        public void ConfigureKeysGrid_CellContentDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= ConfigureKeysGrid.Rows.Count)
            {
                return;
            }
            if (!KeysHelper.TryGetKey(ConfigureKeysGrid[0, e.RowIndex].Value.ToString(), out Keys key))
            {
                MessageBox.Show("Error: configure keys grid misconfigured, invalid key name!", "Chatter Block", MessageBoxButtons.OK);
                return;
            }
            if (e.ColumnIndex == 1)
            {
                uint resultValue = Program.Blocker.KeysToChatterTime[key] ?? Program.Blocker.GlobalChatterTimeLimit;
                using (var keyConfigForm = new KeyConfigurationForm()
                {
                    Key = key,
                    SetResult = (i) =>
                    {
                        resultValue = i;
                    }
                })
                {
                    if (keyConfigForm.ShowDialog(this) != DialogResult.OK) return;
                    RememberKeys();
                    Program.Blocker.KeysToChatterTime[key] = resultValue;
                    Program.Blocker.SaveConfig(true);
                    ConfigureKeysGrid[1, e.RowIndex].Value = resultValue.ToString();
                }
            }
            else if (e.ColumnIndex == 2)
            {
                RememberKeys();
                Program.Blocker.KeysToChatterTime[key] = null;
                Program.Blocker.SaveConfig();
                ConfigureKeysGrid.Rows.RemoveAt(e.RowIndex);
            }
        }

        private void ConfigureKeysGrid_KeyDown(object sender, KeyEventArgs e)
        {
            if (ConfigureKeysGrid.SelectedCells.Count == 0) return;
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                ConfigureKeysGrid_CellContentDoubleClick(null, new DataGridViewCellEventArgs(1, ConfigureKeysGrid.SelectedCells[0].RowIndex));
            }
            else if (e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                ConfigureKeysGrid_CellContentDoubleClick(null, new DataGridViewCellEventArgs(2, ConfigureKeysGrid.SelectedCells[0].RowIndex));
            }
        }

        public void AddAllKeysButton_Click(object sender, EventArgs e)
        {
            if (!System.Linq.Enumerable.Any(KeysHelper.GetKeyboardKeys(), k => !Program.Blocker.KeysToChatterTime[k].HasValue)) return;
            RememberKeys();
            bool added = false;
            uint timing = Program.Blocker.GlobalChatterTimeLimit;
            foreach (Keys key in KeysHelper.GetKeyboardKeys())
            {
                if (Program.Blocker.KeysToChatterTime[key].HasValue) continue;
                Program.Blocker.KeysToChatterTime[key] = timing;
                added = true;
            }
            if (!added) return;
            Program.Blocker.SaveConfig(true);
            PushKeysToGrid();
        }

        public void AddKeyButton_Click(object sender, EventArgs e)
        {
            Keys? result = SelectInput(KeySelectionMode.Add);
            if (!result.HasValue)
            {
                return;
            }
            if (Program.Blocker.KeysToChatterTime[result.Value].HasValue) return;
            RememberKeys();
            Program.Blocker.KeysToChatterTime[result.Value] = Program.Blocker.GlobalChatterTimeLimit;
            Program.Blocker.SaveConfig();
            ConfigureKeysGrid.Rows.Add(result.Value.Stringify(), Program.Blocker.GlobalChatterTimeLimit.ToString(), "Reset");
        }

        public bool FocusKeyEntry(Keys key)
        {
            foreach (DataGridViewRow row in ConfigureKeysGrid.Rows)
            {
                if (!string.Equals(Convert.ToString(row.Cells[0].Value), key.Stringify(), StringComparison.OrdinalIgnoreCase)) continue;
                TabControl1.SelectedTab = KeysTabPage;
                ConfigureKeysGrid.ClearSelection();
                ConfigureKeysGrid.CurrentCell = row.Cells[1];
                row.Selected = true;
                ConfigureKeysGrid.FirstDisplayedScrollingRowIndex = row.Index;
                ConfigureKeysGrid.Focus();
                return true;
            }
            return false;
        }
    }
}
