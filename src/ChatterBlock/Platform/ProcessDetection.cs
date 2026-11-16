using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KeyboardChatterBlocker
{
    internal static class ProcessDetection
    {

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        public static string GetActiveProcessName()
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero)
            {
                return "none";
            }
            GetWindowThreadProcessId(hwnd, out uint pid);
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    return p.ProcessName.ToLowerInvariant();
                }
            }
            catch (Exception)
            {
                return "unknown";
            }
        }

        public static IEnumerable<string> GetProcessNames(bool onlyWithWindows = false)
        {
            var names = new HashSet<string>();
            foreach (System.Diagnostics.Process process in System.Diagnostics.Process.GetProcesses())
            {
                using (process)
                {
                    try { if (!onlyWithWindows || process.MainWindowHandle != IntPtr.Zero) names.Add(process.ProcessName.ToLowerInvariant()); }
                    catch (InvalidOperationException) { }
                    catch (System.ComponentModel.Win32Exception) { }
                }
            }
            return names;
        }
    }
}
