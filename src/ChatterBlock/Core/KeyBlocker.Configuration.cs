using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public partial class KeyBlocker
    {
        public static readonly string ConfigFolder = GetConfigFolder();
        public static readonly string CONFIG_FILE = $"{ConfigFolder}/config.txt";
        public KeyBlocker(bool loadConfiguration = true)
        {
            if (!loadConfiguration) return;
            RemoveLegacyActivityFiles();
            if (File.Exists(CONFIG_FILE))
            {
                string[] settings;
                try { settings = File.ReadAllLines(CONFIG_FILE); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    MessageBox.Show("Could not read config.txt. Defaults will be used for this session.\n" + ex.Message, "Could not load settings");
                    settings = new string[0];
                }
                foreach (string line in settings)
                {
                    if (!string.IsNullOrWhiteSpace(line) && !line.StartsWith("#"))
                    {
                        try
                        {
                            ApplyConfigSetting(line);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Could not apply setting: {line}:\n{ex}", "Failed to load config", MessageBoxButtons.OK);
                        }
                    }
                }
            }

        }

        public static bool IsLocalStoragePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path) || path.StartsWith(@"\\", StringComparison.Ordinal)) return false;
            string root = Path.GetPathRoot(Path.GetFullPath(path));
            DriveType type = new DriveInfo(root).DriveType;
            return type == DriveType.Fixed || type == DriveType.Removable || type == DriveType.Ram;
        }

        private static string GetConfigFolder()
        {
            string folder = Path.GetDirectoryName(Application.ExecutablePath);
            if (folder.IndexOf("Program Files", StringComparison.OrdinalIgnoreCase) >= 0 || !IsLocalStoragePath(folder))
                folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KeyboardChatterBlocker");
            if (!IsLocalStoragePath(folder)) throw new IOException("Settings must be stored on a local drive.");
            return folder;
        }

        public static void RemoveLegacyActivityFiles()
        {
            // Do not touch unrelated files or other installations.
            foreach (string name in new[] { "chatter_log.csv", "chatter_log.csv.tmp", "blocker_stats.csv" })
            {
                string path = Path.Combine(ConfigFolder, name);
                if (File.Exists(path)) File.Delete(path);
            }
        }

        public static bool SettingAsBool(string setting)
        {
            return setting.ToLowerInvariant() == "true";
        }

        public void ApplyConfigSetting(string setting)
        {
            int colonIndex = setting.IndexOf(':');
            if (colonIndex == -1)
            {
                return;
            }
            string settingName = setting.Substring(0, colonIndex).Trim();
            string settingValue = setting.Substring(colonIndex + 1).Trim();
            if (settingName.StartsWith("key."))
            {
                if (!KeysHelper.TryGetKey(settingName.Substring("key.".Length), out Keys key))
                {
                    MessageBox.Show("Config file contains setting '" + setting + "', which names an invalid key.", "Chatter Block Configuration Error", MessageBoxButtons.OK);
                    return;
                }
                KeysToChatterTime[key] = uint.Parse(settingValue);
                return;
            }
            switch (settingName)
            {
                case "is_enabled":
                    IsEnabled = SettingAsBool(settingValue);
                    break;
                case "global_chatter":
                    GlobalChatterTimeLimit = uint.Parse(settingValue);
                    break;
                case "minimum_chatter_time":
                    MinimumChatterTime = uint.Parse(settingValue);
                    break;
                case "hide_in_system_tray":
                    Program.HideInSystemTray = SettingAsBool(settingValue);
                    break;
                case "auto_disable_programs":
                    AutoDisablePrograms.AddRange(settingValue.ToLowerInvariant().Split('/'));
                    break;
                case "auto_disable_on_fullscreen":
                    AutoDisableOnFullscreen = SettingAsBool(settingValue);
                    break;
                case "disable_only_on_focus":
                    DisableOnlyIfFocus = SettingAsBool(settingValue);
                    break;
                case "other_key_resets_timeout":
                    OtherKeyResetsTimeout = SettingAsBool(settingValue);
                    break;
                case "hotkey_toggle":
                    Hotkeys["toggle"] = settingValue;
                    HotKeys.Register(settingValue, () => Program.MainForm.SetEnabled(!IsEnabled));
                    break;
                case "hotkey_enable":
                    Hotkeys["enable"] = settingValue;
                    HotKeys.Register(settingValue, () => Program.MainForm.SetEnabled(true));
                    break;
                case "hotkey_disable":
                    Hotkeys["disable"] = settingValue;
                    HotKeys.Register(settingValue, () => Program.MainForm.SetEnabled(false));
                    break;
                case "hotkey_tempenable":
                    Hotkeys["tempenable"] = settingValue;
                    HotKeys.Register(settingValue, () => { TempDisable = false; ResetInputState(); SyncHooks(); });
                    break;
                case "hotkey_tempdisable":
                    Hotkeys["tempdisable"] = settingValue;
                    HotKeys.Register(settingValue, () => { TempDisable = true; ResetInputState(); SyncHooks(); });
                    break;
                case "hotkey_showform":
                    Hotkeys["showform"] = settingValue;
                    HotKeys.Register(settingValue, () =>
                    {
                        if (Program.MainForm.Visible)
                        {
                            Program.MainForm.HideForm();
                        }
                        else
                        {
                            Program.MainForm.ShowForm();
                        }
                    });
                    break;
                case "hotkey_tempblock":
                    BlockAllInputsKeySet = settingValue.Split('+').Select(s => s.Trim().ToLowerInvariant()).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => (Keys)Enum.Parse(typeof(Keys), s, true)).ToArray();
                    break;
                case "measure_from":
                    MeasureMode = (MeasureFrom)Enum.Parse(typeof(MeasureFrom), settingValue, true);
                    break;
                case "disable_tray_icon":
                    if (SettingAsBool(settingValue)) Program.BackgroundMode = BackgroundMode.Silent;
                    break;
                case "background_mode":
                    if (Enum.TryParse(settingValue, true, out BackgroundMode background) && Enum.IsDefined(typeof(BackgroundMode), background))
                    {
                        Program.BackgroundMode = background;
                    }
                    break;
                // Old settings must never bring activity recording back.
                case "save_stats":
                case "save_chatter_log":
                    break;
                case "exclude_injected":
                    ExcludeInjected = SettingAsBool(settingValue);
                    break;
            }
        }

        public void SaveConfig(bool shouldVerify = false)
        {
            AutoEnableMouse();
            string saveStr = GetConfigurationString();
            try
            {
                Directory.CreateDirectory(ConfigFolder);
                string temporary = CONFIG_FILE + ".tmp";
                File.WriteAllText(temporary, saveStr);
                if (File.Exists(CONFIG_FILE)) File.Replace(temporary, CONFIG_FILE, CONFIG_FILE + ".bak");
                else File.Move(temporary, CONFIG_FILE);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                if (shouldVerify) MessageBox.Show("Settings are active for this session but could not be saved.\n" + ex.Message, "Could not save settings");
            }

        }

        public string GetConfigurationString()
        {
            StringBuilder result = new StringBuilder(2048);
            result.Append("# Chatter Block configuration file\n");
            result.Append("background_mode: ").Append(Program.BackgroundMode).Append("\n");
            result.Append("\n");
            result.Append("is_enabled: ").Append(IsEnabled ? "true" : "false").Append("\n");
            result.Append("global_chatter: ").Append(GlobalChatterTimeLimit).Append("\n");
            result.Append("hide_in_system_tray: ").Append(Program.HideInSystemTray ? "true" : "false").Append("\n");

            result.Append($"measure_from: {MeasureMode}\n");
            result.Append($"minimum_chatter_time: {MinimumChatterTime}\n");
            result.Append("\n");
            foreach (KeyValuePair<Keys, uint?> chatterTimes in KeysToChatterTime.MainDictionary)
            {
                if (!chatterTimes.Value.HasValue)
                {
                    continue;
                }
                result.Append("key.").Append(chatterTimes.Key.Stringify()).Append(": ").Append(chatterTimes.Value.Value).Append("\n");
            }
            if (AutoDisablePrograms.Count > 0)
            {
                result.Append("auto_disable_programs: ").Append(string.Join("/", AutoDisablePrograms)).Append("\n");
            }
            result.Append("auto_disable_on_fullscreen: ").Append(AutoDisableOnFullscreen ? "true" : "false").Append("\n");
            result.Append("disable_only_on_focus: ").Append(DisableOnlyIfFocus ? "true" : "false").Append("\n");
            result.Append("other_key_resets_timeout: ").Append(OtherKeyResetsTimeout ? "true" : "false").Append("\n");
            result.Append("exclude_injected: ").Append(ExcludeInjected ? "true" : "false").Append("\n");
            result.Append("\n");
            foreach (KeyValuePair<string, string> pair in Hotkeys)
            {
                result.Append($"hotkey_{pair.Key}: {pair.Value}\n");
            }
            if (BlockAllInputsKeySet != null)
            {
                result.Append($"hotkey_tempblock: {string.Join(" + ", BlockAllInputsKeySet)}\n");
            }
            return result.ToString();
        }
    }
}
