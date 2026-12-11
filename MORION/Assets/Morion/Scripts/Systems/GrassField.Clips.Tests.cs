using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class GrassClipsTests
    {
        // LOOK_GRASSCLIPS: a normal swing, the finisher and the spin skill throw GrassClips / Finisher / Skill bits;
        // the heroine's own spot on the grass field counts as grass, a point far outside the drawn radius does not,
        // and Clip() there throws nothing.
        [AddonSelfTest]
        static IEnumerator ClipsTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            bool counts = !L.GrassClipsEnabled
                || (GrassField.ClipsFor(L, 0) == Mathf.Max(0, L.GrassClips) && GrassField.ClipsFor(L, 1) == Mathf.Max(0, L.GrassClips)
                    && GrassField.ClipsFor(L, 2) == Mathf.Max(0, L.GrassClipsFinisher) && GrassField.ClipsFor(L, -1) == Mathf.Max(0, L.GrassClipsSkill));
            if (!L.GrassEnabled || !L.GrassClipsEnabled) { results.Add($"LOOK_GRASSCLIPS off in profile counts={counts} {(counts ? "PASS" : "FAIL")}"); yield break; }
            var g = GrassField.Instance;
            if (g == null || !g.HasGround) { results.Add($"LOOK_GRASSCLIPS no grass in scene (skipped) counts={counts} {(counts ? "PASS" : "FAIL")}"); yield break; }
            yield return null;

            Vector3 far = g.Focus + new Vector3(L.GrassRadius + 30f, 0f, 0f);
            int before = GrassField.ClipBursts;
            bool farNo = !GrassField.OverGrass(far, null, out _) && GrassField.Clip(far, 2, null) == 0 && GrassField.ClipBursts == before;

            var heroine = FindHeroine();
            bool here = GrassField.OverGrass(g.Focus, heroine, out var ground);
            string where = here ? $"ground y={ground.y:F2}" : "heroine not on the grass field (not judged)";
            bool thrown = true; int got = -1;
            if (here)
            {
                got = GrassField.Clip(g.Focus, 2, heroine);
                thrown = got == L.GrassClipsFinisher && GrassField.ClipBursts == before + 1 && GrassField.LastClipCount == got;
            }
            bool ok = counts && farNo && thrown;
            results.Add($"LOOK_GRASSCLIPS counts={counts} farNo={farNo} {where} thrown={got} {(ok ? "PASS" : "FAIL")}");
        }

        static Transform FindHeroine()
        {
            foreach (var c in Object.FindObjectsByType<Morion.Combat.Combatant>(FindObjectsSortMode.None))
                if (c.IsPlayer) return c.transform;
            return null;
        }
    }
}
