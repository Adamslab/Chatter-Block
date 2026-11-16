using System;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public partial class MainBlockerForm
    {
        private TabPage calibrationPage;
        private Label calibrationLabel;
        private DataGridView calibrationGrid;
        private readonly CalibrationSession calibrationSession = new CalibrationSession();
        private bool calibrating;
        internal Func<double> CalibrationClock = () => Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency;
        private Timer calibrationTimer;
        internal Func<bool> CalibrationHasFocus = () => ActiveForm == Program.MainForm;
        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            UpdateCalibrationCapture();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateCalibrationCapture();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            if (calibrating)
                StopCalibration(false);
            base.OnDeactivate(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateCalibrationCapture();
        }

        private bool CanCalibrate => !Loading && !Disposing && !IsDisposed && Visible && WindowState != FormWindowState.Minimized && TabControl1 != null && calibrationPage != null && TabControl1.SelectedTab == calibrationPage && Program.Interceptor != null && CalibrationHasFocus();

        private void UpdateCalibrationCapture()
        {
            if (CanCalibrate)
            {
                if (!calibrating)
                    StartCalibrationCapture();
            }
            else if (calibrating)
                StopCalibration(false);
        }

        private TabPage CreateCalibrationPage()
        {
            if (calibrationPage == null)
            {
                calibrationPage = Page("Calibration");
                var layout = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    RowCount = 4,
                    ColumnCount = 1
                };
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
                layout.Controls.Add(Caption("Tap any keys repeatedly, in any order, at your own pace.\nFilters apply automatically when a key shows a clear chatter pattern.\nFive distinct taps and two short repeat bursts per key are needed."), 0, 0);
                calibrationLabel = Caption("");
                calibrationLabel.Dock = DockStyle.Fill;
                layout.Controls.Add(calibrationLabel, 0, 1);
                calibrationGrid = Grid("Key", "Presses", "Taps", "Chatter", "Avg gap ms", "Filter ms");
                foreach (DataGridViewColumn column in calibrationGrid.Columns)
                    column.SortMode = DataGridViewColumnSortMode.NotSortable;
                calibrationGrid.AccessibleName = "Live per-key calibration";
                layout.Controls.Add(calibrationGrid, 0, 2);
                var done = new RetroButton
                {
                    Text = "Done"
                };
                done.Click += (s, e) => FinishCalibration();
                layout.Controls.Add(Flow(done), 0, 3);
                calibrationPage.Controls.Add(layout);
                RetroTheme.Apply(calibrationPage);
                calibrationTimer = new Timer(components)
                {
                    Interval = 150
                };
                calibrationTimer.Tick += (s, e) => CalibrationTick();
            }

            return calibrationPage;
        }

        private void BeginCalibration()
        {
            TabControl1.SelectedTab = calibrationPage;
            UpdateCalibrationCapture();
        }

        private void StartCalibrationCapture()
        {
            calibrationSession.Clear();
            calibrationGrid.Rows.Clear();
            calibrating = true;
            calibrationLabel.Text = "Ready - tap any key. No pause or key selection needed.\nTyping is captured here; clean and uncertain keys keep their current filters.";
            SetAutoDisable(false, "calibration");
            Program.Interceptor.InputCapture = CaptureCalibration;
            Program.Blocker.ResetInputState();
            Program.Blocker.SyncHooks();
            if (!previewMode && Program.Interceptor.KeyboardHookID == IntPtr.Zero)
            {
                StopCalibration(false);
                calibrationLabel.Text = "Keyboard input unavailable. Restart to retry.";
                return;
            }

            calibrationTimer.Start();
        }

        internal bool CaptureCalibration(Keys key, bool down, bool injected)
        {
            if (!CanCalibrate)
            {
                if (calibrating)
                    StopCalibration(false);
                return false;
            }

            return calibrating && calibrationSession.Capture(key, down, injected, CalibrationClock());
        }

        internal void CalibrationTick()
        {
            UpdateCalibrationCapture();
            if (!calibrating)
                return;
            bool changed = false;
            foreach (var pair in calibrationSession.Inputs)
            {
                var result = calibrationSession.Analyze(pair.Key, Program.Blocker.MeasureMode == KeyBlocker.MeasureFrom.Release);
                if (result == null)
                    continue;
                if (Program.Blocker.KeysToChatterTime[pair.Key] != result.Threshold)
                {
                    if (!changed)
                        RememberKeys();
                    Program.Blocker.KeysToChatterTime[pair.Key] = result.Threshold;
                    changed = true;
                }

                calibrationSession.MarkApplied(pair.Key, result.Threshold);
            }

            if (changed)
            {
                Program.Blocker.SaveConfig(true);
                PushKeysToGrid();
            }

            var rows = calibrationSession.Inputs.OrderBy(p => p.Key.Stringify()).ToArray();
            if (calibrationGrid.Rows.Count != rows.Length)
            {
                calibrationGrid.Rows.Clear();
                foreach (var pair in rows)
                    calibrationGrid.Rows.Add(pair.Key.Stringify(), 0, 0, 0, "-", "-");
            }

            for (int i = 0; i < rows.Length; i++)
            {
                var state = rows[i].Value;
                var stats = state.Statistics;
                object[] values =
                {
                    rows[i].Key.Stringify(),
                    stats.Presses,
                    stats.Taps,
                    stats.Repeats,
                    stats.RawAverage.ToString("0.0"),
                    state.AppliedThreshold.HasValue ? state.AppliedThreshold + " (auto)" : "unchanged"
                };
                for (int c = 0; c < values.Length; c++)
                    calibrationGrid.Rows[i].Cells[c].Value = values[c];
            }

            int applied = rows.Count(p => p.Value.AppliedThreshold.HasValue);
            calibrationLabel.Text = "Running - filters learned: " + applied + ". Tap any key; no pause needed.\nClean keys stay unchanged. Use Keys > Undo to restore filters.";
        }

        internal void FinishCalibration()
        {
            if (calibrating)
                CalibrationTick();
            TabControl1.SelectedTab = KeysTabPage;
            StopCalibration(true);
        }

        private void StopCalibration(bool completed)
        {
            calibrationTimer?.Stop();
            if (Program.Interceptor != null && Program.Interceptor.InputCapture == (Func<Keys, bool, bool, bool>)CaptureCalibration)
                Program.Interceptor.InputCapture = null;
            calibrating = false;
            calibrationSession.Clear();
            calibrationGrid?.Rows.Clear();
            Program.Blocker?.ResetInputState();
            Program.Blocker?.SyncHooks();
            if (calibrationLabel != null)
                calibrationLabel.Text = (completed ? "Calibration finished." : "Calibration paused. Return to this tab to resume.") + " Applied filters are kept.\nSamples cleared. Use Undo on Keys to restore previous filters.";
        }
    }
}
