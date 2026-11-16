using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.IO;

namespace KeyboardChatterBlocker
{
    public partial class MainBlockerForm : RetroForm
    {
        public bool Loading = true;
        public void ShowForm()
        {
            ShowInTaskbar = true;
            WindowState = FormWindowState.Normal;
            Visible = true;
            Activate();
        }

        public void HideForm()
        {
            StopCalibration(false);
            if (Program.BackgroundMode == BackgroundMode.Taskbar)
            {
                ShowInTaskbar = true;
                WindowState = FormWindowState.Minimized;
                return;
            }
            TrayIcon.Visible = Program.BackgroundMode == BackgroundMode.Tray;
            // Keep the window handle alive so recovery hotkeys still work.
            Visible = false;
        }

        private readonly bool previewMode;
        public MainBlockerForm() : this(false) { }
        internal MainBlockerForm(bool preview)
        {
            previewMode = preview;
            Program.MainForm = this;
            Program.Blocker = new KeyBlocker(!preview);
            if (!preview)
            {
                Program.Interceptor = new KeyboardInterceptor(Program.Blocker);
                Program.Blocker.SyncHooks();
                Application.AddMessageFilter(new HotKeys.MessageFilter());
            }
            InitializeComponent();
            if (preview)
            {
                ChatterThresholdBox.Value = Program.Blocker.GlobalChatterTimeLimit;
                BackgroundModeBox.SelectedIndex = (int)Program.BackgroundMode;
                MeasureFromComboBox.Text = Program.Blocker.MeasureMode.ToString();
            }
            if (!preview) RegisterRecoveryHotkey();
        }

        public void EnabledCheckbox_CheckedChanged(object sender, EventArgs e)
        {
            if (Loading)
            {
                return;
            }
            Program.Blocker.IsEnabled = EnabledCheckbox.Checked;
            Program.Blocker.TempDisable = false;
            Program.Blocker.ResetInputState();
            Program.Blocker.SyncHooks();
            RefreshStatus();
            Program.Blocker.SaveConfig();
        }

        public void ChatterThresholdBox_ValueChanged(object sender, EventArgs e)
        {
            if (Loading)
            {
                return;
            }
            RememberKeys();
            Program.Blocker.GlobalChatterTimeLimit = (uint)ChatterThresholdBox.Value;
            Program.Blocker.SaveConfig();
        }

        public void TrayIcon_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            ShowForm();
        }

        public void TrayIconCheckbox_CheckedChanged(object sender, EventArgs e)
        {
            if (Loading)
            {
                return;
            }
            Program.HideInSystemTray = TrayIconCheckbox.Checked;
            Program.Blocker.SaveConfig();
        }

        public void StartWithWindowsCheckbox_CheckedChanged(object sender, EventArgs e)
        {
            if (Loading) return;
            try
            {
                StartupPreferences.SetEnabled(StartWithWindowsCheckbox.Checked, Application.ExecutablePath);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
            {
                MessageBox.Show(this, "Could not update the Windows startup preference.\n" + ex.Message, "Startup preference unavailable");
            }
        }

        public void MainBlockerForm_Load(object sender, EventArgs e)
        {
            if (previewMode) return;
            EnableNoteLabel.Text = "";
            EnableNoteLabel.BackColor = Color.Transparent;
            TrayIconCheckbox.Checked = Program.HideInSystemTray;
            BackgroundModeBox.SelectedIndex = (int)Program.BackgroundMode;
            if (Program.HideInSystemTray) BeginInvoke(new Action(HideForm));
            Timer AutoDisableTimer = new Timer(components) { Interval = 2000 };
            AutoDisableTimer.Tick += (tickSender, tickArgs) => CheckAutoDisable();
            AutoDisableTimer.Start();
            AutoDisableProgramsList.Items.AddRange(Program.Blocker.AutoDisablePrograms.Select(s => new ListViewItem(s)).ToArray());
            AutoDisableOnFullscreenCheckbox.Checked = Program.Blocker.AutoDisableOnFullscreen;
            DisableOnFocusCheckbox.Checked = Program.Blocker.DisableOnlyIfFocus;
            ChatterThresholdBox.Value = Program.Blocker.GlobalChatterTimeLimit;
            MeasureFromComboBox.Text = Program.Blocker.MeasureMode.ToString();
            EnabledCheckbox.Checked = Program.Blocker.IsEnabled;
            StartWithWindowsCheckbox.Checked = StartupPreferences.IsEnabled();
            OtherKeyResetsCheckbox.Checked = Program.Blocker.OtherKeyResetsTimeout;
            ExcludeInjectedCheckbox.Checked = Program.Blocker.ExcludeInjected;
            var statusTimer = new Timer(components) { Interval = 1000 };
            statusTimer.Tick += (s, args) => { Program.Blocker.ForgetExpiredInputs(); Program.Blocker.SyncHooks(); RefreshStatus(); };
            statusTimer.Start();
            PushKeysToGrid();

            Loading = false;
            UpdateCalibrationCapture();
            RefreshStatus();
            CheckAutoDisable();
            Program.Blocker.SyncHooks();
        }

        public void SetEnabled(bool enabled)
        {
            EnabledCheckbox.Checked = enabled;
        }

        public bool ShouldForceClose = false;
        public void MainBlockerForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!ShouldForceClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideForm();
                return;
            }
            Program.Blocker.SaveConfig(false);
            TrayIcon.Visible = false;
        }

        private void TrayIconContextMenu_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {
            if (e.ClickedItem == ContextMenuShowButton)
            {
                ShowForm();
            }
            else if (e.ClickedItem == ContextMenuExitButton)
            {
                ShouldForceClose = true;
                Close();
            }
        }

        private void OtherKeyReset_CheckedChanged(object sender, EventArgs e)
        {
            if (Loading) return;
            Program.Blocker.OtherKeyResetsTimeout = OtherKeyResetsCheckbox.Checked;
            Program.Blocker.SaveConfig();
        }

        private void MeasureFromComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Loading) return;
            if (Enum.TryParse(MeasureFromComboBox.Text, true, out KeyBlocker.MeasureFrom mode))
            {
                Program.Blocker.MeasureMode = mode;
                Program.Blocker.SaveConfig();
            }
        }

        private void ExcludeInjectedCheckbox_CheckedChanged(object sender, EventArgs e)
        {
            if (Loading) return;
            Program.Blocker.ExcludeInjected = ExcludeInjectedCheckbox.Checked;
            Program.Blocker.SaveConfig();
        }

    }
}
