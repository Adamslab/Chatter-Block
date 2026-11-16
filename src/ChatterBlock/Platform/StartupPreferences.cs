using System;
using System.IO;
using Microsoft.Win32;

namespace KeyboardChatterBlocker
{
    internal static class StartupPreferences
    {
        private const string RegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "KeyboardChatterBlocker";
        private static string LegacyShortcut => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), ValueName + ".lnk");

        public static bool IsEnabled()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RegistryKey))
            {
                if (!string.IsNullOrEmpty(key?.GetValue(ValueName) as string)) return true;
            }
            return KeyBlocker.IsLocalStoragePath(LegacyShortcut) && File.Exists(LegacyShortcut);
        }

        public static void SetEnabled(bool enabled, string executable)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(RegistryKey))
            {
                if (enabled) key.SetValue(ValueName, "\"" + executable + "\"", RegistryValueKind.String);
                else key.DeleteValue(ValueName, false);
            }
            // Keep older installations from starting a second copy.
            if (KeyBlocker.IsLocalStoragePath(LegacyShortcut) && File.Exists(LegacyShortcut)) File.Delete(LegacyShortcut);
        }
    }
}
