using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace LangSwitch
{
    public enum CorrectionDirection { None, EnglishToRussian, RussianToEnglish }

    public sealed class CandidateAssessment
    {
        public readonly CorrectionDirection Direction;
        public readonly string Candidate;
        public readonly double Margin;
        public readonly double Confidence;

        internal CandidateAssessment(CorrectionDirection direction, string candidate, double margin, double confidence)
        {
            Direction = direction;
            Candidate = candidate;
            Margin = margin;
            Confidence = confidence;
        }
    }

    /// <summary>Deterministic word-frequency plus character 2-4-gram language scorer.</summary>
    public sealed class OfflineScorer
    {
        private const int MinimumLength = 5;
        private const double MinimumMargin = 0.48;
        // The bundled files are frequency-ranked. Keeping the most common
        // entries bounds the in-memory word and n-gram tables for the tray app.
        private const int MaximumModelWords = 12000;
        private readonly LanguageModel english;
        private readonly LanguageModel russian;

        public OfflineScorer(string englishFrequencyPath, string russianFrequencyPath)
        {
            english = LanguageModel.Load(englishFrequencyPath, Script.Latin);
            russian = LanguageModel.Load(russianFrequencyPath, Script.Cyrillic);
        }

        public CandidateAssessment Assess(string token)
        {
            if (String.IsNullOrEmpty(token) || token.Length < MinimumLength)
                return Unknown(token);

            Script script = GetScript(token);
            if (script == Script.Unknown) return Unknown(token);

            bool toRussian = script == Script.Latin;
            string converted = toRussian ? LayoutConverter.EnglishToRussianText(token) : LayoutConverter.RussianToEnglishText(token);
            if (converted == token || GetScript(converted) == Script.Unknown) return Unknown(token);

            LanguageModel source = toRussian ? english : russian;
            LanguageModel destination = toRussian ? russian : english;
            double originalScore = source.Score(token);
            double convertedScore = destination.Score(converted);
            double margin = convertedScore - originalScore;

            // Never convert a token that is well-supported as typed, even if the
            // mapped form is slightly more frequent in the other language.
            if (destination.IsKnown(converted) && margin >= MinimumMargin)
            {
                double confidence = 1.0 / (1.0 + Math.Exp(-4.0 * (margin - MinimumMargin)));
                return new CandidateAssessment(toRussian ? CorrectionDirection.EnglishToRussian : CorrectionDirection.RussianToEnglish,
                    converted, margin, confidence);
            }
            return Unknown(token, margin);
        }

        private static CandidateAssessment Unknown(string token) { return Unknown(token, 0.0); }

        private static CandidateAssessment Unknown(string token, double margin)
        {
            return new CandidateAssessment(CorrectionDirection.None, token ?? String.Empty, margin, 0.0);
        }

        private static Script GetScript(string value)
        {
            bool latin = false, cyrillic = false;
            foreach (char c in value)
            {
                if (c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z') latin = true;
                else if (c >= '\u0400' && c <= '\u04FF') cyrillic = true;
                else return Script.Unknown;
            }
            if (latin == cyrillic || (!latin && !cyrillic)) return Script.Unknown;
            return latin ? Script.Latin : Script.Cyrillic;
        }

        private enum Script { Unknown, Latin, Cyrillic }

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

            public static LanguageModel Load(string path, Script expectedScript)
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
                            CultureInfo.InvariantCulture, out frequency) || frequency <= 0 || GetScript(word) != expectedScript)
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
