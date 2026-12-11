using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class GrassFlowersTests
    {
        // LOOK_FLOWERS: the clump mesh has 3 stems with petals and centres marked by vertex alpha; on the
        // painted ground, flowers grow (some within the drawn ring, under the cap), every clump stands in a
        // meadow patch and off the paths.
        [AddonSelfTest]
        static IEnumerator FlowersTest(List<string> results)
        {
            var D = LookDirector.Instance != null ? LookDirector.Instance.Data : Data.LookProfile.LoadOrDefault();
            var mesh = GrassField.BuildFlowerClump(D.FlowerPetalRadius);
            int petals = 0, centres = 0, stems = 0;
            foreach (var c in mesh.colors) { if (c.a >= 0.9f) petals++; else if (c.a > 0.6f) centres++; else stems++; }
            Object.Destroy(mesh);
            bool meshOk = petals == 3 * 16 && centres == 3 * 4 && stems == 3 * 6;
            if (!D.FlowersEnabled || !D.GrassEnabled) { results.Add($"LOOK_FLOWERS off in profile mesh={meshOk} {(meshOk ? "PASS" : "FAIL")}"); yield break; }
            var g = GrassField.Instance;
            if (g == null) { results.Add("LOOK_FLOWERS no GrassField FAIL"); yield break; }
            float t0 = Time.realtimeSinceStartup;
            while (g.CachedFlowers == 0 && Time.realtimeSinceStartup - t0 < 3f) yield return null;
            if (!g.HasGround) { results.Add($"LOOK_FLOWERS no Morion/Ground (skipped) mesh={meshOk} {(meshOk ? "PASS" : "FAIL")}"); yield break; }
            yield return null;
            int total = 0, offMeadow = 0, onPath = 0;
            float keep = g.PathKeepOut - 0.01f;
            foreach (var p in g.AllFlowers())
            {
                total++;
                if (!GrassField.InMeadow(p.x, p.z, D)) offMeadow++;
                if (g.PathDistance(p) < keep) onPath++;
            }
            bool ok = meshOk && total > 0 && g.DrawnFlowers > 0 && g.DrawnFlowers <= D.FlowerMax && offMeadow == 0 && onPath == 0;
            results.Add($"LOOK_FLOWERS cached={total} drawn={g.DrawnFlowers} offMeadow={offMeadow} onPath={onPath} mesh={meshOk}(petal {petals}/centre {centres}/stem {stems}) {(ok ? "PASS" : "FAIL")}");
        }
    }
}
