using System.Collections.Generic;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    internal sealed class CalibrationSession
    {
        internal const int SampleLimit = 128;
        internal sealed class KeyState
        {
            internal readonly List<CalibrationSample> Samples = new List<CalibrationSample>();
            internal bool Down;
            internal int Revision, AnalyzedRevision;
            internal double Origin;
            internal CalibrationStatistics Statistics = new CalibrationStatistics();
            internal uint? AppliedThreshold;
        }

        private static readonly HashSet<Keys> KeyboardKeys = new HashSet<Keys>(KeysHelper.GetKeyboardKeys());
        private readonly Dictionary<Keys, KeyState> inputs = new Dictionary<Keys, KeyState>();
        internal IReadOnlyDictionary<Keys, KeyState> Inputs => inputs;

        internal bool Capture(Keys key, bool down, bool injected, double now)
        {
            if (injected || !KeyboardKeys.Contains(key))
                return false;
            KeyState state;
            if (!inputs.TryGetValue(key, out state))
            {
                if (!down)
                    return true;
                inputs.Add(key, state = new KeyState { Origin = now });
            }

            if (down && !state.Down)
            {
                // Keep only a rolling per-key window; typing never creates a cross-key event history.
                if (state.Samples.Count == SampleLimit)
                    state.Samples.RemoveAt(0);
                state.Samples.Add(new CalibrationSample { Press = now - state.Origin, Release = -1 });
                state.Down = true;
                state.Revision++;
            }
            else if (!down && state.Down)
            {
                state.Samples[state.Samples.Count - 1].Release = now - state.Origin;
                state.Down = false;
                state.Revision++;
            }

            return true;
        }

        internal CalibrationResult Analyze(Keys key, bool fromRelease)
        {
            var state = inputs[key];
            if (state.Revision == state.AnalyzedRevision)
                return null;
            state.Statistics = CalibrationAnalyzer.GetStatistics(state.Samples);
            if (state.Down)
                return null;
            state.AnalyzedRevision = state.Revision;
            var result = CalibrationAnalyzer.Analyze(state.Samples, fromRelease);
            state.Statistics = result;
            // Two separate bursts reduce the chance of learning a single deliberate double tap.
            return result.Success && result.ChatterBursts >= 2 && result.Threshold > 0 && (!state.AppliedThreshold.HasValue || result.Threshold > state.AppliedThreshold.Value) ? result : null;
        }

        internal void MarkApplied(Keys key, uint threshold)
        {
            var state = inputs[key];
            state.AppliedThreshold = threshold;
            state.Samples.Clear();
            state.Revision = state.AnalyzedRevision = 0;
        }

        internal void Clear()
        {
            foreach (var state in inputs.Values)
            {
                state.Samples.Clear();
                state.Down = false;
            }

            inputs.Clear();
        }
    }
}
