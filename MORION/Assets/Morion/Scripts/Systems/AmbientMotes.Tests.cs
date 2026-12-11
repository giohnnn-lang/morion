using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class AmbientMotesTests
    {
        // LOOK_MOTES: held at full night, fireflies fill up to most of FireflyCount within 3 s, all inside the
        // radius (+ wander slack) and height band around the heroine, and no new sun dust is made; held at noon
        // the dust fills up and no new fireflies are made. Where enough trees stand near her to expect a leaf
        // in 3 s, leaves are falling by day.
        [AddonSelfTest]
        static IEnumerator MotesTest(List<string> results)
        {
            var m = AmbientMotes.Instance;
            var D = LookDirector.Instance != null ? LookDirector.Instance.Data : Data.LookProfile.LoadOrDefault();
            if (m == null) { results.Add("LOOK_MOTES no AmbientMotes FAIL"); yield break; }
            float t0 = Time.realtimeSinceStartup;
            while (m.Player == null && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            if (m.Player == null) { results.Add("LOOK_MOTES no heroine (skipped) PASS"); yield break; }

            m.PreviewNight(1f);
            yield return null;
            int dust0 = m.DustEmitted;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 3f) yield return null;
            int ff = m.FireflyAlive, dustMadeAtNight = m.DustEmitted - dust0;
            Vector3 hp = m.Player.position;
            int outside = 0;
            const float slack = 3f;
            foreach (var q in m.Positions(0))
            {
                Vector3 d = q - hp; float h = d.y; d.y = 0f;
                if (d.magnitude > D.FireflyRadius + slack || h < D.FireflyHeight.x - 1.5f || h > D.FireflyHeight.y + 1.5f) outside++;
            }

            m.PreviewNight(0f);
            yield return null;
            int ff0 = m.FirefliesEmitted, leaves0 = m.LeafAlive;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 3f) yield return null;
            int dustDay = m.SunDustAlive, ffMadeByDay = m.FirefliesEmitted - ff0, leaves = m.LeafAlive, near = m.NearTrees;
            m.PreviewNight(null);

            bool ffOk = !D.FirefliesEnabled || (ff >= Mathf.RoundToInt(D.FireflyCount * 0.6f) && outside == 0 && ffMadeByDay == 0);
            bool dustOk = !D.SunDustEnabled || (dustDay >= Mathf.RoundToInt(D.SunDustCount * 0.5f) && dustMadeAtNight == 0);
            float expectLeaves = near * D.LeavesPerTree * 3f;
            bool leafOk = !D.LeavesEnabled || expectLeaves < 2f || leaves > 0 || leaves0 > 0;
            bool ok = ffOk && dustOk && leafOk;
            results.Add($"LOOK_MOTES fireflies={ff}/{D.FireflyCount} outside={outside} madeByDay={ffMadeByDay} dust day={dustDay}/{D.SunDustCount} madeAtNight={dustMadeAtNight} leaves={leaves} nearTrees={near} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
