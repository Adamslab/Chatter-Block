using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public sealed class KeyChatterSummary
    {
        public Keys Key { get; internal set; }
        public long Count { get; internal set; }
        public double Minimum { get; internal set; }
        public double Maximum { get; internal set; }
        public double Average { get; internal set; }
        public double PerMinute { get; internal set; }
        public long[] Buckets { get; internal set; }
    }

    public sealed class ChatterMetrics
    {
        private sealed class Aggregate
        {
            internal long Count;
            internal double Minimum, Maximum, Total;
            internal readonly long[] Buckets = new long[8];
        }

        private static readonly HashSet<Keys> ValidKeys = new HashSet<Keys>(KeysHelper.GetSelectableInputs());
        private readonly Dictionary<Keys, Aggregate> keys = new Dictionary<Keys, Aggregate>();
        private readonly Stopwatch elapsed = new Stopwatch();
        public bool Enabled { get; private set; }
        public int KeyCount => keys.Count;

        public void SetEnabled(bool enabled)
        {
            Enabled = enabled;
            Clear();
        }

        public void Clear()
        {
            keys.Clear();
            elapsed.Reset();
            if (Enabled)
                elapsed.Start();
        }

        public void Record(Keys key, ulong gap)
        {
            if (!Enabled || !ValidKeys.Contains(key))
                return;
            Aggregate data;
            if (!keys.TryGetValue(key, out data))
                keys.Add(key, data = new Aggregate());
            if (data.Count == long.MaxValue)
                return;
            // Round before aggregation; exact event timing and ordering never enter statistics.
            double rounded = Math.Round(gap / 10.0, MidpointRounding.AwayFromZero) * 10;
            data.Count++;
            data.Minimum = data.Count == 1 ? rounded : Math.Min(data.Minimum, rounded);
            data.Maximum = Math.Max(data.Maximum, rounded);
            data.Total += rounded;
            data.Buckets[(int)Math.Min(7, rounded / 25)]++;
        }

        public KeyChatterSummary[] GetSummaries()
        {
            double minutes = Math.Max(1.0 / 60, elapsed.Elapsed.TotalMinutes);
            return keys.OrderBy(p => p.Key.Stringify(), StringComparer.OrdinalIgnoreCase).Select(p => new KeyChatterSummary { Key = p.Key, Count = p.Value.Count, Minimum = p.Value.Minimum, Maximum = p.Value.Maximum, Average = Math.Round(p.Value.Total / p.Value.Count / 10, MidpointRounding.AwayFromZero) * 10, PerMinute = Math.Round(p.Value.Count / minutes, 1), Buckets = (long[])p.Value.Buckets.Clone() }).ToArray();
        }
    }
}
