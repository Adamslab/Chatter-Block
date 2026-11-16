using System;
using System.Collections.Generic;
using System.Linq;

namespace KeyboardChatterBlocker
{
    public sealed class CalibrationSample
    {
        public double Press;
        public double Release;
    }

    public class CalibrationStatistics
    {
        public int Presses;
        public double RawAverage, TapAverage;
        public int Taps, Repeats, ChatterBursts;
    }

    public sealed class CalibrationResult : CalibrationStatistics
    {
        public bool Success;
        public string Message;
        public uint Threshold;
    }

    public static class CalibrationAnalyzer
    {
        private static List<List<CalibrationSample>> Group(IList<CalibrationSample> samples)
        {
            var gaps = samples.Skip(1).Select((s, i) => s.Press - samples[i].Press).Where(g => g > 0).OrderBy(g => g).ToArray();
            double window = 0, best = 3;
            // Require separation between short bursts and deliberate taps, without assuming a tempo.
            for (int i = 0; i + 1 < gaps.Length; i++)
            {
                double ratio = gaps[i + 1] / gaps[i];
                if (gaps[i] <= 200 && ratio >= best)
                {
                    best = ratio;
                    window = Math.Min(300, gaps[i + 1] * 0.45);
                }
            }

            var groups = new List<List<CalibrationSample>>();
            foreach (var s in samples)
            {
                if (groups.Count == 0 || s.Press - groups.Last()[0].Press > window)
                    groups.Add(new List<CalibrationSample>());
                groups.Last().Add(s);
            }

            return groups;
        }

        private static void Populate(CalibrationStatistics r, IList<CalibrationSample> s, List<List<CalibrationSample>> g)
        {
            r.Presses = s.Count;
            r.Taps = g.Count;
            r.Repeats = s.Count - g.Count;
            r.ChatterBursts = g.Count(group => group.Count > 1);
            r.RawAverage = s.Count < 2 ? 0 : (s.Last().Press - s[0].Press) / (s.Count - 1);
            r.TapAverage = g.Count < 2 ? 0 : g.Skip(1).Select((x, i) => x[0].Press - g[i][0].Press).Average();
        }

        public static CalibrationStatistics GetStatistics(IList<CalibrationSample> samples)
        {
            var r = new CalibrationStatistics();
            Populate(r, samples, Group(samples));
            return r;
        }

        public static CalibrationResult Analyze(IList<CalibrationSample> samples, bool fromRelease)
        {
            var r = new CalibrationResult
            {
                Message = "At least five distinct taps are needed for this key."
            };
            var groups = Group(samples);
            Populate(r, samples, groups);
            if (groups.Count < 5 || samples.Any(s => s.Press < 0 || s.Release < s.Press) || samples.Skip(1).Where((s, i) => s.Press <= samples[i].Press).Any())
                return r;
            double longest = 0, shortest = double.MaxValue;
            for (int i = 0; i < groups.Count; i++)
            {
                double origin = fromRelease ? groups[i][0].Release : groups[i][0].Press;
                foreach (var s in groups[i].Skip(1))
                    longest = Math.Max(longest, s.Press - origin);
                if (i + 1 < groups.Count)
                    shortest = Math.Min(shortest, groups[i + 1][0].Press - origin);
            }

            double threshold = r.Repeats == 0 ? 0 : Math.Ceiling(longest + Math.Max(10, longest * .2));
            if (shortest <= 0 || threshold >= shortest * .5 || threshold > 350)
            {
                r.Message = "Timing is ambiguous. No setting changed; try slower, distinct taps.";
                return r;
            }

            r.Threshold = (uint)threshold;
            r.Success = true;
            r.Message = r.Repeats == 0 ? "No separated chatter bursts found. Review the suggested 0 ms setting." : "Short repeat bursts detected; a safety margin was added.";
            return r;
        }
    }
}
