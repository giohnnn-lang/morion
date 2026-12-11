using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Core;
using Morion.Systems;

namespace Morion.Combat
{
    public partial class MonsterBounce
    {
        // MMOTION_SHROOM: the mushroom asset turns details on; a hit wobbles the cap in the scene, and with
        // the asset's loose cap spring a kick swings past centre at least twice before settling within 3 s.
        [AddonSelfTest]
        static IEnumerator ShroomDetailsTest(List<string> results)
        {
            MonsterBounce m = null;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
                if (b.SpeciesId == "shroom" && b.Profile != null && (b._body == null || !b._body.IsDead)) { m = b; break; }
            if (m == null) { results.Add("MMOTION_SHROOM no live mushroom FAIL"); yield break; }
            var P = m.Profile;
            if (!P.ShroomDetails) { results.Add("MMOTION_SHROOM details off in profile FAIL"); yield break; }

            float before = m.CapRoll;
            m.OnHitShroom(1f, false);
            float live = 0f, t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.3f) { yield return null; live = Mathf.Max(live, Mathf.Abs(m.CapRoll - before)); }

            var s = new Spring(); s.Kick(P.ShroomHitKick);
            // A swing = the cap passing centre to the other side by more than 0.3 deg. Compared with the last
            // frame that was clear of centre (the frame right before a crossing is always near 0, so the old
            // check that needed it to be > 0.3 deg missed most swings: PC result swings=1).
            int crossings = 0, side = 0; float settleAt = -1f;
            for (int i = 1; i <= 240; i++)
            {
                float v = s.Step(0f, P.CapHz, P.CapDamping, 1f / 60f);
                if (Mathf.Abs(v) > 0.3f)
                {
                    int now = v > 0f ? 1 : -1;
                    if (side != 0 && now != side) crossings++;
                    side = now;
                }
                if (settleAt < 0f && i > 20 && Mathf.Abs(v) < 0.3f && Mathf.Abs(s.Velocity) < 3f) settleAt = i / 60f;
            }
            bool ok = live > 2f && crossings >= 2 && settleAt > 0f && settleAt < 3f;
            results.Add($"MMOTION_SHROOM live={live:F1}deg swings={crossings} settle={settleAt:F2}s {(ok ? "PASS" : "FAIL")}");
        }
    }
}
