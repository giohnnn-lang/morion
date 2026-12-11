using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class ProjectileEmbersTests
    {
        // LOOK_EMBERS: a stand-in comet (core + halo) flown for half a second sheds embers at about the set rate
        // and its core flickers. Runs away from the play area; nothing is hit.
        [AddonSelfTest]
        static IEnumerator EmbersTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.ProjEmbersEnabled) { results.Add("LOOK_EMBERS off in profile PASS"); yield break; }
            if (HitFeedback.Instance == null || HitFeedback.Instance.Sparks == null) { results.Add("LOOK_EMBERS no spark system (skipped) PASS"); yield break; }
            var go = new GameObject("EmberTestComet");
            go.transform.position = new Vector3(0f, -30f, 0f);
            var core = new GameObject("Core").transform; core.SetParent(go.transform, false); core.localScale = new Vector3(0.24f, 0.24f, 0.7f);
            var halo = new GameObject("Halo").transform; halo.SetParent(go.transform, false); halo.localScale = Vector3.one * 0.4f;
            var em = go.AddComponent<ProjectileEmbers>();
            em.Tint = new Color(1f, 0.5f, 0.2f);
            yield return null;
            float t0 = Time.time, r0 = Time.realtimeSinceStartup;
            float lo = 9f, hi = 0f;
            while (Time.realtimeSinceStartup - r0 < 0.5f)
            {
                go.transform.position += Vector3.right * 18f * Time.deltaTime;
                yield return null;
                lo = Mathf.Min(lo, em.CoreScaleNow); hi = Mathf.Max(hi, em.CoreScaleNow);
            }
            float flown = Time.time - t0;
            int emitted = em.Emitted;
            Object.Destroy(go);
            float want = L.ProjEmberRate * flown;
            bool rate = emitted >= want * 0.6f && emitted <= want * 1.4f + 2f;
            bool flicker = hi - lo > L.ProjFlicker * 0.2f || L.ProjFlicker <= 0.001f;
            bool ok = rate && flicker;
            results.Add($"LOOK_EMBERS emitted={emitted} (want ~{want:0} over {flown:0.00}s) flicker={lo:0.00}..{hi:0.00} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
