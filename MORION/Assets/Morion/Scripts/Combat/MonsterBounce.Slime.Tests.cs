using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Core;
using Morion.Systems;

namespace Morion.Combat
{
    public partial class MonsterBounce
    {
        // MMOTION_SLIME: the slime asset turns jelly on and its jelly runs in the scene; with the profile's
        // spring, a hit squashes the body (> 4%), overshoots the other way (the wobble) and settles within 2 s.
        [AddonSelfTest]
        static IEnumerator SlimeJellyTest(List<string> results)
        {
            MonsterBounce s = null;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
                if (b.SpeciesId == "slime" && b.Profile != null && (b._body == null || !b._body.IsDead)) { s = b; break; }
            if (s == null) { results.Add("MMOTION_SLIME no live slime FAIL"); yield break; }
            var P = s.Profile;
            if (!P.SlimeJelly) { results.Add("MMOTION_SLIME jelly off in profile FAIL"); yield break; }

            // Live: a hit moves the jelly spring.
            float before = s.JellyValue;
            s.OnHitSlime(1f, false);
            float live = 0f;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.25f) { yield return null; live = Mathf.Max(live, Mathf.Abs(s.JellyValue - before)); }

            // Tuning: the same kick on the profile's spring, stepped at 60 fps.
            var j = new Spring(); j.Kick(-P.HitJellyKick);
            float min = 0f, max = 0f, settleAt = -1f;
            for (int i = 0; i < 180; i++)
            {
                float v = j.Step(0f, P.JellyHz, P.JellyDamping, 1f / 60f);
                min = Mathf.Min(min, v); max = Mathf.Max(max, v);
                if (settleAt < 0f && i > 10 && Mathf.Abs(v) < 0.005f && Mathf.Abs(j.Velocity) < 0.05f) settleAt = i / 60f;
            }
            bool ok = live > 0.01f && min < -0.04f && max > 0.005f && settleAt > 0f && settleAt < 2f;
            results.Add($"MMOTION_SLIME live={live:F3} squash={min:F3} overshoot={max:F3} settle={settleAt:F2}s {(ok ? "PASS" : "FAIL")}");
        }
    }
}
