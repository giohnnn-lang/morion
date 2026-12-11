using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    public static class WadingTests
    {
        // LOOK_WADE: the village has a pond by default; on a throwaway pond a step in the water splashes (droplets,
        // a ripple ring, the splash sound) while a step on dry ground does not; the ring widens and then fades out;
        // the ring count stays within WadeMaxRings.
        [AddonSelfTest]
        static IEnumerator WadeTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.WadeEnabled || !L.WaterEnabled) { results.Add("LOOK_WADE off in profile PASS"); yield break; }
            if (Wading.Instance == null) new GameObject("Wading").AddComponent<Wading>();
            yield return null;
            var w = Wading.Instance;
            if (w == null) { results.Add("LOOK_WADE no wading system FAIL"); yield break; }

            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            int defaultPonds = D.Ponds != null ? D.Ponds.Count : 0;

            Transform hero = null;
            foreach (var c in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { hero = c.transform; break; }
            Vector3 at = hero != null ? hero.position + Vector3.right * 60f : new Vector3(60f, 0f, 0f);
            float groundY = hero != null ? hero.position.y : 0f;
            var spec = new PondSpec { Center = new Vector2(at.x, at.z), Radius = 3f, Wobble = 0f, Seed = 5 };

            bool inside, shoreDry, took, dry, grew, faded, capped, sound;
            int drops, ringsAfterStep;
            float r0, r1;
            D.Ponds.Add(spec);
            try
            {
                inside = Wading.InWater(at + Vector3.right * 1f);
                shoreDry = !Wading.InWater(at + Vector3.right * (3f - Mathf.Max(0.05f, L.WadeInset) * 0.5f)) || L.WadeInset <= 0f;
                w.ClearForTest();
                int plays = Sfx.PlayCount("wade");
                took = Wading.TakeStep(at, Sfx.Profile.StepRunSpeed + 1f, groundY);
                drops = w.LastDroplets;
                ringsAfterStep = w.ActiveRings;
                sound = Sfx.PlayCount("wade") == plays + 1 && Sfx.Peak("wade") > 0.05f && Sfx.Length("wade") > 0.1f;
                dry = !Wading.TakeStep(at + Vector3.right * 10f, 3f, groundY);
            }
            finally { D.Ponds.Remove(spec); }

            bool sparks = HitFeedback.Instance != null && HitFeedback.Instance.Sparks != null;
            bool dropsOk = !sparks || drops == L.WadeRunDroplets;
            r0 = w.RingRadius(0);
            w.AgeForTest(L.WadeRingSeconds * 0.5f);
            r1 = w.RingRadius(0);
            grew = ringsAfterStep == 1 && r1 > r0 + 0.05f;
            w.AgeForTest(L.WadeRingSeconds);
            faded = w.ActiveRings == 0;

            for (int i = 0; i < L.WadeMaxRings + 5; i++) w.AddRing(at, 1f);
            capped = w.ActiveRings == Mathf.Max(1, L.WadeMaxRings);
            w.ClearForTest();

            bool ok = defaultPonds >= 1 && inside && shoreDry && took && dropsOk && sound && dry && grew && faded && capped;
            results.Add($"LOOK_WADE ponds={defaultPonds} in={inside} shoreDry={shoreDry} splash={took} drops={drops}{(sparks ? "" : "(no sparks)")} sound={sound} dry={dry} ring {r0:F2}->{r1:F2} faded={faded} capped={capped} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
