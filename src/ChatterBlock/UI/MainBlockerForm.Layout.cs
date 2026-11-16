using System.Drawing;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    partial class MainBlockerForm
    {
        private System.ComponentModel.IContainer components;
        private DataGridView ConfigureKeysGrid;
        private CheckBox EnabledCheckbox, TrayIconCheckbox, StartWithWindowsCheckbox, AutoDisableOnFullscreenCheckbox, DisableOnFocusCheckbox, OtherKeyResetsCheckbox, ExcludeInjectedCheckbox;
        private NumericUpDown ChatterThresholdBox;
        private Label EnableNoteLabel, versionAboutLabel;
        private TabControl TabControl1;
        private TabPage KeysTabPage, AutoDisableProgramsTabPage, otherSettingsTabPage;
        private NotifyIcon TrayIcon;
        private ContextMenuStrip TrayIconContextMenu;
        private ToolStripMenuItem ContextMenuShowButton, ContextMenuExitButton;
        private ListView AutoDisableProgramsList;
        private TextBox AddProgramTextBox;
        private Button ShowProgramListButton, AddToListButton, RemoveProgramButton;
        private ComboBox MeasureFromComboBox, BackgroundModeBox;
        private Label statusLabel;
        private SleepingCat mascot;
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopCalibration(false);
                Program.Blocker?.Metrics.SetEnabled(false);
                if (components != null)
                    components.Dispose();
            }

            base.Dispose(disposing);
        }

        private static FlowLayoutPanel Flow(params Control[] children)
        {
            var panel = new AlignedFlowPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = true,
                Padding = new Padding(0, 2, 0, 2),
                Margin = Padding.Empty
            };
            panel.Controls.AddRange(children);
            return panel;
        }

        private static CheckBox Check(string text)
        {
            return new CheckBox
            {
                Text = text,
                AutoSize = true,
                Margin = new Padding(3, 4, 14, 3)
            };
        }

        private static Label Caption(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Margin = new Padding(3, 1, 3, 1),
                MaximumSize = new Size(600, 0)
            };
        }

        private static DataGridView Grid(params string[] columns)
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            foreach (string text in columns)
                grid.Columns.Add("Column" + grid.Columns.Count, text);
            return grid;
        }

        private static TabPage Page(string text)
        {
            return new TabPage(text)
            {
                Padding = new Padding(12)
            };
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            SuspendLayout();
            Text = "Chatter Block";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(760, 570);
            MinimumSize = new Size(730, 550);
            StartPosition = FormStartPosition.CenterScreen;
            var shell = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18, 12, 18, 12),
                ColumnCount = 1,
                RowCount = 4
            };
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            EnabledCheckbox = new ProtectionSwitch
            {
                Text = "Block Chatter",
                AccessibleName = "Block Chatter"
            };
            EnabledCheckbox.AutoSize = false;
            EnabledCheckbox.Size = new Size(210, 34);
            EnabledCheckbox.Margin = new Padding(3);
            EnabledCheckbox.TextAlign = ContentAlignment.MiddleLeft;
            EnabledCheckbox.UseCompatibleTextRendering = false;
            EnabledCheckbox.CheckedChanged += EnabledCheckbox_CheckedChanged;
            statusLabel = Caption("");
            statusLabel.AutoSize = false;
            statusLabel.MaximumSize = Size.Empty;
            statusLabel.MinimumSize = new Size(64, 32);
            statusLabel.Size = new Size(64, 32);
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            // Match the native checkbox text baseline, which sits above label center.
            statusLabel.Padding = new Padding(0, 0, 0, 4);
            statusLabel.UseCompatibleTextRendering = false;
            var calibrate = new RetroButton
            {
                Text = "Calibrate"
            };
            calibrate.Click += OpenCalibration;
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            var headerControls = Flow(EnabledCheckbox, statusLabel, calibrate);
            headerControls.AutoSize = false;
            header.Controls.Add(headerControls, 0, 0);
            mascot = new SleepingCat(components)
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty
            };
            header.Controls.Add(mascot, 1, 0);
            shell.Controls.Add(header, 0, 0);
            EnableNoteLabel = Caption("");
            EnableNoteLabel.Dock = DockStyle.Fill;
            EnableNoteLabel.Visible = false;
            EnableNoteLabel.TextChanged += (s, e) => EnableNoteLabel.Visible = !string.IsNullOrEmpty(EnableNoteLabel.Text);
            shell.Controls.Add(EnableNoteLabel, 0, 1);
            TabControl1 = new TabControl
            {
                Dock = DockStyle.Fill
            };
            KeysTabPage = Page("Keys");
            AutoDisableProgramsTabPage = Page("App rules");
            otherSettingsTabPage = Page("Settings");
            TabControl1.TabPages.AddRange(new[] { KeysTabPage, AutoDisableProgramsTabPage, otherSettingsTabPage, CreateAboutPage() });
            shell.Controls.Add(TabControl1, 0, 2);
            var keysLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4
            };
            keysLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            keysLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            keysLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            keysLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
            ChatterThresholdBox = new NumericUpDown
            {
                Maximum = uint.MaxValue,
                Width = 100,
                Increment = 5,
                AccessibleName = "Default blocking window in milliseconds"
            };
            ChatterThresholdBox.ValueChanged += ChatterThresholdBox_ValueChanged;
            keysLayout.Controls.Add(Flow(Caption("Default window (ms)"), ChatterThresholdBox), 0, 0);
            keysLayout.Controls.Add(Caption("Ignore repeats within this window. Higher values block more.\n0 disables filtering. Custom values below override the default."), 0, 1);
            ConfigureKeysGrid = Grid("Key / input", "Window (ms)", "Action");
            ConfigureKeysGrid.CellContentDoubleClick += ConfigureKeysGrid_CellContentDoubleClick;
            ConfigureKeysGrid.KeyDown += ConfigureKeysGrid_KeyDown;
            keysLayout.Controls.Add(ConfigureKeysGrid, 0, 2);
            var addKey = new RetroButton
            {
                Text = "+ Add input"
            };
            addKey.Click += AddKeyButton_Click;
            var addAllKeys = new RetroButton
            {
                Text = "+ Add all keys",
                AccessibleName = "Add all missing keyboard keys using the default timing"
            };
            addAllKeys.Click += AddAllKeysButton_Click;
            var updateKey = new RetroButton
            {
                Text = "Update key",
                AccessibleName = "Press a key to find its entry"
            };
            updateKey.Click += UpdateKeyButton_Click;
            undoKeys = new RetroButton
            {
                Text = "Undo",
                Enabled = false
            };
            undoKeys.Click += (s, e) => UndoKeys();
            var clearKeys = new RetroButton
            {
                Text = "Clear all"
            };
            clearKeys.Click += ClearKeys;
            var importConfig = new RetroButton
            {
                Text = "Import"
            };
            importConfig.Click += ImportConfiguration;
            var exportConfig = new RetroButton
            {
                Text = "Export"
            };
            exportConfig.Click += ExportConfiguration;
            var actions = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            var actionRow = Flow(addKey, addAllKeys, updateKey, undoKeys, clearKeys);
            actionRow.AutoSize = false;
            var transferRow = Flow(importConfig, exportConfig);
            transferRow.AutoSize = false;
            actions.Controls.Add(actionRow, 0, 0);
            actions.Controls.Add(transferRow, 0, 1);
            keysLayout.Controls.Add(actions, 0, 3);
            KeysTabPage.Controls.Add(keysLayout);
            var rules = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4
            };
            rules.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            rules.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            rules.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            rules.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            AutoDisableOnFullscreenCheckbox = Check("Pause for fullscreen apps");
            AutoDisableOnFullscreenCheckbox.CheckedChanged += AutoDisableOnFullscreenCheckbox_CheckedChanged;
            DisableOnFocusCheckbox = Check("Only while app is focused");
            DisableOnFocusCheckbox.CheckedChanged += DisableOnFocusCheckbox_CheckedChanged;
            rules.Controls.Add(Flow(AutoDisableOnFullscreenCheckbox, DisableOnFocusCheckbox), 0, 0);
            AutoDisableProgramsList = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.List,
                MultiSelect = false
            };
            AutoDisableProgramsList.Click += AutoDisableProgramsList_Click;
            rules.Controls.Add(AutoDisableProgramsList, 0, 1);
            AddProgramTextBox = new TextBox
            {
                Text = "Program Name",
                Width = 300
            };
            AddProgramTextBox.Enter += AddProgramTextBox_Enter;
            AddProgramTextBox.Leave += AddProgramTextBox_Leave;
            AddProgramTextBox.TextChanged += AddProgramTextBox_TextChanged;
            ShowProgramListButton = new RetroButton
            {
                Text = "Choose running app"
            };
            ShowProgramListButton.Click += ShowProgramListButton_Click;
            rules.Controls.Add(Flow(AddProgramTextBox, ShowProgramListButton), 0, 2);
            AddToListButton = new RetroButton
            {
                Text = "Add rule",
                Enabled = false
            };
            RemoveProgramButton = new RetroButton
            {
                Text = "Remove rule",
                Enabled = false
            };
            AddToListButton.Click += AddToListButton_Click;
            RemoveProgramButton.Click += RemoveProgramButton_Click;
            rules.Controls.Add(Flow(AddToListButton, RemoveProgramButton), 0, 3);
            AutoDisableProgramsTabPage.Controls.Add(rules);
            var settings = new AlignedFlowPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            };
            StartWithWindowsCheckbox = Check("Start with Windows");
            StartWithWindowsCheckbox.CheckedChanged += StartWithWindowsCheckbox_CheckedChanged;
            TrayIconCheckbox = Check("Start minimized / hidden");
            TrayIconCheckbox.CheckedChanged += TrayIconCheckbox_CheckedChanged;
            BackgroundModeBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 230
            };
            BackgroundModeBox.Items.AddRange(new object[] { "Taskbar", "System tray", "Silent (no icon or sound)" });
            BackgroundModeBox.SelectedIndexChanged += BackgroundModeChanged;
            MeasureFromComboBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 150
            };
            MeasureFromComboBox.Items.AddRange(new object[] { "Press", "Release" });
            MeasureFromComboBox.SelectedIndexChanged += MeasureFromComboBox_SelectedIndexChanged;
            OtherKeyResetsCheckbox = Check("Other keys reset repeat timing");
            OtherKeyResetsCheckbox.CheckedChanged += OtherKeyReset_CheckedChanged;
            ExcludeInjectedCheckbox = Check("Ignore software-generated input");
            ExcludeInjectedCheckbox.CheckedChanged += ExcludeInjectedCheckbox_CheckedChanged;
            versionAboutLabel = Caption("Version " + Application.ProductVersion);
            trackingOption = Check("Track chatter statistics");
            trackingOption.CheckedChanged += TrackingChanged;
            settings.Controls.AddRange(new Control[] { ExcludeInjectedCheckbox, OtherKeyResetsCheckbox, TrayIconCheckbox, StartWithWindowsCheckbox, trackingOption, versionAboutLabel, Flow(Caption("Background mode"), BackgroundModeBox), Flow(Caption("Measure window from"), MeasureFromComboBox) });
            otherSettingsTabPage.Controls.Add(settings);
            var hide = new RetroButton
            {
                Text = "Send to Background"
            };
            hide.Click += (s, e) => HideForm();
            var exit = new RetroButton
            {
                Text = "Exit"
            };
            exit.Click += (s, e) =>
            {
                ShouldForceClose = true;
                Close();
            };
            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var footerButtons = Flow(hide, exit);
            footerButtons.AutoSize = false;
            footer.Controls.Add(footerButtons, 0, 0);
            var restore = Caption("Restore window: CTRL + ALT + F12");
            restore.AutoSize = false;
            restore.MaximumSize = Size.Empty;
            restore.Dock = DockStyle.Fill;
            restore.TextAlign = ContentAlignment.MiddleRight;
            footer.Controls.Add(restore, 1, 0);
            shell.Controls.Add(footer, 0, 3);
            TabControl1.SelectedIndexChanged += (s, e) =>
            {
                if (calibrating && TabControl1.SelectedTab != calibrationPage)
                    StopCalibration(false);
            };
            Controls.Add(shell);
            TrayIconContextMenu = new ContextMenuStrip(components);
            ContextMenuShowButton = new ToolStripMenuItem("Open Chatter Block");
            ContextMenuExitButton = new ToolStripMenuItem("Exit");
            TrayIconContextMenu.Items.Add(ContextMenuShowButton);
            var trayPause = new ToolStripMenuItem("Pause / resume");
            trayPause.Click += (s, e) =>
            {
                Program.Blocker.TempDisable = !Program.Blocker.TempDisable;
                Program.Blocker.ResetInputState();
                Program.Blocker.SyncHooks();
                RefreshStatus();
            };
            TrayIconContextMenu.Items.Add(trayPause);
            TrayIconContextMenu.Items.Add(ContextMenuExitButton);
            TrayIconContextMenu.ItemClicked += TrayIconContextMenu_ItemClicked;
            TrayIcon = new NotifyIcon(components)
            {
                Icon = Icon,
                ContextMenuStrip = TrayIconContextMenu,
                Text = "Chatter Block"
            };
            TrayIcon.MouseDoubleClick += TrayIcon_MouseDoubleClick;
            Load += MainBlockerForm_Load;
            FormClosing += MainBlockerForm_FormClosing;
            RetroTheme.Apply(this);
            shell.BackColor = RetroTheme.Shell;
            ResumeLayout(true);
        }
    }
}
