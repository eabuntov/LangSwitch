using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using LangSwitch;

internal static class OfflineScorerTests
{
    private sealed class Example
    {
        public readonly string Input, Expected, Category;
        public Example(string input, string expected, string category) { Input = input; Expected = expected; Category = category; }
        public Example(string input, string category) : this(input, null, category) { }
    }

    private static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "gen") return GenerateCaseFiles();
        return RunTests();
    }

    private static OfflineScorer BuildScorer()
    {
        Dictionary<string, string> models = new Dictionary<string, string>();
        models["en"] = "data/en/en_50k.txt";
        models["ru"] = "data/ru/ru_50k.txt";
        models["fr"] = "data/fr/fr_50k.txt";
        models["de"] = "data/de/de_50k.txt";
        models["es"] = "data/es/es_50k.txt";
        models["it"] = "data/it/it_50k.txt";
        return new OfflineScorer(models);
    }

    private static int RunTests()
    {
        OfflineScorer scorer = BuildScorer();

        // The French model keeps accented words and drops apostrophe fragments.
        bool frenchAccents = scorer.IsKnown("fr", "détail") && scorer.IsKnown("fr", "école") && scorer.IsKnown("fr", "être");
        bool frenchDrops = !scorer.IsKnown("fr", "l'") && !scorer.IsKnown("fr", "d'");
        Console.WriteLine((frenchAccents && frenchDrops ? "PASS " : "FAIL ") + "French letter set keeps accents, drops apostrophes");

        // The German, Spanish, and Italian models keep accented words through
        // the shared Latin letter set and drop digit and punctuation fragments.
        bool latinAccents = scorer.IsKnown("de", "über") && scorer.IsKnown("de", "größe")
            && scorer.IsKnown("es", "año") && scorer.IsKnown("es", "tamaño")
            && scorer.IsKnown("it", "città") && scorer.IsKnown("it", "però");
        bool latinDrops = !scorer.IsKnown("de", "123") && !scorer.IsKnown("es", "l'")
            && !scorer.IsKnown("it", "un'") && !scorer.IsKnown("es", "¿?");
        Console.WriteLine((latinAccents && latinDrops ? "PASS " : "FAIL ") + "German/Spanish/Italian letter sets keep accents, drop fragments");

        int totalFailures = 0;

        // English/Russian labeled cases, routed by script as the two-model
        // scorer chose its direction; the pass count must stay 23/23.
        totalFailures += RunFile(scorer, "tests/data/scorer-cases.tsv", delegate(string token) { return RouteByScript(token); }, "en-ru");
        totalFailures += RunFile(scorer, "tests/data/scorer-fr-ru.tsv", delegate(string token) { return Pair("fr>ru"); }, "fr-ru");
        totalFailures += RunFile(scorer, "tests/data/scorer-ru-fr.tsv", delegate(string token) { return Pair("ru>fr"); }, "ru-fr");
        totalFailures += RunFile(scorer, "tests/data/scorer-fr-en.tsv", delegate(string token) { return Pair("fr>en"); }, "fr-en");
        totalFailures += RunFile(scorer, "tests/data/scorer-en-fr.tsv", delegate(string token) { return Pair("en>fr"); }, "en-fr");
        totalFailures += RunFile(scorer, "tests/data/scorer-de-en.tsv", delegate(string token) { return Pair("de>en"); }, "de-en");
        totalFailures += RunFile(scorer, "tests/data/scorer-en-de.tsv", delegate(string token) { return Pair("en>de"); }, "en-de");
        totalFailures += RunFile(scorer, "tests/data/scorer-es-en.tsv", delegate(string token) { return Pair("es>en"); }, "es-en");
        totalFailures += RunFile(scorer, "tests/data/scorer-en-es.tsv", delegate(string token) { return Pair("en>es"); }, "en-es");
        totalFailures += RunFile(scorer, "tests/data/scorer-it-en.tsv", delegate(string token) { return Pair("it>en"); }, "it-en");
        totalFailures += RunFile(scorer, "tests/data/scorer-en-it.tsv", delegate(string token) { return Pair("en>it"); }, "en-it");

        // Standard AZERTY pairs, pinned as fixed vectors because the labeled
        // files use the Legacy keymap.
        totalFailures += Check(scorer, Pair("en>frs"), "qpr3s", "après", "Standard number row");
        totalFailures += Check(scorer, Pair("frs>ru"), "cgfcb,j", "спасибо", "Standard to Russian");

        // A direction with no calibrated margin fails closed even when the
        // conversion itself is available.
        totalFailures += Check(scorer, Pair("ru>es"), "руддщ", null, "uncalibrated direction stays unknown");

        for (int i = 0; i < 100; i++) scorer.Assess("ghbdtn", Pair("en>ru"));
        long[] samples = new long[1000];
        for (int i = 0; i < samples.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            scorer.Assess(i % 2 == 0 ? "ghbdtn" : "руддщ", i % 2 == 0 ? Pair("en>ru") : Pair("ru>en"));
            samples[i] = Stopwatch.GetTimestamp() - start;
        }
        Array.Sort(samples);
        double p95 = samples[(int)(samples.Length * 0.95)] * 1000.0 / Stopwatch.Frequency;
        long workingSetMb = Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024);
        Console.WriteLine("Scoring p95: " + p95.ToString("F3") + " ms; test-process working set with all bundled models: "
            + workingSetMb + " MiB (goal 50 MB).");
        Console.WriteLine(totalFailures == 0 ? "All direction files passed." : totalFailures + " failing cases.");
        return totalFailures == 0 ? 0 : 1;
    }

    private static int Check(OfflineScorer scorer, KeymapPair pair, string token, string expected, string category)
    {
        CandidateAssessment result = scorer.Assess(token, pair);
        bool pass = expected == null
            ? result.Direction.Length == 0
            : String.Equals(result.Candidate, expected, StringComparison.Ordinal) && result.Direction.Length > 0;
        Console.WriteLine((pass ? "PASS " : "FAIL ") + category + ": " + token + " => " + result.Candidate
            + " margin=" + result.Margin.ToString("F3") + " expected=" + (expected ?? "unknown"));
        return pass ? 0 : 1;
    }

    private static KeymapPair Pair(string direction)
    {
        switch (direction)
        {
            case "en>ru": return new KeymapPair(Keymaps.Us, Keymaps.Russian);
            case "ru>en": return new KeymapPair(Keymaps.Russian, Keymaps.Us);
            case "fr>ru": return new KeymapPair(Keymaps.FrenchLegacy, Keymaps.Russian);
            case "ru>fr": return new KeymapPair(Keymaps.Russian, Keymaps.FrenchLegacy);
            case "fr>en": return new KeymapPair(Keymaps.FrenchLegacy, Keymaps.Us);
            case "en>fr": return new KeymapPair(Keymaps.Us, Keymaps.FrenchLegacy);
            case "en>frs": return new KeymapPair(Keymaps.Us, Keymaps.FrenchStandard);
            case "frs>en": return new KeymapPair(Keymaps.FrenchStandard, Keymaps.Us);
            case "frs>ru": return new KeymapPair(Keymaps.FrenchStandard, Keymaps.Russian);
            case "de>en": return new KeymapPair(Keymaps.German, Keymaps.Us);
            case "en>de": return new KeymapPair(Keymaps.Us, Keymaps.German);
            case "es>en": return new KeymapPair(Keymaps.SpanishTraditional, Keymaps.Us);
            case "en>es": return new KeymapPair(Keymaps.Us, Keymaps.SpanishTraditional);
            case "it>en": return new KeymapPair(Keymaps.Italian, Keymaps.Us);
            case "en>it": return new KeymapPair(Keymaps.Us, Keymaps.Italian);
            case "ru>es": return new KeymapPair(Keymaps.Russian, Keymaps.SpanishTraditional);
            default: throw new InvalidOperationException("unknown direction " + direction);
        }
    }

    private static KeymapPair RouteByScript(string token)
    {
        bool cyrillic = false;
        for (int i = 0; i < token.Length; i++)
            if (token[i] >= '\u0400' && token[i] <= '\u04FF') { cyrillic = true; break; }
        return cyrillic ? Pair("ru>en") : Pair("en>ru");
    }

    private static int RunFile(OfflineScorer scorer, string path, Func<string, KeymapPair> pairFor, string label)
    {
        List<Example> cases = new List<Example>();
        foreach (string line in File.ReadAllLines(path))
        {
            if (line.Length == 0) continue;
            string[] columns = line.Split('\t');
            if (columns.Length != 3) throw new InvalidDataException("Malformed labeled scorer row: " + line);
            cases.Add(new Example(columns[0], columns[1] == "-" ? null : columns[1], columns[2]));
        }
        int correct = 0;
        for (int i = 0; i < cases.Count; i++)
        {
            CandidateAssessment result = scorer.Assess(cases[i].Input, pairFor(cases[i].Input));
            bool pass = result.Direction.Length > 0
                ? String.Equals(result.Candidate, cases[i].Expected, StringComparison.Ordinal)
                : cases[i].Expected == null;
            if (pass) correct++;
            Console.WriteLine((pass ? "PASS " : "FAIL ") + label + " " + cases[i].Category + ": " + cases[i].Input + " => "
                + result.Candidate + " margin=" + result.Margin.ToString("F3")
                + " expected=" + (cases[i].Expected ?? "unknown"));
        }
        Console.WriteLine(label + ": " + correct + "/" + cases.Count + " labeled cases pass.");
        return cases.Count - correct;
    }

    // Generates the labeled case files for the new directions. Correct-case
    // inputs are derived from the target word through the keymap tables, so
    // the files stay in sync with the verified tables.
    private static int GenerateCaseFiles()
    {
        WriteGenerated("scorer-fr-ru.tsv", Pair("fr>ru"), RussianTargets(), FrenchToRussianAbstains(), new Example[0]);
        WriteGenerated("scorer-ru-fr.tsv", Pair("ru>fr"), FrenchTargets(), RussianToFrenchAbstains(), new Example[0]);
        WriteGenerated("scorer-fr-en.tsv", Pair("fr>en"), EnglishTargets(), FrenchToEnglishAbstains(), new Example[0]);
        WriteGenerated("scorer-en-fr.tsv", Pair("en>fr"), FrenchLegacyTargets(), EnglishToFrenchAbstains(),
            new Example[] {
                new Example("h[otel", "hôtel", "dead key composed"),
                new Example("[etre", "être", "dead key composed") });
        WriteGenerated("scorer-de-en.tsv", Pair("de>en"), GermanLayoutTargetsForEnglish(), GermanToEnglishAbstains(), new Example[0]);
        WriteGenerated("scorer-en-de.tsv", Pair("en>de"), EnglishTargetsForGerman(), EnglishToGermanAbstains(), new Example[0]);
        // The Spanish and Italian letters sit on the same scans as their US
        // counterparts, so no English word typed on those layouts produces a
        // different spelling; their files carry abstentions only.
        WriteGenerated("scorer-es-en.tsv", Pair("es>en"), new CorrectCase[0], SpanishToEnglishAbstains(), new Example[0]);
        WriteGenerated("scorer-en-es.tsv", Pair("en>es"), EnglishTargetsForSpanish(), EnglishToSpanishAbstains(), new Example[0]);
        WriteGenerated("scorer-it-en.tsv", Pair("it>en"), new CorrectCase[0], ItalianToEnglishAbstains(), new Example[0]);
        WriteGenerated("scorer-en-it.tsv", Pair("en>it"), EnglishTargetsForItalian(), EnglishToItalianAbstains(), new Example[0]);
        return 0;
    }

    // direction.Active is the layout the user typed on; the typed spelling of
    // a paired-language word is its conversion from the paired keymap. Words
    // whose spelling goes through a dead key cannot be generated that way and
    // are listed as manual rows.
    private static void WriteGenerated(string fileName, KeymapPair pair, CorrectCase[] targets, Example[] abstains, Example[] manualRows)
    {
        string path = "tests/data/" + fileName;
        using (StreamWriter writer = new StreamWriter(path))
        {
            foreach (CorrectCase target in targets)
            {
                string typed;
                if (!LayoutConverter.TryConvert(target.Word, pair.Paired, pair.Active, out typed))
                    throw new InvalidOperationException(target.Word + " cannot be typed on the " + pair.Active.DisplayName + " keymap");
                writer.WriteLine(typed + "\t" + target.Word + "\t" + target.Category);
            }
            foreach (Example row in manualRows)
                writer.WriteLine(row.Input + "\t" + row.Expected + "\t" + row.Category);
            foreach (Example abstain in abstains)
                writer.WriteLine(abstain.Input + "\t-\t" + abstain.Category);
        }
        Console.WriteLine("wrote " + path);
    }

    private sealed class CorrectCase
    {
        public readonly string Word, Category;
        public CorrectCase(string word, string category) { Word = word; Category = category; }
    }

    private static CorrectCase[] RussianTargets()
    {
        return new CorrectCase[] {
            new CorrectCase("привет", "clear Russian-layout mistake"),
            new CorrectCase("спасибо", "clear mistake with punctuation key"),
            new CorrectCase("работа", "clear Russian-layout mistake"),
            new CorrectCase("время", "clear Russian-layout mistake"),
            new CorrectCase("город", "clear Russian-layout mistake"),
            new CorrectCase("человек", "clear Russian-layout mistake"),
            new CorrectCase("проблема", "clear Russian-layout mistake"),
            new CorrectCase("лучший", "clear Russian-layout mistake")
        };
    }

    private static Example[] FrenchToRussianAbstains()
    {
        return new Example[] {
            new Example("bonjour", "word valid as typed"),
            new Example("maison", "word valid as typed"),
            new Example("image", "shared English/French word"),
            new Example("radio", "shared English/French word"),
            new Example("paris", "name valid as typed"),
            new Example("salut", "word valid as typed"),
            new Example("mot", "short token"),
            new Example("printf", "code-like token"),
            new Example("étape", "accented-letter digit, valid as typed"),
            new Example("célèbre", "accented-letter digits, valid as typed")
        };
    }

    private static CorrectCase[] FrenchTargets()
    {
        return new CorrectCase[] {
            new CorrectCase("maison", "clear Russian-layout mistake"),
            new CorrectCase("bonjour", "clear Russian-layout mistake"),
            new CorrectCase("école", "accented-letter digit"),
            new CorrectCase("après", "accented-letter digit"),
            new CorrectCase("détail", "accented-letter digit"),
            new CorrectCase("sortie", "clear Russian-layout mistake"),
            new CorrectCase("écrire", "accented-letter digit"),
            new CorrectCase("langue", "clear Russian-layout mistake")
        };
    }

    private static Example[] RussianToFrenchAbstains()
    {
        return new Example[] {
            new Example("привет", "word valid as typed"),
            new Example("работа", "word valid as typed"),
            new Example("иванов", "name valid as typed"),
            new Example("дом", "short token"),
            new Example("ефиду", "shared English/French word typed in Russian"),
            new Example("абвгд", "code-like token"),
            new Example("а2тед", "accented-letter digits, not a word")
        };
    }

    private static CorrectCase[] EnglishTargets()
    {
        return new CorrectCase[] {
            new CorrectCase("watch", "clear French-layout mistake"),
            new CorrectCase("world", "clear French-layout mistake"),
            new CorrectCase("quiet", "clear French-layout mistake"),
            new CorrectCase("white", "clear French-layout mistake"),
            new CorrectCase("smile", "clear French-layout mistake"),
            new CorrectCase("start", "clear French-layout mistake")
        };
    }

    private static Example[] FrenchToEnglishAbstains()
    {
        return new Example[] {
            new Example("maison", "word valid as typed"),
            new Example("monsieur", "word valid as typed"),
            new Example("salut", "word valid as typed"),
            new Example("hello", "shared word, identical positions"),
            new Example("trust", "shared word, identical positions"),
            new Example("eiffel", "name valid as typed"),
            new Example("oui", "short token"),
            new Example("printf", "code-like token, identical positions"),
            new Example("getvql", "code-like token"),
            new Example("étape", "accented-letter digit, valid as typed"),
            new Example("père", "accented-letter digit, short")
        };
    }

    private static CorrectCase[] FrenchLegacyTargets()
    {
        return new CorrectCase[] {
            new CorrectCase("alors", "clear English-layout mistake"),
            new CorrectCase("aussi", "clear English-layout mistake"),
            new CorrectCase("école", "accented-letter digit"),
            new CorrectCase("après", "accented-letter digit"),
            new CorrectCase("détail", "accented-letter digit"),
            new CorrectCase("écrire", "accented-letter digit")
        };
    }

    private static Example[] EnglishToFrenchAbstains()
    {
        return new Example[] {
            new Example("hello", "word valid as typed"),
            new Example("world", "word valid as typed"),
            new Example("language", "word valid as typed"),
            new Example("table", "shared English/French word"),
            new Example("minute", "shared English/French word"),
            new Example("radio", "shared English/French word"),
            new Example("smith", "name valid as typed"),
            new Example("paris", "name valid as typed"),
            new Example("the", "short token"),
            new Example("snake_case", "code-like token"),
            new Example("ab2cd", "code-like token with a French pair"),
            new Example("12345", "digits without letters on the key")
        };
    }

    private static CorrectCase[] GermanLayoutTargetsForEnglish()
    {
        return new CorrectCase[] {
            new CorrectCase("crazy", "clear German-layout mistake"),
            new CorrectCase("worry", "clear German-layout mistake"),
            new CorrectCase("puzzle", "clear German-layout mistake"),
            new CorrectCase("citizen", "clear German-layout mistake"),
            new CorrectCase("amazing", "clear German-layout mistake"),
            new CorrectCase("bizarre", "clear German-layout mistake")
        };
    }

    private static Example[] GermanToEnglishAbstains()
    {
        return new Example[] {
            new Example("haus", "word valid as typed"),
            new Example("straße", "word valid as typed"),
            new Example("schöne", "umlaut word valid as typed"),
            new Example("arm", "shared English/German word"),
            new Example("band", "shared English/German word"),
            new Example("berlin", "name valid as typed"),
            new Example("gut", "short token"),
            new Example("printf", "code-like token, identical positions"),
            new Example("12345", "digits")
        };
    }

    private static CorrectCase[] EnglishTargetsForGerman()
    {
        return new CorrectCase[] {
            new CorrectCase("größere", "umlaut letters"),
            new CorrectCase("schöne", "umlaut letter"),
            new CorrectCase("wählen", "umlaut letter"),
            new CorrectCase("mädchen", "umlaut letter with punctuation key"),
            new CorrectCase("hören", "umlaut letter"),
            new CorrectCase("frühe", "umlaut letter"),
            new CorrectCase("überall", "umlaut letter"),
            new CorrectCase("zeiten", "y/z swap")
        };
    }

    private static Example[] EnglishToGermanAbstains()
    {
        return new Example[] {
            new Example("hello", "word valid as typed"),
            new Example("lazy", "word valid as typed"),
            new Example("grizzly", "word valid as typed"),
            new Example("smith", "name valid as typed"),
            new Example("the", "short token"),
            new Example("snake_case", "code-like token"),
            new Example("ab'cd", "code-like token with a German pair"),
            new Example("12345", "digits"),
            new Example("asdf", "ambiguous short token")
        };
    }

    private static Example[] SpanishToEnglishAbstains()
    {
        return new Example[] {
            new Example("hello", "word valid as typed"),
            new Example("world", "word valid as typed"),
            new Example("table", "shared English/Spanish word"),
            new Example("smith", "name valid as typed"),
            new Example("the", "short token"),
            new Example("snake_case", "code-like token"),
            new Example("12345", "digits"),
            new Example("año", "Spanish word valid as typed"),
            new Example("español", "Spanish word valid as typed"),
            new Example("mañana", "Spanish word valid as typed")
        };
    }

    private static CorrectCase[] EnglishTargetsForSpanish()
    {
        return new CorrectCase[] {
            new CorrectCase("español", "letter on the apostrophe key"),
            new CorrectCase("mañana", "letter on the apostrophe key"),
            new CorrectCase("señora", "letter on the apostrophe key"),
            new CorrectCase("enseñar", "letter on the apostrophe key"),
            new CorrectCase("pequeña", "letter on the apostrophe key"),
            new CorrectCase("niños", "letter on the apostrophe key")
        };
    }

    private static Example[] EnglishToSpanishAbstains()
    {
        return new Example[] {
            new Example("hello", "word valid as typed"),
            new Example("world", "word valid as typed"),
            new Example("language", "word valid as typed"),
            new Example("table", "shared English/Spanish word"),
            new Example("radio", "shared English/Spanish word"),
            new Example("smith", "name valid as typed"),
            new Example("paris", "name valid as typed"),
            new Example("the", "short token"),
            new Example("snake_case", "code-like token"),
            new Example("12345", "digits")
        };
    }

    private static Example[] ItalianToEnglishAbstains()
    {
        return new Example[] {
            new Example("hello", "word valid as typed"),
            new Example("world", "word valid as typed"),
            new Example("trust", "shared English/Italian word"),
            new Example("smith", "name valid as typed"),
            new Example("the", "short token"),
            new Example("printf", "code-like token, identical positions"),
            new Example("12345", "digits"),
            new Example("città", "Italian word valid as typed"),
            new Example("però", "Italian word valid as typed"),
            new Example("più", "short accented word")
        };
    }

    private static CorrectCase[] EnglishTargetsForItalian()
    {
        return new CorrectCase[] {
            new CorrectCase("città", "accented letter on the apostrophe key"),
            new CorrectCase("università", "accented letter on the apostrophe key"),
            new CorrectCase("qualità", "accented letter on the apostrophe key"),
            new CorrectCase("società", "accented letter on the apostrophe key"),
            new CorrectCase("libertà", "accented letter on the apostrophe key"),
            new CorrectCase("perché", "accented letter on the bracket key"),
            new CorrectCase("poiché", "accented letter on the bracket key")
        };
    }

    private static Example[] EnglishToItalianAbstains()
    {
        return new Example[] {
            new Example("hello", "word valid as typed"),
            new Example("world", "word valid as typed"),
            new Example("final", "shared English/Italian word"),
            new Example("hotel", "shared English/Italian word"),
            new Example("smith", "name valid as typed"),
            new Example("paris", "name valid as typed"),
            new Example("the", "short token"),
            new Example("snake_case", "code-like token"),
            new Example("ab'cd", "code-like token with an Italian pair"),
            new Example("12345", "digits")
        };
    }
}
