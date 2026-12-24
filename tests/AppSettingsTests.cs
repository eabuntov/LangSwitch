using System;
using System.IO;
using System.Text;
using LangSwitch;

// Verifies the settings round-trip. Run with LOCALAPPDATA pointed at a
// temporary directory so the real settings.ini is never touched.
internal static class AppSettingsTests
{
    private static int assertions;

    private static void True(bool condition, string name)
    {
        assertions++;
        if (!condition) throw new Exception(name + ": condition failed");
    }

    private static void Equal(string expected, string actual, string name)
    {
        assertions++;
        if (!String.Equals(expected, actual, StringComparison.Ordinal))
            throw new Exception(name + ": expected [" + expected + "], got [" + actual + "]");
    }

    private static int Main()
    {
        string path = AppSettings.FilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(path));

        // A settings file without the fallback key loads with today's values.
        File.WriteAllText(path, "pause=Control+Alt+Shift+F9" + Environment.NewLine
            + "manual=Control+Alt+C" + Environment.NewLine
            + "undo=Control+Alt+Z" + Environment.NewLine
            + "exclude=notepad.exe" + Environment.NewLine, new UTF8Encoding(false));
        AppSettings loaded = AppSettings.Load();
        Equal(AppSettings.FormatHotkey(new AppSettings().Hotkeys[0]), AppSettings.FormatHotkey(loaded.Hotkeys[0]), "pause hotkey kept");
        Equal("notepad.exe", String.Join(";", loaded.ExcludedProcesses), "exclusions kept");
        Equal("", loaded.FallbackLayoutId, "missing fallback loads as the default");

        // Invalid fallback values load as the default as well.
        File.WriteAllText(path, "pause=Control+Alt+Shift+F9" + Environment.NewLine
            + "manual=Control+Alt+C" + Environment.NewLine
            + "undo=Control+Alt+Z" + Environment.NewLine
            + "exclude=" + Environment.NewLine
            + "fallback=not-a-layout" + Environment.NewLine, new UTF8Encoding(false));
        Equal("", AppSettings.Load().FallbackLayoutId, "invalid fallback loads as the default");

        // A saved file round-trips the layout ID.
        AppSettings settings = new AppSettings();
        settings.FallbackLayoutId = AppSettings.ParseLayoutId("40c");
        Equal("0000040C", settings.FallbackLayoutId, "layout id normalized");
        settings.Save();
        AppSettings reloaded = AppSettings.Load();
        Equal("0000040C", reloaded.FallbackLayoutId, "fallback round-trips");
        True(AppSettings.LayoutIdValue(reloaded.FallbackLayoutId) == 0x40C, "layout id parses back to the value");

        Console.WriteLine("Passed " + assertions + " assertions.");
        return 0;
    }
}
