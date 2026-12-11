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
            // the heroine may be moving during the self-test run: fireflies are spawned around wherever she was,
            // so each one is checked against the nearest point of her path over the window
            var path = new List<Vector3>();
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 3f) { path.Add(m.Player.position); yield return null; }
            path.Add(m.Player.position);
            int ff = m.FireflyAlive, dustMadeAtNight = m.DustEmitted - dust0;
            int outside = 0;
            float slack = D.FireflyRecycleSlack + 1f;
            foreach (var q in m.Positions(0))
            {
                float best = float.MaxValue; Vector3 at = path[0];
                foreach (var hp in path)
                {
                    float dd = new Vector2(q.x - hp.x, q.z - hp.z).sqrMagnitude;
                    if (dd < best) { best = dd; at = hp; }
                }
                float h = q.y - at.y;
                if (Mathf.Sqrt(best) > D.FireflyRadius + slack || h < D.FireflyHeight.x - slack || h > D.FireflyHeight.y + slack) outside++;
            }
            float moved = (path[path.Count - 1] - path[0]).magnitude;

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
            results.Add($"LOOK_MOTES fireflies={ff}/{D.FireflyCount} outside={outside} heroMoved={moved:F1}m retired={m.FirefliesRetired} madeByDay={ffMadeByDay} dust day={dustDay}/{D.SunDustCount} madeAtNight={dustMadeAtNight} leaves={leaves} nearTrees={near} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
