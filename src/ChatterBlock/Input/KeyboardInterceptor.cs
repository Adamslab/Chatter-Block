using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public sealed class KeyboardInterceptor : IDisposable
    {
        public const int WM_KEYDOWN = 0x0100, WM_KEYUP = 0x0101, WM_SYSKEYDOWN = 0x0104, WM_SYSKEYUP = 0x0105;
        public const int WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202, WM_RBUTTONDOWN = 0x0204, WM_RBUTTONUP = 0x0205,
            WM_MBUTTONDOWN = 0x0207, WM_MBUTTONUP = 0x0208, WM_XBUTTONDOWN = 0x020B, WM_XBUTTONUP = 0x020C, WM_MOUSEWHEEL = 0x020A;
        private const int KeyboardHook = 13, MouseHook = 14;
        private readonly HookProc keyboardCallback, mouseCallback;
        private readonly KeyBlocker blocker;
        private readonly bool hooksAllowed;
        private int lastWheelDirection;
        public IntPtr KeyboardHookID { get; private set; }
        public IntPtr MouseHookID { get; private set; }
        // Modal tools need the raw input that chatter filtering would otherwise hide.
        public Func<Keys, bool, bool, bool> InputCapture;

        public KeyboardInterceptor(KeyBlocker blocker, bool installHook = true)
        {
            this.blocker = blocker;
            hooksAllowed = installHook;
            blocker.Interceptor = this;
            keyboardCallback = KeyboardHookCallback;
            mouseCallback = MouseHookCallback;
            if (installHook) EnableKeyboardHook();
        }

        public void EnableKeyboardHook()
        {
            if (hooksAllowed && KeyboardHookID == IntPtr.Zero) KeyboardHookID = SetHook(KeyboardHook, keyboardCallback);
        }

        public void EnableMouseHook()
        {
            if (hooksAllowed && MouseHookID == IntPtr.Zero) MouseHookID = SetHook(MouseHook, mouseCallback);
        }

        private static IntPtr SetHook(int kind, HookProc callback)
        {
            using (Process process = Process.GetCurrentProcess())
            using (ProcessModule module = process.MainModule)
                return SetWindowsHookEx(kind, callback, GetModuleHandle(module.ModuleName), 0);
        }

        public IntPtr KeyboardHookCallback(int code, IntPtr message, IntPtr data)
        {
            if (code < 0) return CallNextHookEx(KeyboardHookID, code, message, data);
            int value = (int)message;
            bool down = value == WM_KEYDOWN || value == WM_SYSKEYDOWN;
            if (!down && value != WM_KEYUP && value != WM_SYSKEYUP) return CallNextHookEx(KeyboardHookID, code, message, data);
            var input = Marshal.PtrToStructure<KeyboardInput>(data);
            var key = (Keys)input.Key;
            bool injected = (input.Flags & 0x12) != 0;
            if (InputCapture != null && InputCapture(key, down, injected)) return (IntPtr)1;
            if (blocker.ExcludeInjected && injected) return CallNextHookEx(KeyboardHookID, code, message, data);
            bool allowed = down ? blocker.AllowKeyDown(key, false) : blocker.AllowKeyUp(key);
            return allowed ? CallNextHookEx(KeyboardHookID, code, message, data) : (IntPtr)1;
        }

        public IntPtr MouseHookCallback(int code, IntPtr message, IntPtr data)
        {
            if (code < 0) return CallNextHookEx(MouseHookID, code, message, data);
            int value = (int)message;
            if (value == WM_MOUSEWHEEL)
            {
                var input = Marshal.PtrToStructure<MouseInput>(data);
                int direction = Math.Sign((short)(input.Data >> 16));
                if (direction != lastWheelDirection)
                {
                    bool allowed = blocker.AllowKeyDown(KeysHelper.KEY_WHEEL_CHANGE, true);
                    blocker.AllowKeyUp(KeysHelper.KEY_WHEEL_CHANGE);
                    if (!allowed) return (IntPtr)1;
                    lastWheelDirection = direction;
                }
                return CallNextHookEx(MouseHookID, code, message, data);
            }

            Keys key;
            bool down;
            switch (value)
            {
                case WM_LBUTTONDOWN: case WM_LBUTTONUP: key = KeysHelper.KEY_MOUSE_LEFT; down = value == WM_LBUTTONDOWN; break;
                case WM_RBUTTONDOWN: case WM_RBUTTONUP: key = KeysHelper.KEY_MOUSE_RIGHT; down = value == WM_RBUTTONDOWN; break;
                case WM_MBUTTONDOWN: case WM_MBUTTONUP: key = KeysHelper.KEY_MOUSE_MIDDLE; down = value == WM_MBUTTONDOWN; break;
                case WM_XBUTTONDOWN: case WM_XBUTTONUP: key = Keys.None; down = value == WM_XBUTTONDOWN; break;
                default: return CallNextHookEx(MouseHookID, code, message, data);
            }
            var mouse = Marshal.PtrToStructure<MouseInput>(data);
            if (key == Keys.None) key = (mouse.Data >> 16) == 2 ? KeysHelper.KEY_MOUSE_FORWARD : KeysHelper.KEY_MOUSE_BACKWARD;
            if (InputCapture != null && InputCapture(key, down, (mouse.Flags & 3) != 0)) return (IntPtr)1;
            bool pass = down ? blocker.AllowKeyDown(key, true) : blocker.AllowKeyUp(key);
            return pass ? CallNextHookEx(MouseHookID, code, message, data) : (IntPtr)1;
        }

        public void DisableKeyboardHook()
        {
            if (KeyboardHookID == IntPtr.Zero) return;
            UnhookWindowsHookEx(KeyboardHookID);
            KeyboardHookID = IntPtr.Zero;
        }

        public void DisableMouseHook()
        {
            if (MouseHookID == IntPtr.Zero) return;
            UnhookWindowsHookEx(MouseHookID);
            MouseHookID = IntPtr.Zero;
        }

        public void Dispose()
        {
            InputCapture = null;
            DisableKeyboardHook();
            DisableMouseHook();
        }

        private delegate IntPtr HookProc(int code, IntPtr message, IntPtr data);
        [StructLayout(LayoutKind.Sequential)]
        private struct KeyboardInput { public uint Key, ScanCode, Flags, Time; public IntPtr ExtraInfo; }
        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput { public int X, Y; public uint Data, Flags, Time; public IntPtr ExtraInfo; }
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int kind, HookProc callback, IntPtr module, uint thread);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr GetModuleHandle(string module);
    }
}
