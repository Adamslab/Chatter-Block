using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;

namespace KeyboardChatterBlocker
{
    public partial class KeyBlocker
    {
        private static ulong GetTimeMilliseconds()
        {
            return (ulong)(Stopwatch.GetTimestamp() * (1000.0 / Stopwatch.Frequency));
        }

        public readonly ChatterMetrics Metrics = new ChatterMetrics();
        public KeyboardInterceptor Interceptor;
        public Dictionary<string, string> Hotkeys = new Dictionary<string, string>();
        public enum MeasureFrom
        {
            Press, Release
        }

        public MeasureFrom MeasureMode = MeasureFrom.Press;
        public bool TempDisable = false;
        public bool ExcludeInjected = false;
        public void AutoEnableMouse()
        {
            if (Interceptor == null) return;
            if (Interceptor.InputCapture != null) { Interceptor.EnableMouseHook(); return; }
            if (!IsEnabled || IsAutoDisabled || TempDisable) { Interceptor.DisableMouseHook(); return; }
            if (KeysToChatterTime[KeysHelper.KEY_MOUSE_LEFT].HasValue || KeysToChatterTime[KeysHelper.KEY_MOUSE_RIGHT].HasValue
                || KeysToChatterTime[KeysHelper.KEY_MOUSE_MIDDLE].HasValue
                || KeysToChatterTime[KeysHelper.KEY_MOUSE_FORWARD].HasValue || KeysToChatterTime[KeysHelper.KEY_MOUSE_BACKWARD].HasValue
                || KeysToChatterTime[KeysHelper.KEY_WHEEL_CHANGE].HasValue)
            {
                Interceptor.EnableMouseHook();
            }
            else
            {
                Interceptor.DisableMouseHook();
            }
        }

        public void SyncHooks()
        {
            if (Interceptor == null) return;
            if (Interceptor.InputCapture != null || IsEnabled && !IsAutoDisabled && !TempDisable)
                Interceptor.EnableKeyboardHook();
            else Interceptor.DisableKeyboardHook();
            AutoEnableMouse();
        }

        public Keys[] BlockAllInputsKeySet = null;
        public bool ShouldBlockAll => BlockAllInputsKeySet != null && BlockAllInputsKeySet.Length > 0 && BlockAllInputsKeySet.All(k => KeyIsDown[k]);
        public bool IsAutoDisabled = false;
        public bool IsEnabled = false;
        public List<string> AutoDisablePrograms = new List<string>();
        public AcceleratedKeyMap<ulong> KeysToLastPressTime = new AcceleratedKeyMap<ulong>();
        public AcceleratedKeyMap<ulong> KeysToLastReleaseTime = new AcceleratedKeyMap<ulong>();
        public uint GlobalChatterTimeLimit = 100;
        public uint MinimumChatterTime = 0;
        public AcceleratedKeyMap<uint?> KeysToChatterTime = new AcceleratedKeyMap<uint?>();
        public AcceleratedKeyMap<bool> KeysWereDownBlocked = new AcceleratedKeyMap<bool>();
        public AcceleratedKeyMap<bool> KeyIsDown = new AcceleratedKeyMap<bool>();
        public bool AutoDisableOnFullscreen = false;
        public bool DisableOnlyIfFocus = false;
        public bool OtherKeyResetsTimeout = false;
        private Keys lastPressed = Keys.None;

        public Func<ulong> TimeProvider = GetTimeMilliseconds;

        public void ResetInputState()
        {
            KeyIsDown.Clear();
            KeysWereDownBlocked.Clear();
            KeysToLastPressTime.Clear();
            KeysToLastReleaseTime.Clear();
            lastPressed = Keys.None;
        }

        public void ForgetExpiredInputs()
        {
            if (!IsEnabled || IsAutoDisabled || TempDisable) { ResetInputState(); return; }
            ulong now = TimeProvider();
            var keys = KeysToLastPressTime.MainDictionary.Keys.Union(KeysToLastReleaseTime.MainDictionary.Keys)
                .Union(KeyIsDown.MainDictionary.Keys).Union(KeysWereDownBlocked.MainDictionary.Keys).ToArray();
            foreach (Keys key in keys)
            {
                if (KeyIsDown[key]) continue;
                ulong latest = Math.Max(KeysToLastPressTime[key], KeysToLastReleaseTime[key]);
                uint window = KeysToChatterTime[key] ?? GlobalChatterTimeLimit;
                if (latest > now || now - latest < window) continue;
                ForgetKey(key);
            }
        }

        private void ForgetKey(Keys key)
        {
            KeysToLastPressTime.Remove(key);
            KeysToLastReleaseTime.Remove(key);
            KeyIsDown.Remove(key);
            KeysWereDownBlocked.Remove(key);
            if (lastPressed == key) lastPressed = Keys.None;
        }

        public bool AllowKeyDown(Keys key, bool defaultZero)
        {
            if (!IsEnabled || IsAutoDisabled || TempDisable)
            {
                ForgetKey(key);
                return true;
            }
            uint? chatterTimeLimit = KeysToChatterTime[key];
            if ((BlockAllInputsKeySet == null || BlockAllInputsKeySet.Length == 0) && !OtherKeyResetsTimeout && GlobalChatterTimeLimit == 0 && !chatterTimeLimit.HasValue)
            {
                ForgetKey(key);
                return true;
            }
            // A held key must still repeat normally.
            if (KeyIsDown[key])
            {
                return !KeysWereDownBlocked[key];
            }
            KeyIsDown[key] = true;
            KeysWereDownBlocked[key] = false;

            ulong timeNow = TimeProvider();
            ulong timeLast = MeasureMode == MeasureFrom.Release ? KeysToLastReleaseTime[key] : KeysToLastPressTime[key];
            if (ShouldBlockAll)
            {
                KeysWereDownBlocked[key] = true;
                return false;
            }
            if (OtherKeyResetsTimeout)
            {
                if (key != lastPressed)
                {
                    lastPressed = key;
                    KeysToLastPressTime[key] = timeNow;
                    return true;
                }
                lastPressed = key;
            }
            if (timeLast == 0 || timeLast > timeNow)
            {
                KeysToLastPressTime[key] = timeNow;
                return true;
            }
            uint maxTime = chatterTimeLimit ?? (defaultZero ? 0 : GlobalChatterTimeLimit);
            ulong timePassed = timeNow - timeLast;
            if (timePassed >= maxTime || timePassed < MinimumChatterTime)
            {
                KeysToLastPressTime[key] = timeNow;
                return true;
            }
            KeysWereDownBlocked[key] = true;
            Metrics.Record(key, timePassed);
            return false;
        }

        public bool AllowKeyUp(Keys key)
        {
            if (!IsEnabled || IsAutoDisabled || TempDisable)
            {
                ForgetKey(key);
                return true;
            }
            if ((BlockAllInputsKeySet == null || BlockAllInputsKeySet.Length == 0) && !OtherKeyResetsTimeout
                && GlobalChatterTimeLimit == 0 && !KeysToChatterTime[key].HasValue)
            {
                ForgetKey(key);
                return true;
            }
            ulong timeNow = TimeProvider();
            KeyIsDown[key] = false;
            if (ShouldBlockAll)
            {
                return false;
            }
            if (!KeysWereDownBlocked[key])
            {
                KeysToLastReleaseTime[key] = timeNow;
                return true;
            }
            KeysWereDownBlocked[key] = false;
            // Side buttons activate on release; other extra releases prevent stuck keys.
            if (key == KeysHelper.KEY_MOUSE_FORWARD || key == KeysHelper.KEY_MOUSE_BACKWARD)
            {
                return false;
            }
            return true;
        }
    }
}
