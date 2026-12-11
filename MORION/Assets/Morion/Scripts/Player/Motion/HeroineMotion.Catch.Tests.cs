using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class CatchTests
    {
        // HMOTION_CATCH: only a drop that arrived at her counts (not one caught by someone else, not the first
        // frame); live: a drop dropped next to her flies in and her chest lifts on a spring, then settles.
        [AddonSelfTest]
        static IEnumerator CatchTest(List<string> results)
        {
            var me = new GameObject("CatchTestMe").transform;
            var other = new GameObject("CatchTestOther").transform;
            bool rule = HeroineMotion.CaughtOne(5, 4, me, me) && !HeroineMotion.CaughtOne(4, 4, me, me)
                && !HeroineMotion.CaughtOne(5, 4, other, me) && !HeroineMotion.CaughtOne(5, -1, me, me) && !HeroineMotion.CaughtOne(5, 4, null, me);
            Object.Destroy(me.gameObject); Object.Destroy(other.gameObject);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var cat = ItemCatalog.Load();
            var item = cat != null ? cat.Create("moonlit_blade", 80) : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.CatchEnabled || item == null || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_CATCH no heroine/catch/item or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            int c0 = m.Catches;
            var fx = LootFx.Spawn(ctl.transform.position + ctl.transform.right * 0.8f, item, ctl.transform);
            string live; bool liveOk = true;
            if (fx == null) { live = "spawn failed"; liveOk = false; }
            else
            {
                var L = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
                for (int i = 0; i < 400 && !fx.Finished; i++) fx.Step(0.02f);
                bool arrived = fx.Finished;
                float peak = 0f, r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < 0.6f) { peak = Mathf.Max(peak, Mathf.Abs(m.CatchDeg)); yield return null; }
                float t1 = Time.realtimeSinceStartup;
                while (Mathf.Abs(m.CatchDeg) > 0.2f && Time.realtimeSinceStartup - t1 < 3f) yield return null;
                int got = m.Catches - c0;
                liveOk = arrived && got >= 1 && peak > 1f && Mathf.Abs(m.CatchDeg) <= 0.2f;
                live = $"arrived={arrived} catches={got} peak={peak:0.0}deg settled={Mathf.Abs(m.CatchDeg) <= 0.2f} magnet={L.LootMagnetRadius:0.0}";
            }
            bool ok = rule && liveOk;
            results.Add($"HMOTION_CATCH rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
