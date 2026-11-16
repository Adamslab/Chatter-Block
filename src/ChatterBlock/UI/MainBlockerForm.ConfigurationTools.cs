using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public partial class MainBlockerForm
    {
        private sealed class KeySnapshot
        {
            internal Dictionary<Keys, uint?> Values;
            internal uint Default;
        }

        private readonly List<KeySnapshot> keyUndo = new List<KeySnapshot>();
        private RetroButton undoKeys;
        private CheckBox trackingOption;
        private Label metricsLabel;
        private ChatterGraph metricsGraph;
        private TabPage metricsPage;
        private DataGridView metricsGrid;
        internal void RememberKeys()
        {
            keyUndo.Add(new KeySnapshot { Values = new Dictionary<Keys, uint?>(Program.Blocker.KeysToChatterTime.MainDictionary), Default = Program.Blocker.GlobalChatterTimeLimit });
            if (keyUndo.Count > 20)
                keyUndo.RemoveAt(0);
            if (undoKeys != null)
                undoKeys.Enabled = true;
        }

        internal void UndoKeys()
        {
            if (keyUndo.Count == 0)
                return;
            var old = keyUndo[keyUndo.Count - 1];
            keyUndo.RemoveAt(keyUndo.Count - 1);
            Program.Blocker.KeysToChatterTime.Clear();
            foreach (var p in old.Values)
                Program.Blocker.KeysToChatterTime[p.Key] = p.Value;
            Program.Blocker.GlobalChatterTimeLimit = old.Default;
            bool loading = Loading;
            Loading = true;
            ChatterThresholdBox.Value = old.Default;
            Loading = loading;
            Program.Blocker.ResetInputState();
            Program.Blocker.SaveConfig(true);
            PushKeysToGrid();
            undoKeys.Enabled = keyUndo.Count > 0;
        }

        internal Func<bool> ConfirmClear { get; set; }

        private void ClearKeys(object sender, EventArgs e)
        {
            if (!Program.Blocker.KeysToChatterTime.MainDictionary.Any(p => p.Value.HasValue))
                return;
            if (!(ConfirmClear != null ? ConfirmClear() : MessageBox.Show(this, "Clear every saved key override? The default timing will still apply. You can Undo this change.", "Clear all keys?", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes))
                return;
            RememberKeys();
            Program.Blocker.KeysToChatterTime.Clear();
            Program.Blocker.ResetInputState();
            Program.Blocker.SaveConfig(true);
            PushKeysToGrid();
        }

        private void ExportConfiguration(object sender, EventArgs e)
        {
            using (var dialog = new SaveFileDialog
            {
                Filter = "Chatter Block configuration|*.txt",
                FileName = "ChatterBlock-config.txt"
            }

            )
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                try
                {
                    RequireLocalFile(dialog.FileName);
                    File.WriteAllText(dialog.FileName, ExportPortableConfiguration());
                }
                catch (Exception ex)when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    MessageBox.Show(this, ex.Message, "Export failed");
                }
            }
        }

        internal string ExportPortableConfiguration()
        {
            return string.Join("\n", Program.Blocker.GetConfigurationString().Split('\n').Where(l => !l.StartsWith("hotkey_") && !l.StartsWith("background_mode:") && !l.StartsWith("hide_in_system_tray:")));
        }

        private static void RequireLocalFile(string path)
        {
            if (!KeyBlocker.IsLocalStoragePath(path))
                throw new IOException("Choose a file on a local drive.");
        }

        private void ImportConfiguration(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog
            {
                Filter = "Chatter Block configuration|*.txt"
            }

            )
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                try
                {
                    RequireLocalFile(dialog.FileName);
                    if (new FileInfo(dialog.FileName).Length > 65536)
                        throw new IOException("Configuration exceeds 64 KB.");
                    var candidate = ParsePortableConfiguration(File.ReadAllText(dialog.FileName));
                    if (MessageBox.Show(this, "Replace key timings, filtering preferences and app rules with this configuration? Background, startup, hotkeys and tracking are unchanged.", "Import configuration?", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                        return;
                    RememberKeys();
                    var b = Program.Blocker;
                    b.KeysToChatterTime.Clear();
                    foreach (var p in candidate.KeysToChatterTime.MainDictionary)
                        b.KeysToChatterTime[p.Key] = p.Value;
                    b.GlobalChatterTimeLimit = candidate.GlobalChatterTimeLimit;
                    b.MinimumChatterTime = candidate.MinimumChatterTime;
                    b.MeasureMode = candidate.MeasureMode;
                    b.OtherKeyResetsTimeout = candidate.OtherKeyResetsTimeout;
                    b.ExcludeInjected = candidate.ExcludeInjected;
                    b.IsEnabled = candidate.IsEnabled;
                    b.AutoDisablePrograms = candidate.AutoDisablePrograms;
                    b.AutoDisableOnFullscreen = candidate.AutoDisableOnFullscreen;
                    b.DisableOnlyIfFocus = candidate.DisableOnlyIfFocus;
                    Loading = true;
                    ChatterThresholdBox.Value = b.GlobalChatterTimeLimit;
                    EnabledCheckbox.Checked = b.IsEnabled;
                    MeasureFromComboBox.Text = b.MeasureMode.ToString();
                    OtherKeyResetsCheckbox.Checked = b.OtherKeyResetsTimeout;
                    ExcludeInjectedCheckbox.Checked = b.ExcludeInjected;
                    AutoDisableOnFullscreenCheckbox.Checked = b.AutoDisableOnFullscreen;
                    DisableOnFocusCheckbox.Checked = b.DisableOnlyIfFocus;
                    AutoDisableProgramsList.Items.Clear();
                    AutoDisableProgramsList.Items.AddRange(b.AutoDisablePrograms.Select(x => new ListViewItem(x)).ToArray());
                    Loading = false;
                    b.ResetInputState();
                    b.SaveConfig(true);
                    b.SyncHooks();
                    PushKeysToGrid();
                    RefreshStatus();
                }
                catch (Exception ex)when (ex is IOException || ex is UnauthorizedAccessException || ex is FormatException || ex is OverflowException || ex is ArgumentException)
                {
                    MessageBox.Show(this, ex.Message, "Import failed — settings unchanged");
                }
            }
        }

        internal static KeyBlocker ParsePortableConfiguration(string text)
        {
            if (text.Length > 65536)
                throw new FormatException("Configuration exceeds 64 KB.");
            var b = new KeyBlocker(false);
            int settings = 0;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#"))
                    continue;
                int colon = line.IndexOf(':');
                if (colon < 1)
                    throw new FormatException("Invalid configuration line.");
                string name = line.Substring(0, colon).Trim(), value = line.Substring(colon + 1).Trim();
                if (name.StartsWith("key."))
                {
                    Keys key;
                    if (!KeysHelper.TryGetKey(name.Substring(4), out key))
                        throw new FormatException("Invalid key name.");
                    b.KeysToChatterTime[key] = uint.Parse(value);
                    settings++;
                    continue;
                }

                if (new[]
                {
                    "background_mode",
                    "hide_in_system_tray",
                    "disable_tray_icon",
                    "save_stats",
                    "save_chatter_log"
                }.Contains(name) || name.StartsWith("hotkey_"))
                    continue;
                if (new[]
                {
                    "is_enabled",
                    "other_key_resets_timeout",
                    "exclude_injected",
                    "auto_disable_on_fullscreen",
                    "disable_only_on_focus"
                }.Contains(name) && value != "true" && value != "false")
                    throw new FormatException("Expected true or false.");
                switch (name)
                {
                    case "global_chatter":
                    case "minimum_chatter_time":
                        uint.Parse(value);
                        break;
                    case "measure_from":
                        if (value != "Press" && value != "Release")
                            throw new FormatException("Invalid timing mode.");
                        break;
                    case "auto_disable_programs":
                        if (value.Length > 4096 || value.Any(c => char.IsControl(c)))
                            throw new FormatException("Invalid app rules.");
                        break;
                    case "is_enabled":
                    case "other_key_resets_timeout":
                    case "exclude_injected":
                    case "auto_disable_on_fullscreen":
                    case "disable_only_on_focus":
                        break;
                    default:
                        throw new FormatException("Unknown setting: " + name);
                }

                b.ApplyConfigSetting(name + ": " + value);
                settings++;
            }

            if (settings == 0)
                throw new FormatException("No supported settings found.");
            return b;
        }

        internal Func<bool> ConfirmTracking { get; set; }

        private void TrackingChanged(object sender, EventArgs e)
        {
            if (trackingOption.Checked)
            {
                bool consent = ConfirmTracking != null ? ConfirmTracking() : MessageBox.Show(this, "Enable session-only chatter statistics? This shows each key name with blocked-repeat counts, frequency and rounded timing summaries. No accepted-press counts, event timestamps, order, typed text or app names are collected. Nothing is saved or exported. Turning it off clears the measurements. Per-key totals can still reveal which keys had repeats; they are not anonymous.", "Enable chatter tracking?", MessageBoxButtons.YesNo, MessageBoxIcon.Information, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
                if (!consent)
                {
                    trackingOption.Checked = false;
                    return;
                }
            }

            Program.Blocker.Metrics.SetEnabled(trackingOption.Checked);
            if (trackingOption.Checked)
            {
                if (metricsPage == null)
                {
                    metricsPage = Page("Chatter");
                    var layout = new TableLayoutPanel
                    {
                        Dock = DockStyle.Fill,
                        ColumnCount = 1,
                        RowCount = 5
                    };
                    layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
                    layout.RowStyles.Add(new RowStyle(SizeType.Percent, 43));
                    layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
                    layout.RowStyles.Add(new RowStyle(SizeType.Percent, 57));
                    layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
                    layout.Controls.Add(Caption("Per-key summaries, rounded to 10 ms. Select a key for its graph.\nRefreshes every 5 seconds. No event order or timestamps are kept."), 0, 0);
                    metricsGrid = Grid("Key / input", "Repeats", "Per min", "Min ms", "Max ms", "Avg ms");
                    metricsGrid.AccessibleName = "Per-key chatter summaries";
                    foreach (DataGridViewColumn column in metricsGrid.Columns)
                        column.SortMode = DataGridViewColumnSortMode.NotSortable;
                    metricsGrid.CurrentCellChanged += (s, a) => UpdateMetricSelection();
                    layout.Controls.Add(metricsGrid, 0, 1);
                    metricsLabel = Caption("");
                    metricsLabel.Dock = DockStyle.Fill;
                    layout.Controls.Add(metricsLabel, 0, 2);
                    metricsGraph = new ChatterGraph
                    {
                        Dock = DockStyle.Fill,
                        Summary = null
                    };
                    layout.Controls.Add(metricsGraph, 0, 3);
                    var reset = new RetroButton
                    {
                        Text = "Clear statistics"
                    };
                    reset.Click += (s, a) =>
                    {
                        Program.Blocker.Metrics.Clear();
                        UpdateMetrics();
                    };
                    var off = new RetroButton
                    {
                        Text = "Stop tracking"
                    };
                    off.Click += (s, a) => trackingOption.Checked = false;
                    layout.Controls.Add(Flow(reset, off), 0, 4);
                    metricsPage.Controls.Add(layout);
                    RetroTheme.Apply(metricsPage);
                    var timer = new Timer(components)
                    {
                        Interval = 5000
                    };
                    timer.Tick += (s, a) => UpdateMetrics();
                    timer.Start();
                }

                TabControl1.TabPages.Add(metricsPage);
                TabControl1.SelectedTab = metricsPage;
                UpdateMetrics();
            }
            else if (metricsPage != null)
            {
                TabControl1.TabPages.Remove(metricsPage);
                metricsLabel.Text = "";
                metricsGrid.Rows.Clear();
                metricsGraph.Summary = null;
                metricsGraph.Invalidate();
            }
        }

        private void UpdateMetrics()
        {
            if (metricsLabel == null || !Program.Blocker.Metrics.Enabled)
                return;
            var summaries = Program.Blocker.Metrics.GetSummaries();
            Keys? selected = metricsGrid.CurrentRow?.Tag as Keys? ;
            int scroll = metricsGrid.FirstDisplayedScrollingRowIndex;
            bool rebuild = metricsGrid.Rows.Count != summaries.Length || summaries.Where((s, i) => !Equals(metricsGrid.Rows[i].Tag, s.Key)).Any();
            if (rebuild)
            {
                metricsGrid.Rows.Clear();
                foreach (var summary in summaries)
                {
                    int row = metricsGrid.Rows.Add(summary.Key.Stringify(), summary.Count, summary.PerMinute, summary.Minimum, summary.Maximum, summary.Average);
                    metricsGrid.Rows[row].Tag = summary.Key;
                }

                foreach (DataGridViewRow row in metricsGrid.Rows)
                    if (selected.HasValue && Equals(row.Tag, selected.Value))
                        metricsGrid.CurrentCell = row.Cells[0];
                if (scroll >= 0 && scroll < metricsGrid.Rows.Count)
                    metricsGrid.FirstDisplayedScrollingRowIndex = scroll;
            }
            else
            {
                for (int i = 0; i < summaries.Length; i++)
                {
                    var s = summaries[i];
                    object[] values =
                    {
                        s.Key.Stringify(),
                        s.Count,
                        s.PerMinute,
                        s.Minimum,
                        s.Maximum,
                        s.Average
                    };
                    for (int c = 0; c < values.Length; c++)
                        metricsGrid.Rows[i].Cells[c].Value = values[c];
                }
            }

            UpdateMetricSelection();
        }

        private void UpdateMetricSelection()
        {
            if (metricsGraph == null)
                return;
            Keys? key = metricsGrid.CurrentRow?.Tag as Keys? ;
            metricsGraph.Summary = key.HasValue ? Program.Blocker.Metrics.GetSummaries().FirstOrDefault(s => s.Key == key.Value) : null;
            metricsLabel.Text = metricsGraph.Summary == null ? "No blocked repeats captured in this session." : metricsGraph.Summary.Key.Stringify() + " - session rate; approximate timing, no event history";
            metricsGraph.Invalidate();
        }
    }
}
