using System;
using LangSwitch;

internal static class LayoutConverterTests
{
    private static int assertions;

    private static void Converted(string expected, string text, Keymap source, Keymap target, string name)
    {
        assertions++;
        string result;
        if (!LayoutConverter.TryConvert(text, source, target, out result))
            throw new Exception(name + ": conversion unavailable for [" + text + "]");
        if (!String.Equals(expected, result, StringComparison.Ordinal))
            throw new Exception(name + ": expected [" + expected + "], got [" + result + "]");
    }

    private static void Unavailable(string text, Keymap source, Keymap target, string name)
    {
        assertions++;
        string result;
        if (LayoutConverter.TryConvert(text, source, target, out result))
            throw new Exception(name + ": expected [" + text + "] to be refused, got [" + result + "]");
    }

    private static int Main()
    {
        Keymap us = Keymaps.Us;
        Keymap ru = Keymaps.Russian;
        Keymap frLegacy = Keymaps.FrenchLegacy;
        Keymap frStandard = Keymaps.FrenchStandard;

        // English/Russian behavior is unchanged by the rewrite.
        Converted("привет", "ghbdtn", us, ru, "English to Russian");
        Converted("hello", "руддщ", ru, us, "Russian to English");
        Converted("ПрИвЕт", "GhBdTn", us, ru, "case preserved");
        // Design D2: every character must sit on a convertible key, so
        // spaces and punctuation make a selection unavailable, exactly as
        // manual conversion refuses them today.
        Unavailable("руддщ цщкд", ru, us, "space key carries no letter pair");
        Unavailable("ghbdtn, vbh!", ru, us, "punctuation keys carry no letter pair and are refused");
        Unavailable("!? 123", us, ru, "digits carry no letters in US/Russian");
        Unavailable("привет!", ru, us, "punctuation-bearing token refused");
        try { string r; LayoutConverter.TryConvert(null, us, ru, out r); throw new Exception("null input accepted"); }
        catch (ArgumentNullException) { assertions++; }

        // French vectors from the live-correction delta.
        Converted("maison", ";qison", us, frLegacy, "US to French Legacy");
        Converted("watch", "zqtch", frLegacy, us, "French Legacy to US");
        Converted("salut", "ыйдге", ru, frLegacy, "Russian to French");
        Converted("détail", "d2tqil", us, frLegacy, "accented letter on a digit key");
        Converted("après", "qpr3s", us, frStandard, "Standard AZERTY number row");
        Converted("hôpital", "h[opitql", us, frLegacy, "dead key composed");

        // Positional conversion of French-typed text to Russian: 'j' sits on
        // the scan of Russian 'о', so `cgfcb;j` is the French-typed spelling
        // of спасибо.
        Converted("спасибо", "cgfcb;j", frLegacy, ru, "French to Russian");
        Converted("привет", "ghbdtn", frLegacy, ru, "French and US share these key positions");

        // Case is preserved across pairs.
        Converted("ПРИВЕТ", "GHBDTN", us, ru, "all caps");
        Converted("D2TQIL", "DÉTAIL", frLegacy, us, "caps with accents");
        Converted("Détail", "D2tqil", us, frLegacy, "mixed case with accent");
        Converted("d2tqil", "détail", frLegacy, us, "reverse accent vector");

        // Manual conversion has no minimum length; short vectors from the
        // proposal and delta are covered here rather than as auto-correct.
        Converted("avec", "qvec", us, frLegacy, "short shared-letter vector");
        Converted("très", "tr7s", us, frLegacy, "short accented digit vector");
        Converted("être", "4tre", us, frStandard, "Standard prints ê");
        Converted("4tre", "être", frStandard, us, "Standard to US");

        // Dead keys compose only with a following composable letter.
        Unavailable("e[etre", frLegacy, us, "trailing dead key refused");
        Unavailable("[x", us, frLegacy, "dead key before a non-letter refused");
        Unavailable("[1", us, frLegacy, "dead key before a digit refused");
        Converted("être", "[etre", us, frLegacy, "dead key opens the token and composes");
        Converted("4tre", "être", frStandard, us, "Standard prints ê; Legacy does not");
        Unavailable("être", frLegacy, us, "composed glyph not on a Legacy key");

        // Characters that sit on non-convertible keys make it unavailable.
        Unavailable("12345", us, frLegacy, "digits without letters on the key");
        Unavailable("détail!", frLegacy, us, "exclamation key carries no letter pair");

        Console.WriteLine("Passed " + assertions + " assertions.");
        return 0;
    }
}
