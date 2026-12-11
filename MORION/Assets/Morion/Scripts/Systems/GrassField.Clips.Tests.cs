using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class GrassClipsTests
    {
        // LOOK_GRASSCLIPS: a normal swing, the finisher and the spin skill throw GrassClips / Finisher / Skill bits;
        // a spot on the grass field near the heroine counts as grass, a point far outside the drawn radius does not,
        // and Clip() there throws nothing; nor does a pond's centre. A creature
        // standing on the grass spot is looked through.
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
            // a pond inside the drawn radius is not grass
            string pond = "no pond near";
            bool pondNo = true;
            var D0 = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : L;
            if (D0.Ponds != null)
                foreach (var ps in D0.Ponds)
                {
                    if (ps == null) continue;
                    var c = new Vector3(ps.Center.x, g.Focus.y, ps.Center.y);
                    if (new Vector2(c.x - g.Focus.x, c.z - g.Focus.z).magnitude > L.GrassRadius - 1f) continue;
                    pondNo = !GrassField.OverGrass(c, null, out _) && GrassField.Clip(c, 2, null) == 0 && GrassField.ClipBursts == before;
                    pond = $"pondNo={pondNo}";
                    break;
                }

            var heroine = FindHeroine();
            bool here = GrassField.FindGrassNear(g.Focus, L.GrassRadius - 1f, heroine, out var spot, out var ground);
            string where = here ? $"spot {Vector3.Distance(spot, g.Focus):F1}m from her, ground y={ground.y:F2}" : "no grass found near her (not judged)";
            bool thrown = true; int got = -1, aliveAdded = -1;
            if (here)
            {
                // a creature standing on the spot (as when the swing lands on one) must not hide the grass
                var probe = new GameObject("GrassClipProbe");
                probe.transform.position = ground;
                var cap = probe.AddComponent<CapsuleCollider>();
                cap.radius = 0.4f; cap.height = 1f; cap.center = Vector3.up * 0.5f;
                probe.AddComponent<Morion.Combat.Combatant>();
                Physics.SyncTransforms();
                int alive0 = g.ClipParticlesAlive;
                got = GrassField.Clip(spot, 2, heroine);
                yield return null;
                aliveAdded = g.ClipParticlesAlive - alive0;
                Object.Destroy(probe);
                thrown = got == L.GrassClipsFinisher && GrassField.ClipBursts == before + 1 && GrassField.LastClipCount == got && aliveAdded > 0;
            }
            bool ok = counts && farNo && pondNo && thrown;
            results.Add($"LOOK_GRASSCLIPS counts={counts} farNo={farNo} {pond} {where} thrown={got} bits+={aliveAdded} {(ok ? "PASS" : "FAIL")}");
        }

        static Transform FindHeroine()
        {
            foreach (var c in Object.FindObjectsByType<Morion.Combat.Combatant>(FindObjectsSortMode.None))
                if (c.IsPlayer) return c.transform;
            return null;
        }
    }
}
