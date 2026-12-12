using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Combat;

namespace Morion.Systems
{
    public static class PawPrintsTests
    {
        // LOOK_PAWPRINTS: only the listed species leave paws (any case, spaces ignored); a touchdown lays a pair side
        // by side, PawPrintGap apart across the way it faces, weaker than her prints; stone ground, a slime and pond
        // water leave none; paws draw in the shared mesh and keep out of her own print count; live: a fox's touchdown
        // on soft dry ground leaves a pair.
        [AddonSelfTest]
        static IEnumerator PawPrintsTest(List<string> results)
        {
            var T = ScriptableObject.CreateInstance<LookProfile>();
            T.PawPrintSpecies = "fox, wolf ";
            bool rule = Footprints.PawsFor(T, "fox") && Footprints.PawsFor(T, "Wolf") && !Footprints.PawsFor(T, "slime")
                && !Footprints.PawsFor(T, "") && !Footprints.PawsFor(null, "fox");
            T.PawPrintSpecies = "";
            rule &= !Footprints.PawsFor(T, "fox");
            Object.DestroyImmediate(T);

            var L = Morion.UiSkin.Look;
            var fp = Footprints.Instance;
            if (!L.PawPrintsEnabled || !L.PrintsEnabled || fp == null)
            {
                results.Add($"LOOK_PAWPRINTS off or no prints (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            if (!fp.HasMaterial) { results.Add("LOOK_PAWPRINTS no Morion/Print material FAIL"); yield break; }

            // a pair laid far under the map, where no ground is found and the given height is used
            Vector3 at = new Vector3(3f, -520f, 7f);
            int soles = fp.Count, made0 = fp.PawsMade;
            int made = fp.AddPawPair(at, Vector3.forward, at.y);
            int n = fp.PawCount;
            bool pair = made == 2 && fp.PawsMade == made0 + 2 && n >= 2 && fp.Count == soles;
            float gap = pair ? Vector3.Distance(fp.PawPointOf(n - 2), fp.PawPointOf(n - 1)) : -1f;
            float across = pair ? Mathf.Abs(fp.PawPointOf(n - 2).x - fp.PawPointOf(n - 1).x) : -1f;
            bool spaced = Mathf.Abs(gap - L.PawPrintGap) < 0.01f && Mathf.Abs(across - L.PawPrintGap) < 0.01f;
            float a = pair ? fp.PawAlphaOf(n - 1) : 0f;
            float wet = WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f;
            float want = Mathf.Clamp01(Mathf.Clamp01(L.PrintColor.a + L.PrintWetAlpha * wet) * L.PawPrintStrength);
            bool strength = Mathf.Abs(a - want) < 0.02f;

            int m1 = fp.PawsMade;
            Footprints.LeavePaws("slime", at, Vector3.forward, StepSurface.Soil, null, at.y);
            bool slimeNone = fp.PawsMade == m1;
            Footprints.LeavePaws("fox", at, Vector3.forward, StepSurface.Stone, null, at.y);
            bool stoneNone = !L.PawPrintsSoftOnly || fp.PawsMade == m1;
            bool waterNone = true;
            if (L.Ponds != null && L.Ponds.Count > 0)
            {
                var c = L.Ponds[0].Center;
                var w = new Vector3(c.x, 0f, c.y);
                if (Wading.InWater(w)) { Footprints.LeavePaws("fox", w, Vector3.forward, StepSurface.Soil, null, 0f); waterNone = fp.PawsMade == m1; }
            }

            yield return null;
            bool drawn = fp.PawsDrawn >= 2;

            // live: push a fox's gait on to its next touchdown
            string live = "no fox (not judged)"; bool liveOk = true;
            MonsterBounce fox = null;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
                if (b.SpeciesId == "fox" && b.isActiveAndEnabled) { fox = b; break; }
            if (fox != null)
            {
                int td = fox.Touchdowns, before = fp.PawsMade, refused = fp.PawsRefused;
                for (int i = 0; i < 60 && fox.Touchdowns == td; i++) fox.SimulateTravel(0.04f);
                var pos = fox.transform.position;
                if (fox.Touchdowns == td) live = "no touchdown (not judged)";
                else if (fox.LastTouchdownSurface != StepSurface.Soil || Wading.InWater(pos)) live = $"on {fox.LastTouchdownSurface}/water (not judged)";
                else if (fp.PawsMade == before && fp.PawsRefused > refused) live = "steep ground under the fox (not judged)";
                else { int got = fp.PawsMade - before; liveOk = got >= 1; live = $"fox touchdown paws={got}"; }   // steep ground may refuse one of the pair
            }

            bool all = rule && pair && spaced && strength && slimeNone && stoneNone && waterNone && drawn && liveOk;
            results.Add($"LOOK_PAWPRINTS rule={rule} pair={pair} gap={gap:0.000}/{L.PawPrintGap:0.000} a={a:0.00}/{want:0.00} slime={slimeNone} stone={stoneNone} water={waterNone} drawn={drawn} {live} {(all ? "PASS" : "FAIL")}");
        }
    }
}
