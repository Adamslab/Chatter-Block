using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public static class KeysHelper
    {
        public static IEnumerable<Keys> GetKeyboardKeys()
        {
            return Enum.GetValues(typeof(Keys)).Cast<Keys>()
                .Where(key => (int)key >= 8 && (int)key <= 254 && key != Keys.Packet && key != Keys.ProcessKey)
                .Distinct().OrderBy(key => key.Stringify());
        }

        public static IEnumerable<Keys> GetSelectableInputs()
        {
            return GetKeyboardKeys().Concat(new[] { KEY_MOUSE_LEFT, KEY_MOUSE_RIGHT, KEY_MOUSE_MIDDLE,
                KEY_MOUSE_FORWARD, KEY_MOUSE_BACKWARD, KEY_WHEEL_CHANGE }).OrderBy(key => key.Stringify());
        }

        public const Keys KEY_MOUSE_LEFT = (Keys)513, KEY_MOUSE_RIGHT = (Keys)514, KEY_MOUSE_MIDDLE = (Keys)515,
            KEY_MOUSE_FORWARD = (Keys)516, KEY_MOUSE_BACKWARD = (Keys)517,
            KEY_WHEEL_CHANGE = (Keys)518;
        public static bool TryGetKey(string name, out Keys key)
        {
            if (Enum.TryParse(name, true, out key))
            {
                return (int)key > 0 && (int)key <= 518;
            }
            string lowered = name.ToLowerInvariant();
            if (lowered == "mouse_left")
            {
                key = KEY_MOUSE_LEFT;
                return true;
            }
            else if (lowered == "mouse_right")
            {
                key = KEY_MOUSE_RIGHT;
                return true;
            }
            else if (lowered == "mouse_middle")
            {
                key = KEY_MOUSE_MIDDLE;
                return true;
            }
            else if (lowered == "mouse_forward")
            {
                key = KEY_MOUSE_FORWARD;
                return true;
            }
            else if (lowered == "mouse_backward")
            {
                key = KEY_MOUSE_BACKWARD;
                return true;
            }
            else if (lowered == "wheel_change")
            {
                key = KEY_WHEEL_CHANGE;
                return true;
            }
            key = default;
            return false;
        }

        public static string Stringify(this Keys key)
        {
            if ((int)key >= 513 && (int)key <= 518)
            {
                switch ((int)key)
                {
                    case 513: return "mouse_left";
                    case 514: return "mouse_right";
                    case 515: return "mouse_middle";
                    case 516: return "mouse_forward";
                    case 517: return "mouse_backward";
                    case 518: return "wheel_change";
                }
            }
            return key.ToString();
        }
    }
}
