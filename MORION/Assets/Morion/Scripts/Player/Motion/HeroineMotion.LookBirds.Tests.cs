using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class LookBirdsTests
    {
        // HMOTION_LOOKBIRDS: a flock that burst up is lookable only after the reaction delay, for LookBirdsSeconds,
        // within LookBirdsRange; live: a test flock 4 m in front of her bursts up away from her and becomes her look
        // target (unless a drop takes her eyes first), the look follows the rising flock, and she lets it go once
        // its time is up.
        [AddonSelfTest]
        static IEnumerator LookBirdsTest(List<string> results)
        {
            bool rule = HeroineMotion.BirdsLookable(true, 0.5f, 0.15f, 1.6f, 4f, 12f)
                && !HeroineMotion.BirdsLookable(false, 0.5f, 0.15f, 1.6f, 4f, 12f)
                && !HeroineMotion.BirdsLookable(true, 0.05f, 0.15f, 1.6f, 4f, 12f)
                && !HeroineMotion.BirdsLookable(true, 1.9f, 0.15f, 1.6f, 4f, 12f)
                && !HeroineMotion.BirdsLookable(true, 0.5f, 0.15f, 1.6f, 13f, 12f);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var gb = GroundBirds.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.LookEnabled || !m.Profile.LookBirdsEnabled || gb == null || !D.GroundBirdsEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_LOOKBIRDS no heroine/birds/look off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            m.LookIgnoreMonstersForTest = true;   // a monster nearby would otherwise take her eyes
            gb.IgnoreNightForTest = true;
            string live; bool liveOk = true;
            try
            {
                Vector3 her = ctl.transform.position;
                gb.ThreatForTest = her + new Vector3(0f, -500f, 0f);   // the test flock only flies off when told
                Vector3 fwd = ctl.transform.forward; fwd.y = 0f; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
                Vector3 spot = her + fwd * Mathf.Min(4f, P.LookBirdsRange * 0.4f);
                var f = gb.SpawnFlockForTest(spot, false);
                yield return null;
                gb.Alarm(spot - fwd * 0.6f, 3f);   // trouble on her side: they fly off away from her
                bool scattered = f.Fled && gb.LastScattered == f;

                bool looked = false, followed = false;
                float r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < Mathf.Max(1.5f, P.LookScanInterval * 4f + P.LookBirdsDelay + 0.5f))
                {
                    if (m.WatchingBirds)
                    {
                        looked = true;
                        Vector3 c = GroundBirds.FlockCenter(f, out bool any);
                        if (any && Vector3.Distance(m.BirdsProbePos, c + Vector3.up * P.LookBirdsLift) < 0.5f) followed = true;
                        if (followed) break;
                    }
                    yield return null;
                }
                var other = m.LookTarget;
                bool drop = other != null && other.GetComponentInParent<LootFx>() != null;
                bool busy = gb.LastScattered != f;
                if (!scattered) { liveOk = false; live = "the test flock did not fly off"; }
                else if (looked && followed)
                {
                    float g0 = Time.time; r0 = Time.realtimeSinceStartup;
                    float until = P.LookBirdsDelay + P.LookBirdsSeconds + P.LookScanInterval * 2f + 0.1f;
                    while (m.WatchingBirds && Time.time - g0 < until + 0.5f && Time.realtimeSinceStartup - r0 < until + 3f) yield return null;
                    bool letGo = !m.WatchingBirds;
                    if (gb.LastScattered != f) live = "looked=True followed=True (another flock flew off after, letGo not judged)";
                    else { liveOk = letGo; live = $"looked=True followed=True letGo={letGo}"; }
                }
                else if (drop) live = "a drop had her eyes (not judged)";
                else if (busy) live = "another flock flew off meanwhile (not judged)";
                else { liveOk = false; live = $"looked={looked} followed={followed} target={(other != null ? other.name : "none")}"; }
            }
            finally
            {
                m.LookIgnoreMonstersForTest = false;
                gb.ThreatForTest = null; gb.IgnoreNightForTest = false; gb.DropTestFlocksForTest();
            }
            bool ok = rule && liveOk;
            results.Add($"HMOTION_LOOKBIRDS rule={rule} {live} looks={m.BirdLooks} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
