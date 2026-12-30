using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TrapWeights.Core
{
    /// <summary>Per-trap weight overrides. A trap without an entry uses the game's (vanilla) weight.</summary>
    public sealed class WeightStore
    {
        public const int Max = 9999;

        private readonly SortedDictionary<string, int> _weights = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public int Effective(string id, int vanilla) => _weights.TryGetValue(id, out var w) ? w : vanilla;

        public bool IsOverridden(string id, int vanilla) => Effective(id, vanilla) != vanilla;

        public bool HasEntry(string id) => _weights.ContainsKey(id);

        public void Increase(string id, int vanilla)
        {
            var w = Effective(id, vanilla);
            var next = w + Step(w);
            // Stop on the game's weight instead of stepping past it.
            Set(id, w < vanilla && next > vanilla ? vanilla : next, vanilla);
        }

        public void Decrease(string id, int vanilla)
        {
            var w = Effective(id, vanilla);
            // The step of the weight below, so that "-" undoes "+" where the step size changes.
            var next = w - Step(w - 1);
            Set(id, w > vanilla && next < vanilla ? vanilla : next, vanilla);
        }

        /// <summary>Stores a weight, clamped to 0..<see cref="Max"/>. The game's own weight is not stored.</summary>
        public void Set(string id, int weight, int vanilla)
        {
            weight = Math.Max(0, Math.Min(Max, weight));
            if (weight == vanilla) _weights.Remove(id);
            else _weights[id] = weight;
        }

        public void Reset(string id) => _weights.Remove(id);

        public void ResetAll() => _weights.Clear();

        /// <summary>"id=weight" pairs joined by ';', sorted by id.</summary>
        public string Serialize() => string.Join(";", _weights.Select(p => p.Key + "=" + p.Value.ToString(CultureInfo.InvariantCulture)));

        /// <summary>Reads <see cref="Serialize"/> output. Bad entries are returned in <paramref name="skipped"/>; the last duplicate wins.</summary>
        public static WeightStore Parse(string text, out List<string> skipped)
        {
            var store = new WeightStore();
            skipped = new List<string>();
            foreach (var raw in (text ?? "").Split(';'))
            {
                var entry = raw.Trim();
                if (entry.Length == 0) continue;

                var eq = entry.IndexOf('=');
                var id = eq < 0 ? "" : entry.Substring(0, eq).Trim();
                if (id.Length > 0
                    && int.TryParse(entry.Substring(eq + 1).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var w)
                    && w <= Max)
                    store._weights[id] = w;
                else
                    skipped.Add(entry);
            }
            return store;
        }

        private static int Step(int weight) => weight < 20 ? 1 : weight < 50 ? 5 : weight < 200 ? 10 : weight < 1000 ? 50 : 100;
    }
}
