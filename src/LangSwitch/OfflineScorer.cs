using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace LangSwitch
{
    public sealed class CandidateAssessment
    {
        public readonly string Direction;
        public readonly string Candidate;
        public readonly double Margin;
        public readonly double Confidence;

        internal CandidateAssessment(string direction, string candidate, double margin, double confidence)
        {
            Direction = direction;
            Candidate = candidate;
            Margin = margin;
            Confidence = confidence;
        }
    }

    /// <summary>
    /// Deterministic word-frequency plus character 2-4-gram language scorer.
    /// Assessment compares a token read in the active keymap with its
    /// conversion into the paired keymap, using exactly the two language
    /// models of the active pair (design D6).
    /// </summary>
    public sealed class OfflineScorer
    {
        private const int MinimumLength = 5;
        // The bundled files are frequency-ranked. Keeping the most common
        // entries bounds the in-memory word and n-gram tables for the tray app.
        private const int MaximumModelWords = 12000;

        // Minimum margin per conversion direction, calibrated on the labeled
        // cases in tests/data. English/Russian keeps the values the two-model
        // scorer was tuned with; each new direction records its own value here
        // after its labeled file passes. A direction without an entry fails
        // closed and never auto-corrects (manual conversion still works).
        private static readonly Dictionary<string, double> MinimumMargins = new Dictionary<string, double>
        {
            { "en>ru", 0.48 },
            { "ru>en", 0.48 },
            // French/Russian: labeled margins land at 4.2-10.4 for corrections
            // and -3.8..0.9 for abstentions.
            { "fr>ru", 2.0 },
            { "ru>fr", 4.0 },
            // French/English: corrections 1.4-7.1 (quiet is the weakest),
            // abstentions stay below 0.2 among known candidates.
            { "fr>en", 1.2 },
            { "en>fr", 2.4 },
            // German/English: corrections 2.8-4.1 (bizarre is the weakest),
            // abstentions stay at or below 0 among known candidates.
            { "de>en", 1.5 },
            // English/German: corrections 3.4-6.2 ([berall is the weakest),
            // abstentions reach 1.8 among known candidates (ab'cd).
            { "en>de", 2.4 },
            // English/Spanish: corrections 4.5-5.8, abstentions stay at 0.
            // The reverse direction has no entry: Spanish letters share the US
            // scans, so es>en never yields a differing English candidate.
            { "en>es", 3.0 },
            // English/Italian: corrections 2.4-4.6 (universit is the
            // weakest), abstentions stay at or below 0 among known
            // candidates. The reverse direction has no entry for the same
            // reason as es>en: Italian letters share the US scans.
            { "en>it", 1.5 }
        };

        private readonly Dictionary<string, LanguageModel> models = new Dictionary<string, LanguageModel>();

        /// <summary>Creates the scorer from one frequency file per language, keyed by language code.</summary>
        public OfflineScorer(IDictionary<string, string> modelPaths)
        {
            if (modelPaths == null) throw new ArgumentNullException("modelPaths");
            foreach (KeyValuePair<string, string> entry in modelPaths)
                models[entry.Key] = LanguageModel.Load(entry.Value, entry.Key);
        }

        /// <summary>True when the word is in the language's model; the language must have been loaded.</summary>
        public bool IsKnown(string language, string word)
        {
            LanguageModel model;
            return models.TryGetValue(language, out model) && model.IsKnown(word);
        }

        /// <summary>
        /// Assesses a token for a pair: unknown when it is short, no pair is
        /// active, it is a known word in the active keymap's language, or its
        /// conversion is unavailable or not sufficiently better supported.
        /// </summary>
        public CandidateAssessment Assess(string token, KeymapPair pair)
        {
            if (String.IsNullOrEmpty(token) || token.Length < MinimumLength || pair == null)
                return Unknown(token);

            LanguageModel activeModel, pairedModel;
            if (!models.TryGetValue(pair.ActiveLanguage, out activeModel)
                || !models.TryGetValue(pair.PairedLanguage, out pairedModel))
                return Unknown(token);

            // Never convert a token that is a known word as typed, even if
            // its conversion is a known word in the paired language.
            if (activeModel.IsKnown(token)) return Unknown(token);

            string converted;
            if (!LayoutConverter.TryConvert(token, pair.Active, pair.Paired, out converted)
                || converted == token)
                return Unknown(token);

            double originalScore = activeModel.Score(token);
            double convertedScore = pairedModel.Score(converted);
            double margin = convertedScore - originalScore;

            double minimumMargin;
            if (!MinimumMargins.TryGetValue(pair.DirectionName(), out minimumMargin))
                return Unknown(token, margin);
            if (pairedModel.IsKnown(converted) && margin >= minimumMargin)
            {
                double confidence = 1.0 / (1.0 + Math.Exp(-4.0 * (margin - minimumMargin)));
                return new CandidateAssessment(pair.DirectionName(), converted, margin, confidence);
            }
            return Unknown(token, margin);
        }

        private static CandidateAssessment Unknown(string token) { return Unknown(token, 0.0); }

        private static CandidateAssessment Unknown(string token, double margin)
        {
            return new CandidateAssessment("", token ?? String.Empty, margin, 0.0);
        }

        private sealed class LanguageModel
        {
            private readonly Dictionary<string, long> words;
            private readonly Dictionary<string, int>[] ngrams;
            private readonly long[] ngramTotals;
            private readonly long totalWords;
            private readonly int vocabularySize;
            private readonly int alphabetSize;

            private LanguageModel(Dictionary<string, long> wordCounts, Dictionary<string, int>[] tables,
                long[] totals, long wordTotal, int alphabetCount)
            {
                words = wordCounts; ngrams = tables; ngramTotals = totals;
                totalWords = wordTotal; vocabularySize = wordCounts.Count; alphabetSize = alphabetCount;
            }

            public static LanguageModel Load(string path, string language)
            {
                if (!File.Exists(path)) throw new FileNotFoundException("Bundled language data is missing.", path);
                Dictionary<string, long> wordCounts = new Dictionary<string, long>(StringComparer.Ordinal);
                Dictionary<string, int>[] tables = new Dictionary<string, int>[5];
                long[] totals = new long[5];
                for (int n = 2; n <= 4; n++) tables[n] = new Dictionary<string, int>(StringComparer.Ordinal);
                long wordTotal = 0;
                HashSet<char> alphabet = new HashSet<char>();

                using (StreamReader reader = new StreamReader(path, Encoding.UTF8, true))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        int split = line.LastIndexOf(' ');
                        if (split <= 0) continue;
                        string word = line.Substring(0, split).Trim().ToLowerInvariant();
                        long frequency;
                        if (word.Length == 0 || !Int64.TryParse(line.Substring(split + 1).Trim(), NumberStyles.Integer,
                            CultureInfo.InvariantCulture, out frequency) || frequency <= 0 || !AllModelLetters(word, language))
                            continue;
                        if (wordCounts.Count >= MaximumModelWords) break;
                        wordCounts[word] = frequency;
                        wordTotal += frequency;
                        foreach (char c in word) alphabet.Add(c);
                        string padded = "^" + word + "$";
                        int weight = Math.Max(1, (int)Math.Round(Math.Log10(frequency + 1.0) * 100.0));
                        for (int n = 2; n <= 4; n++)
                            for (int i = 0; i + n <= padded.Length; i++)
                            {
                                string gram = padded.Substring(i, n);
                                int old;
                                tables[n][gram] = tables[n].TryGetValue(gram, out old) ? old + weight : weight;
                                totals[n] += weight;
                            }
                    }
                }
                if (wordCounts.Count < 1000) throw new InvalidDataException("Language frequency file contains too few usable entries: " + path);
                return new LanguageModel(wordCounts, tables, totals, wordTotal, alphabet.Count + 2);
            }

            // Per-language letter set (task 3.1): ASCII letters for English,
            // Cyrillic for Russian, Latin letters with accents, oe, and ae for
            // French, German, Spanish, and Italian use the Latin letter set;
            // words with punctuation or digits are dropped.
            private static bool AllModelLetters(string word, string language)
            {
                if (language == "ru")
                {
                    for (int i = 0; i < word.Length; i++)
                    {
                        char c = word[i];
                        if (c < '\u0400' || c > '\u04FF') return false;
                    }
                    return true;
                }
                if (language == "fr" || language == "de" || language == "es" || language == "it")
                {
                    for (int i = 0; i < word.Length; i++)
                        if (!Keymap.IsLetter(word[i])) return false;
                    return true;
                }
                for (int i = 0; i < word.Length; i++)
                {
                    char c = word[i];
                    if (!(c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z')) return false;
                }
                return true;
            }

            public bool IsKnown(string word) { return words.ContainsKey(word.ToLowerInvariant()); }

            public double Score(string word)
            {
                string lower = word.ToLowerInvariant();
                string padded = "^" + lower + "$";
                double sum = 0.0;
                int count = 0;
                for (int n = 2; n <= 4; n++)
                    for (int i = 0; i + n <= padded.Length; i++)
                    {
                        int frequency;
                        ngrams[n].TryGetValue(padded.Substring(i, n), out frequency);
                        sum += Math.Log((frequency + 0.25) / (ngramTotals[n] + alphabetSize * 0.25));
                        count++;
                    }
                long wordFrequency;
                double wordScore = words.TryGetValue(lower, out wordFrequency)
                    ? Math.Log((wordFrequency + 1.0) / (totalWords + vocabularySize)) / Math.Max(1, lower.Length)
                    : -1.4;
                return (count == 0 ? -20.0 : sum / count) + 0.35 * wordScore;
            }
        }
    }
}
