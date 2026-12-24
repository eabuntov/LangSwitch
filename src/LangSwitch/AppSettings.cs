using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace LangSwitch
{
    internal sealed class AppSettings
    {
        public Keys[] Hotkeys = { Keys.Control | Keys.Alt | Keys.Shift | Keys.F9, Keys.Control | Keys.Alt | Keys.C, Keys.Control | Keys.Alt | Keys.Z };
        public string[] ExcludedProcesses = new string[0];
        // Layout ID of the fallback layout as written in settings.ini, e.g.
        // "00000409". Empty means the default (the first installed secondary).
        public string FallbackLayoutId = String.Empty;

        public static AppSettings Load()
        {
            AppSettings settings = new AppSettings();
            string path = FilePath;
            if (!File.Exists(path)) return settings;
            try
            {
                Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    int split = line.IndexOf('=');
                    if (split > 0) values[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
                }
                if (values.ContainsKey("pause")) settings.Hotkeys[0] = ParseHotkey(values["pause"]);
                if (values.ContainsKey("manual")) settings.Hotkeys[1] = ParseHotkey(values["manual"]);
                if (values.ContainsKey("undo")) settings.Hotkeys[2] = ParseHotkey(values["undo"]);
                if (values.ContainsKey("exclude")) settings.ExcludedProcesses = ParseExclusions(values["exclude"]);
                if (values.ContainsKey("fallback")) settings.FallbackLayoutId = ParseLayoutId(values["fallback"]);
                ValidateHotkeys(settings.Hotkeys);
            }
            catch { return new AppSettings(); }
            return settings;
        }

        public void Save()
        {
            string directory = Path.GetDirectoryName(FilePath);
            Directory.CreateDirectory(directory);
            string text = "pause=" + FormatHotkey(Hotkeys[0]) + Environment.NewLine
                + "manual=" + FormatHotkey(Hotkeys[1]) + Environment.NewLine
                + "undo=" + FormatHotkey(Hotkeys[2]) + Environment.NewLine
                + "exclude=" + String.Join(";", ExcludedProcesses) + Environment.NewLine
                + "fallback=" + FallbackLayoutId + Environment.NewLine;
            File.WriteAllText(FilePath, text, new UTF8Encoding(false));
        }

        public static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LangSwitch", "settings.ini"); }
        }

        public static Keys ParseHotkey(string text)
        {
            Keys result = Keys.None;
            foreach (string raw in text.Split('+'))
            {
                string part = raw.Trim();
                if (part.Length == 0) throw new FormatException("Empty hotkey component.");
                if (part.Equals("Control", StringComparison.OrdinalIgnoreCase) || part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase)) result |= Keys.Control;
                else if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase)) result |= Keys.Alt;
                else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase)) result |= Keys.Shift;
                else result |= (Keys)Enum.Parse(typeof(Keys), part, true);
            }
            if ((result & Keys.KeyCode) == Keys.None || (result & (Keys.Control | Keys.Alt | Keys.Shift)) == Keys.None)
                throw new FormatException("A hotkey must include a key and at least one modifier.");
            return result;
        }

        public static string FormatHotkey(Keys value) { return value.ToString().Replace(", ", "+"); }

        public static void ValidateHotkeys(Keys[] values)
        {
            if (values == null || values.Length != 3) throw new ArgumentException("Three hotkeys are required.");
            for (int i = 0; i < values.Length; i++)
                for (int j = i + 1; j < values.Length; j++)
                    if (values[i] == values[j]) throw new ArgumentException("Hotkeys must be different.");
        }

        public static string[] ParseExclusions(string value)
        {
            return (value ?? String.Empty).Split(new char[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => Path.GetFileName(x.Trim())).Where(x => x.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        // A missing or invalid value loads as the empty default; a valid one
        // is normalized to the eight-digit layout identity form. Variant
        // layouts (KLID 0001xxxx) are stored with their Windows variant tag,
        // e.g. F0CE040C for French (Standard, AZERTY).
        public static string ParseLayoutId(string value)
        {
            long layoutId;
            if (!Int64.TryParse((value ?? String.Empty).Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out layoutId)
                || layoutId <= 0 || layoutId > 0xFFFFFFFFL) return String.Empty;
            return layoutId.ToString("X8", CultureInfo.InvariantCulture);
        }

        public static long LayoutIdValue(string value)
        {
            long layoutId;
            if (!Int64.TryParse((value ?? String.Empty).Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out layoutId)
                || layoutId <= 0 || layoutId > 0xFFFFFFFFL) return 0;
            return layoutId;
        }
    }
}
