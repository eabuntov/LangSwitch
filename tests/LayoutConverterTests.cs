using System;
using LangSwitch;

internal static class LayoutConverterTests
{
    private static int assertions;

    private static void Equal(string expected, string actual, string name)
    {
        assertions++;
        if (!String.Equals(expected, actual, StringComparison.Ordinal))
            throw new Exception(name + ": expected [" + expected + "], got [" + actual + "]");
    }

    private static void Throws<T>(Action action, string name) where T : Exception
    {
        assertions++;
        try { action(); }
        catch (T) { return; }
        throw new Exception(name + ": expected " + typeof(T).Name);
    }

    private static int Main()
    {
        Equal("привет", LayoutConverter.EnglishToRussianText("ghbdtn"), "English to Russian");
        Equal("hello", LayoutConverter.RussianToEnglishText("руддщ"), "Russian to English");
        Equal("ПрИвЕт", LayoutConverter.EnglishToRussianText("GhBdTn"), "case");
        Equal("ХЪЖЭЯЧСМИТЬБЮ.Ё", LayoutConverter.EnglishToRussianText("[];'ZXCVBNM,./`").ToUpperInvariant(), "punctuation and ё");
        Equal("!? 123", LayoutConverter.EnglishToRussianText("!? 123"), "unsupported symbols unchanged");
        Equal("ghbdtn, vbh!", LayoutConverter.RussianToEnglishText("привет, мир!"), "unmapped punctuation preserved");
        Throws<ArgumentNullException>(delegate { LayoutConverter.EnglishToRussianText(null); }, "null input");
        Console.WriteLine("Passed " + assertions + " assertions.");
        return 0;
    }
}
