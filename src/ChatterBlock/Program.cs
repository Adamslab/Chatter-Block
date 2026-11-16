using System;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Globalization;
using System.Runtime.InteropServices;

namespace KeyboardChatterBlocker
{
    public enum BackgroundMode { Taskbar, Tray, Silent }
    public static class Program
    {
        public static BackgroundMode BackgroundMode = BackgroundMode.Tray;
        public static readonly uint RestoreMessage = RegisterWindowMessage("ChatterBlock.RestoreWindow.v1");
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterWindowMessage(string name);
        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
        public static KeyBlocker Blocker;
        public static bool HideInSystemTray = false;
        public static bool DisableTrayIcon => BackgroundMode == BackgroundMode.Silent;
        public static MainBlockerForm MainForm;
        public static KeyboardInterceptor Interceptor;
        public static void NormalizeCulture()
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
        }
        [STAThread]
        static void Main()
        {
            NormalizeCulture();
            if (!KeyBlocker.IsLocalStoragePath(Application.ExecutablePath))
            {
                MessageBox.Show("Run Chatter Block from a local drive. Network locations are not supported.", "Local installation required");
                return;
            }
            // Slow hook callbacks can stall typing across the desktop.
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.AboveNormal;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var instance = new Mutex(true, @"Local\ChatterBlock.SingleInstance.v1", out bool first))
            {
                if (!first)
                {
                    PostMessage(new IntPtr(0xffff), RestoreMessage, IntPtr.Zero, IntPtr.Zero);
                    return;
                }
                try
                {
                    MainForm = new MainBlockerForm();
                    Application.Run(MainForm);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    MessageBox.Show("Could not prepare local settings or remove an old activity file. Close the older copy and check the data folder.\n" + ex.Message, "Local data unavailable");
                }
                finally
                {
                    Interceptor?.Dispose();
                    Blocker?.ResetInputState();
                    HotKeys.ClearAll();
                    MainForm?.Dispose();
                    instance.ReleaseMutex();
                }
            }
        }
    }
}
