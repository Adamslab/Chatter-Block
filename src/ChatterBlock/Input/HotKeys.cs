using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    internal static class HotKeys
    {
        [Flags]
        internal enum KeyModifiers : uint { None = 0, Alt = 1, Control = 2, Shift = 4, Windows = 8 }
        private static readonly Dictionary<int, Action> actions = new Dictionary<int, Action>();
        private static IntPtr window;
        private static int nextId = 100;

        internal sealed class MessageFilter : IMessageFilter
        {
            public bool PreFilterMessage(ref Message message)
            {
                if (message.Msg != 0x0312 || message.HWnd != window) return false;
                if (actions.TryGetValue((int)message.WParam, out Action action)) action();
                return true;
            }
        }

        internal static Keys Parse(string combo, out KeyModifiers modifiers)
        {
            Keys key = Keys.None;
            modifiers = KeyModifiers.None;
            foreach (string token in combo.Split('+').Select(value => value.Trim().ToLowerInvariant()).Where(value => value.Length > 0))
            {
                switch (token)
                {
                    case "alt": modifiers |= KeyModifiers.Alt; break;
                    case "control": modifiers |= KeyModifiers.Control; break;
                    case "shift": modifiers |= KeyModifiers.Shift; break;
                    case "win": modifiers |= KeyModifiers.Windows; break;
                    default:
                        if (key != Keys.None || !KeysHelper.TryGetKey(token, out key) || (int)key > 254)
                            throw new FormatException("A hotkey needs exactly one keyboard key.");
                        break;
                }
            }
            if (key == Keys.None) throw new FormatException("A hotkey needs a keyboard key after its modifiers.");
            return key;
        }

        public static int Register(string combo, Action action)
        {
            Keys key = Parse(combo, out KeyModifiers modifiers);
            int id = nextId++;
            window = Program.MainForm.Handle;
            if (!RegisterHotKey(window, id, modifiers, key)) return 0;
            actions.Add(id, action);
            return id;
        }

        public static void ClearAll()
        {
            foreach (int id in actions.Keys) UnregisterHotKey(window, id);
            actions.Clear();
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr window, int id, KeyModifiers modifiers, Keys key);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr window, int id);
    }
}
