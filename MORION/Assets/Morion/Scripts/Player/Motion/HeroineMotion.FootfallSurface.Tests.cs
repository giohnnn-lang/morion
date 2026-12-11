using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class HeroineFootfallSurfaceTests
    {
        // HMOTION_FOOTSURF: each ground gets its own dust colour from the profile (soil = the old colour), and hard
        // ground raises fewer puffs (share .4: walk 1 -> 0, run 2 -> 1; soil unchanged); share 1 = same as soil.
        // Prints the ground under her last planted foot.
        [AddonSelfTest]
        static IEnumerator FootSurfaceTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<Data.HeroineMotionProfile>();
            var why = new List<string>();
            if (HeroineMotion.DustColorFor(StepSurface.Soil, P) != P.FootfallDustColor) why.Add("soil colour");
            if (HeroineMotion.DustColorFor(StepSurface.Stone, P) != P.FootfallStoneDustColor) why.Add("stone colour");
            if (HeroineMotion.DustColorFor(StepSurface.Wood, P) != P.FootfallWoodDustColor) why.Add("wood colour");
            void N(int count, StepSurface s, float share, int want) { int got = HeroineMotion.PuffsFor(count, s, share); if (got != want) why.Add($"{s}{count}@{share}={got}"); }
            N(1, StepSurface.Soil, 0.4f, 1); N(2, StepSurface.Soil, 0.4f, 2);
            N(1, StepSurface.Stone, 0.4f, 0); N(2, StepSurface.Stone, 0.4f, 1); N(2, StepSurface.Wood, 0.4f, 1);
            N(2, StepSurface.Stone, 1f, 2); N(3, StepSurface.Wood, 0f, 0);
            Object.Destroy(P);
            yield return null;
            var hm = Object.FindAnyObjectByType<HeroineMotion>();
            string last = hm != null ? hm.LastPlantSurface.ToString() : "no heroine";
            bool ok = why.Count == 0;
            results.Add($"HMOTION_FOOTSURF {(ok ? "colours+puffs ok" : string.Join(",", why))} lastPlant={last} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
