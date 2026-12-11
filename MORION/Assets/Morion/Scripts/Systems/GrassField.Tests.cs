using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;

namespace Morion.Systems
{
    public static class GrassFieldTests
    {
        // LOOK_GRASS: on a scene with the painted ground, grass grows around the heroine within a second
        // (tufts drawn > 0 and within the per-frame cap), no tuft stands on a dirt path (inside the path
        // keep-out), and sampled tufts sit on the ground surface (within 3 cm) rather than floating or
        // buried under a house/rock. The tuft mesh has the planned blade count and triangle budget.
        // On a device without GPU instancing (batchmode, no graphics) "drawn" is what would be drawn.
        [AddonSelfTest]
        static IEnumerator GrassTest(List<string> results)
        {
            var look = LookDirector.Instance != null ? LookDirector.Instance.Data : Data.LookProfile.LoadOrDefault();
            var mesh = GrassField.BuildTuft(look.GrassBladesPerTuft, look.GrassBladeWidth, look.GrassTuftSpread, look.GrassBladeCurve);
            int tris = mesh.triangles.Length / 3;
            bool meshOk = tris == look.GrassBladesPerTuft * 5 && mesh.bounds.size.y > 0.7f && mesh.bounds.size.y <= 1.01f;
            Object.Destroy(mesh);
            if (!look.GrassEnabled) { results.Add($"LOOK_GRASS off in profile tris/tuft={tris} {(meshOk ? "PASS" : "FAIL")}"); yield break; }
            var g = GrassField.Instance;
            if (g == null) { results.Add("LOOK_GRASS no GrassField FAIL"); yield break; }

            { float w0 = Time.realtimeSinceStartup; while (g.DrawnTufts == 0 && Time.realtimeSinceStartup - w0 < 4f) yield return null; }
            if (!g.HasGround) { results.Add($"LOOK_GRASS no Morion/Ground in scene (skipped) tris/tuft={tris} {(meshOk ? "PASS" : "FAIL")}"); yield break; }
            {   // growth is time-budgeted per frame now: give the nearest ring real time to finish
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 2f) yield return null;
            }

            int onPath = 0, total = 0, checkedN = 0, floating = 0;
            float keep = g.PathKeepOut - 0.01f;
            var hits = new RaycastHit[8];
            foreach (var p in g.AllTufts())
            {
                total++;
                if (g.PathDistance(p) < keep) onPath++;
                if (checkedN < 40 && (total % 7) == 0)
                {
                    checkedN++;
                    int n = Physics.RaycastNonAlloc(p + Vector3.up * 2f, Vector3.down, hits, 4f, ~0, QueryTriggerInteraction.Ignore);
                    float best = float.MaxValue; Collider bestC = null; float y = 0f;
                    for (int k = 0; k < n; k++)
                    {
                        if (hits[k].collider.GetComponentInParent<Combatant>() != null) continue;
                        if (hits[k].distance < best) { best = hits[k].distance; bestC = hits[k].collider; y = hits[k].point.y; }
                    }
                    if (!g.IsGroundCollider(bestC) || Mathf.Abs(y - p.y) > 0.03f) floating++;
                }
            }
            bool ok = meshOk && g.DrawnTufts > 0 && g.DrawnTufts <= look.GrassMaxTufts && onPath == 0 && floating == 0;
            results.Add($"LOOK_GRASS instancing={g.InstancingAvailable} drawn={g.DrawnTufts} cells={g.DrawnCells}/{g.CachedCells} cached={total} onPath={onPath} offGround={floating}/{checkedN} tris/tuft={tris} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
