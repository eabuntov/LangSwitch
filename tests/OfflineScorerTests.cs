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
    }

    private static int Main()
    {
        OfflineScorer scorer = new OfflineScorer("data/en/en_50k.txt", "data/ru/ru_50k.txt");
        List<Example> cases = new List<Example>();
        foreach (string line in File.ReadAllLines("tests/data/scorer-cases.tsv"))
        {
            string[] columns = line.Split('\t');
            if (columns.Length != 3) throw new InvalidDataException("Malformed labeled scorer row: " + line);
            cases.Add(new Example(columns[0], columns[1] == "-" ? null : columns[1], columns[2]));
        }
        int correct = 0;
        for (int i = 0; i < cases.Count; i++)
        {
            CandidateAssessment result = scorer.Assess(cases[i].Input);
            bool pass = result.Direction != CorrectionDirection.None
                ? String.Equals(result.Candidate, cases[i].Expected, StringComparison.Ordinal)
                : cases[i].Expected == null;
            if (pass) correct++;
            Console.WriteLine((pass ? "PASS " : "FAIL ") + cases[i].Category + ": " + cases[i].Input + " => "
                + result.Candidate + " direction=" + result.Direction + " margin=" + result.Margin.ToString("F3")
                + " expected=" + (cases[i].Expected ?? "unknown"));
        }

        for (int i = 0; i < 100; i++) scorer.Assess("ghbdtn");
        long[] samples = new long[1000];
        for (int i = 0; i < samples.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            scorer.Assess(i % 2 == 0 ? "ghbdtn" : "руддщ");
            samples[i] = Stopwatch.GetTimestamp() - start;
        }
        Array.Sort(samples);
        double p95 = samples[(int)(samples.Length * 0.95)] * 1000.0 / Stopwatch.Frequency;
        long workingSetMb = Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024);
        Console.WriteLine("Labeled cases: " + correct + "/" + cases.Count + "; p95 scoring: " + p95.ToString("F3")
            + " ms; test-process working set: " + workingSetMb + " MiB.");
        return correct == cases.Count ? 0 : 1;
    }
}
