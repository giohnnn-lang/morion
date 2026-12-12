using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Combat;

namespace Morion.Systems
{
    public static class SlimeTrailTests
    {
        // LOOK_SLIMETRAIL: only the listed species leave wet patches; a patch's turn is fixed by where it lies; a
        // patch is SlimeTrailSize across for a plain creature, twice that for one twice the size, capped at
        // SlimeTrailMaxScale, and lighter than her prints by SlimeTrailStrength; a fox and pond water leave none;
        // patches draw in the shared mesh and keep out of her print count; live: a slime's touchdown leaves one.
        [AddonSelfTest]
        static IEnumerator SlimeTrailTest(List<string> results)
        {
            var T = ScriptableObject.CreateInstance<LookProfile>();
            T.SlimeTrailSpecies = " slime,slime_king";
            bool rule = Footprints.SmearsFor(T, "slime") && Footprints.SmearsFor(T, "SLIME_KING") && !Footprints.SmearsFor(T, "fox")
                && !Footprints.SmearsFor(T, "") && !Footprints.SmearsFor(null, "slime");
            Object.DestroyImmediate(T);
            Vector3 q = new Vector3(1.3f, 0f, -4.7f);
            float turn = Footprints.SmearTurn(q);
            rule &= turn >= 0f && turn < 360f && Footprints.SmearTurn(q) == turn && Footprints.SmearTurn(q + Vector3.right) != turn;

            var L = Morion.UiSkin.Look;
            var fp = Footprints.Instance;
            if (!L.SlimeTrailEnabled || !L.PrintsEnabled || fp == null)
            {
                results.Add($"LOOK_SLIMETRAIL off or no prints (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            if (!fp.HasMaterial) { results.Add("LOOK_SLIMETRAIL no Morion/Print material FAIL"); yield break; }

            // patches laid far under the map, where no ground is found and the given height is used
            Vector3 at = new Vector3(-6f, -540f, 2f);
            int soles = fp.Count, m0 = fp.SmearsMade;
            bool laid1 = fp.AddSmear(at, 1f, at.y);
            float w1 = fp.SmearWidthOf(fp.SmearCount - 1), a1 = fp.SmearAlphaOf(fp.SmearCount - 1);
            fp.AddSmear(at + Vector3.right, 2f, at.y);
            float w2 = fp.SmearWidthOf(fp.SmearCount - 1);
            fp.AddSmear(at + Vector3.left, 100f, at.y);
            float wMax = fp.SmearWidthOf(fp.SmearCount - 1);
            bool laid = laid1 && fp.SmearsMade == m0 + 3 && fp.Count == soles;
            bool sized = Mathf.Abs(w1 - L.SlimeTrailSize.x) < 0.005f && Mathf.Abs(w2 - 2f * L.SlimeTrailSize.x) < 0.01f
                && Mathf.Abs(wMax - L.SlimeTrailMaxScale * L.SlimeTrailSize.x) < 0.01f;
            float wet = WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f;
            float want = Mathf.Clamp01(Mathf.Clamp01(L.PrintColor.a + L.PrintWetAlpha * wet) * L.SlimeTrailStrength);
            bool strength = Mathf.Abs(a1 - want) < 0.02f;

            int m1 = fp.SmearsMade;
            Footprints.LeaveSmear("fox", at, 1f, null, at.y);
            bool foxNone = fp.SmearsMade == m1;
            bool waterNone = true;
            if (L.Ponds != null && L.Ponds.Count > 0)
            {
                var c = L.Ponds[0].Center;
                var w = new Vector3(c.x, 0f, c.y);
                if (Wading.InWater(w)) { Footprints.LeaveSmear("slime", w, 1f, null, 0f); waterNone = fp.SmearsMade == m1; }
            }

            yield return null;
            bool drawn = fp.SmearsDrawn >= 3;

            // live: push a slime's gait on to its next touchdown
            string live = "no slime (not judged)"; bool liveOk = true;
            MonsterBounce slime = null;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
                if (b.SpeciesId == "slime" && b.isActiveAndEnabled) { slime = b; break; }
            if (slime != null)
            {
                int td = slime.Touchdowns, before = fp.SmearsMade, refused = fp.SmearsRefused;
                for (int i = 0; i < 60 && slime.Touchdowns == td; i++) slime.SimulateTravel(0.04f);
                int got = fp.SmearsMade - before;
                if (slime.Touchdowns == td) live = "no touchdown (not judged)";
                else if (Wading.InWater(slime.transform.position)) live = "in water (not judged)";
                else if (got == 0 && fp.SmearsRefused > refused) live = "steep ground under the slime (not judged)";
                else { liveOk = got >= 1; live = $"slime touchdown patches={got}"; }
            }

            bool all = rule && laid && sized && strength && foxNone && waterNone && drawn && liveOk;
            results.Add($"LOOK_SLIMETRAIL rule={rule} laid={laid} width {w1:0.00}/{w2:0.00}/{wMax:0.00} a={a1:0.00}/{want:0.00} fox={foxNone} water={waterNone} drawn={drawn} {live} {(all ? "PASS" : "FAIL")}");
        }
    }
}
