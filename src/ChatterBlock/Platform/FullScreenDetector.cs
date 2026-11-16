using System.Runtime.InteropServices;

namespace KeyboardChatterBlocker
{
    internal static class FullScreenDetector
    {
        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out int state);

        public static bool IsFullscreen()
        {
            return SHQueryUserNotificationState(out int state) == 0 && state == 3;
        }
    }
}
