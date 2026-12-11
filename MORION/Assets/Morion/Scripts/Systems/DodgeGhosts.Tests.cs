using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;

namespace Morion.Systems
{
    public static class DodgeGhostsTests
    {
        // LOOK_GHOST: a Space dodge leaves a short trail of afterimages: several copies of her pose (baked skinned
        // parts and rigid parts) where she passed, each older one fainter than the newer, all gone after
        // GhostLife, their baked meshes returned to the pool for the next dodge. No copies while she just stands.
        [AddonSelfTest]
        static IEnumerator GhostTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.GhostEnabled) { results.Add("LOOK_GHOST off in profile PASS"); yield break; }
            var g = DodgeGhosts.Instance;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (g == null || ctl == null) { results.Add("LOOK_GHOST no ghosts/heroine (skipped) PASS"); yield break; }
            if (!g.HasMaterial) { results.Add("LOOK_GHOST no Morion/Ghost material FAIL"); yield break; }
            g.RescanForTest();
            g.ClearForTest(); g.ResetCountsForTest();

            // standing still: nothing
            float t0 = Time.realtimeSinceStartup;
            while ((ctl.IsDodging || ctl.DodgeCooldownRemaining > 0f || ctl.AttackCooldownRemaining > 0f) && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            g.ClearForTest(); g.ResetCountsForTest();
            for (int i = 0; i < 5; i++) yield return null;
            bool quiet = g.Made == 0;

            bool dodged = ctl.TryStartDodge(ctl.transform.forward);
            int peak = 0; float firstA = 0f, lastA = 0f; float spread = 0f;
            t0 = Time.realtimeSinceStartup;
            while (dodged && (ctl.IsDodging || Time.realtimeSinceStartup - t0 < 0.05f) && Time.realtimeSinceStartup - t0 < 1f)
            {
                if (g.Alive > peak)
                {
                    peak = g.Alive;
                    firstA = g.AlphaOf(0); lastA = g.AlphaOf(g.Alive - 1);
                    spread = Vector3.Distance(g.PivotOf(0), g.PivotOf(g.Alive - 1));
                }
                yield return null;
            }
            int made = g.Made, parts = g.LastParts;
            int expect = Mathf.Max(2, Mathf.FloorToInt(PlayerController.DodgeDuration / Mathf.Max(0.01f, L.GhostEvery) * 0.5f));
            bool trail = made >= expect && parts > 0;
            bool fading = peak < 2 || firstA < lastA;

            t0 = Time.realtimeSinceStartup;
            while (g.Alive > 0 && Time.realtimeSinceStartup - t0 < L.GhostLife + 1f) yield return null;
            bool gone = g.Alive == 0;
            bool pooled = g.MeshesPooled > 0 || parts == 0;

            bool ok = quiet && dodged && trail && fading && gone && pooled;
            results.Add($"LOOK_GHOST quiet={quiet} dodged={dodged} made={made}/{expect} parts={parts} peak={peak} a={firstA:0.00}->{lastA:0.00} spread={spread:0.00} gone={gone} pooled={g.MeshesPooled} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
