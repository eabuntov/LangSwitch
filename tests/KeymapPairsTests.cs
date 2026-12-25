using System;
using System.Globalization;
using LangSwitch;

// Covers every scenario of the keymap-pairs delta against the pure
// SelectPair/LanguagesToLoad functions, plus the display-language detection
// rule and the installed-layout enumeration.
internal static class KeymapPairsTests
{
    private static int assertions;

    private static void True(bool condition, string name)
    {
        assertions++;
        if (!condition) throw new Exception(name + ": condition failed");
    }

    private static void Pair(KeymapPair pair, long activeLayoutId, long pairedLayoutId, string name)
    {
        assertions++;
        if (pair == null) throw new Exception(name + ": no pair selected");
        if (pair.Active.Identity != activeLayoutId || pair.Paired.Identity != pairedLayoutId)
            throw new Exception(name + ": expected pair " + activeLayoutId.ToString("X") + "/" + pairedLayoutId.ToString("X")
                + ", got " + pair.Active.Identity.ToString("X") + "/" + pair.Paired.Identity.ToString("X"));
    }

    private static void NoPair(KeymapPair pair, string name)
    {
        assertions++;
        if (pair != null) throw new Exception(name + ": expected no pair, got " + pair.Active.Identity.ToString("X") + "/" + pair.Paired.Identity.ToString("X"));
    }

    private static void Languages(string[] actual, string expected, string name)
    {
        assertions++;
        string joined = String.Join(",", actual);
        if (joined != expected) throw new Exception(name + ": expected [" + expected + "], got [" + joined + "]");
    }

    private static int Main()
    {
        // Display-language detection (D10).
        True(KeymapPairs.DetectPrimaryLanguage(CultureInfo.GetCultureInfo("ru-RU")) == "ru", "Russian display language");
        True(KeymapPairs.DetectPrimaryLanguage(CultureInfo.GetCultureInfo("en-US")) == "en", "English display language");
        True(KeymapPairs.DetectPrimaryLanguage(CultureInfo.GetCultureInfo("fr-FR")) == "fr", "French display language");
        True(KeymapPairs.DetectPrimaryLanguage(CultureInfo.GetCultureInfo("de-DE")) == "de", "German display language");
        True(KeymapPairs.DetectPrimaryLanguage(CultureInfo.GetCultureInfo("es-ES")) == "es", "Spanish display language");
        True(KeymapPairs.DetectPrimaryLanguage(CultureInfo.GetCultureInfo("it-IT")) == "it", "Italian display language");

        // IME gating is language-neutral and fails closed when classification is uncertain.
        True(KeymapPairs.ShouldBypassIme(true, true, InputMethodState.Open), "open IME bypasses processing");
        True(KeymapPairs.ShouldBypassIme(true, true, InputMethodState.Unknown), "unknown IME open state fails closed");
        True(!KeymapPairs.ShouldBypassIme(true, true, InputMethodState.Closed), "closed IME permits ordinary handling");
        True(!KeymapPairs.ShouldBypassIme(true, false, InputMethodState.Closed), "known non-IME layout permits ordinary handling");
        True(KeymapPairs.ShouldBypassIme(false, false, InputMethodState.Closed), "unknown layout classification fails closed");
        True(KeymapPairs.ShouldBypassIme(true, true, InputMethodState.Open), "Japanese IME state uses common policy");
        True(KeymapPairs.ShouldBypassIme(true, true, InputMethodState.Open), "Korean IME state uses common policy");

        long[] ruAndUs = { 0x409, 0x419 };
        long[] usAndRu = { 0x419, 0x409 };

        // Scenario: Russian display language - conversion only between Russian and English.
        Pair(KeymapPairs.SelectPair("ru", ruAndUs, 0x409, 0), 0x409, 0x419, "US active pairs with Russian");
        Pair(KeymapPairs.SelectPair("ru", usAndRu, 0x419, 0), 0x419, 0x409, "Russian active pairs with US");

        // Scenario: Unsupported layout is active - no conversion.
        NoPair(KeymapPairs.SelectPair("ru", ruAndUs, 0x809, 0), "UK English layout is unsupported");
        NoPair(KeymapPairs.SelectPair("ru", ruAndUs, 0x407, 0), "German layout is unsupported");
        NoPair(KeymapPairs.SelectPair("ru", ruAndUs, 0x0411, 0), "Japanese layout is unsupported");
        NoPair(KeymapPairs.SelectPair("ru", ruAndUs, 0x0412, 0), "Korean layout is unsupported");
        NoPair(KeymapPairs.SelectPair("ru", ruAndUs, Keymaps.FrenchStandard.Identity, 0), "uninstalled French Standard is not paired");

        // Scenario: Secondary layout is active (French Legacy active with Russian primary).
        long[] russianWithFrench = { 0x419, 0x40C };
        Pair(KeymapPairs.SelectPair("ru", russianWithFrench, 0x40C, 0), 0x40C, 0x419, "French active pairs with Russian");
        Pair(KeymapPairs.SelectPair("de", new long[] { 0x0407, 0x040A }, 0x040A, 0), 0x040A, 0x0407, "Spanish active pairs with German");

        // Scenario: Primary layout is active uses the configured fallback.
        Pair(KeymapPairs.SelectPair("ru", ruAndUs, 0x419, 0x409), 0x419, 0x409, "explicit US fallback");

        // Scenario: fallback default comes from installed order.
        long[] frenchFirst = { 0x419, 0x40C, 0x409 };
        Pair(KeymapPairs.SelectPair("ru", frenchFirst, 0x419, 0), 0x419, 0x40C, "default fallback is first installed secondary");
        Pair(KeymapPairs.SelectPair("ru", frenchFirst, 0x419, 0x409), 0x419, 0x409, "changed fallback is honored");

        // Fallback values that are missing, invalid, or uninstalled fall back to the default.
        Pair(KeymapPairs.SelectPair("ru", frenchFirst, 0x419, Keymaps.FrenchStandard.Identity), 0x419, 0x40C, "uninstalled fallback falls back to default");
        Pair(KeymapPairs.SelectPair("ru", frenchFirst, 0x419, 0x1111), 0x419, 0x40C, "invalid fallback falls back to default");

        // Scenario: no secondary layout installed - no conversion.
        NoPair(KeymapPairs.SelectPair("ru", new long[] { 0x419 }, 0x419, 0), "only Russian installed");

        // Which languages to load (D5).
        Languages(KeymapPairs.LanguagesToLoad("ru", new long[] { 0x409, 0x40C, Keymaps.FrenchStandard.Identity }), "ru,en,fr", "three-model case");
        Languages(KeymapPairs.LanguagesToLoad("de", new long[] { 0x409, 0x0C0A, 0x0410 }), "de,en,es,it", "German with three secondary locales");
        Languages(KeymapPairs.LanguagesToLoad("ru", new long[] { 0x409 }), "ru,en", "two-model case");
        Languages(KeymapPairs.LanguagesToLoad("ru", new long[] { 0x419 }), "ru", "primary alone");
        Languages(KeymapPairs.LanguagesToLoad("de", new long[] { 0x409, 0x419 }), "de,en,ru", "German primary loads German and installed secondary models");

        // Both French variants installed: the active variant is the one in play.
        long[] allFrench = { 0x409, 0x40C, Keymaps.FrenchStandard.Identity, 0x419 };
        Pair(KeymapPairs.SelectPair("ru", allFrench, Keymaps.FrenchStandard.Identity, 0), Keymaps.FrenchStandard.Identity, 0x419, "Standard active pairs with Russian");
        Pair(KeymapPairs.SelectPair("ru", allFrench, 0x40C, 0), 0x40C, 0x419, "Legacy active pairs with Russian");
        Pair(KeymapPairs.SelectPair("ru", allFrench, 0x419, Keymaps.FrenchStandard.Identity), 0x419, Keymaps.FrenchStandard.Identity, "Standard chosen as fallback");

        // A French display language with both variants installed.
        long[] frenchPrimary = { 0x40C, Keymaps.FrenchStandard.Identity, 0x409 };
        Pair(KeymapPairs.SelectPair("fr", frenchPrimary, Keymaps.FrenchStandard.Identity, 0), Keymaps.FrenchStandard.Identity, 0x409, "French primary with Standard active");
        Pair(KeymapPairs.SelectPair("fr", frenchPrimary, 0x409, 0), 0x409, 0x40C, "US active pairs with first installed French");
        True(KeymapPairs.LanguageKeymap("fr", frenchPrimary) == Keymaps.FrenchLegacy, "first installed French is the language keymap");
        True(KeymapPairs.LanguageKeymap("fr", new long[] { 0x409 }) == Keymaps.FrenchLegacy, "uninstalled French falls back to Legacy");
        True(KeymapPairs.LanguageKeymap("de", new long[] { 0x409 }) == Keymaps.German, "uninstalled German falls back to German");
        True(KeymapPairs.LanguageKeymap("es", new long[] { 0x409 }) == Keymaps.Spanish, "uninstalled Spanish falls back to Spanish");
        True(KeymapPairs.LanguageKeymap("it", new long[] { 0x409 }) == Keymaps.Italian, "uninstalled Italian falls back to Italian");

        // Secondary keymaps listed for the Settings fallback control.
        Keymap[] secondary = KeymapPairs.SecondaryKeymaps("ru", frenchFirst);
        assertions++;
        if (secondary.Length != 2 || secondary[0].LayoutId != 0x40C || secondary[1].LayoutId != 0x409)
            throw new Exception("Settings list: expected French then US in installed order");

        // The installed-layout enumeration returns real layout IDs.
        long[] installed = KeymapPairs.GetInstalledLayoutIdentities();
        True(installed.Length >= 1, "at least one layout is installed");

        // Token membership per pair (design D7): the digit keys that carry
        // accented letters join a token for US/French (Legacy), and the
        // circumflex dead key joins too; digits still discard for US/Russian.
        KeymapPair usFrench = new KeymapPair(Keymaps.Us, Keymaps.FrenchLegacy);
        True(usFrench.IsTokenKey(0x03), "'2' key joins for US/French");
        True(usFrench.IsTokenKey(0x0A), "'9' key (ç) joins for US/French");
        True(usFrench.IsTokenKey(0x1A), "'[' key (dead circumflex) joins for US/French");
        True(usFrench.IsTokenKey(0x08), "'7' key (è) joins for US/French");
        KeymapPair usRussian = new KeymapPair(Keymaps.Us, Keymaps.Russian);
        True(!usRussian.IsTokenKey(0x03), "a digit still discards for US/Russian");
        True(!usRussian.IsTokenKey(0x35), "'/' carries no letter pair for US/Russian");
        True(usRussian.IsTokenKey(0x1A), "'[' (Cyrillic kh) joins for US/Russian");
        True(usRussian.IsTokenKey(0x10), "letter keys join for US/Russian");

        Console.WriteLine("Passed " + assertions + " assertions.");
        return 0;
    }
}
