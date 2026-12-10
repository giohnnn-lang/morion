using System;
using System.Collections.Generic;

namespace Morion.Data
{
    [Serializable]
    public struct LootEntry
    {
        public string ItemId;
        public float Chance;      // 0..1, rolled independently per entry
        public int QualityMin;
        public int QualityMax;    // inclusive
    }

    public static class LootTable
    {
        // Pure function so the self-test can verify rates with a seeded RNG.
        public static List<(string itemId, int quality)> Roll(LootEntry[] entries, Random rng)
        {
            var drops = new List<(string, int)>();
            if (entries == null) return drops;
            foreach (var e in entries)
            {
                if (string.IsNullOrEmpty(e.ItemId) || rng.NextDouble() >= e.Chance) continue;
                int lo = Math.Min(e.QualityMin, e.QualityMax), hi = Math.Max(e.QualityMin, e.QualityMax);
                drops.Add((e.ItemId, rng.Next(lo, hi + 1)));
            }
            return drops;
        }
    }
}
