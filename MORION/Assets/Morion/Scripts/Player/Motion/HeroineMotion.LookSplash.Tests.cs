using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class LookSplashTests
    {
        // HMOTION_LOOKSPLASH: a splash is lookable only after the reaction delay, for LookSplashSeconds, within
        // LookSplashRange; live: a splash 3 m in front of her becomes her look target (unless a monster or a drop
        // takes her eyes first) and she looks away once its time is up.
        [AddonSelfTest]
        static IEnumerator LookSplashTest(List<string> results)
        {
            bool rule = HeroineMotion.SplashLookable(true, 0.5f, 0.12f, 1.4f, 3f, 9f)
                && !HeroineMotion.SplashLookable(false, 0.5f, 0.12f, 1.4f, 3f, 9f)
                && !HeroineMotion.SplashLookable(true, 0.05f, 0.12f, 1.4f, 3f, 9f)
                && !HeroineMotion.SplashLookable(true, 1.6f, 0.12f, 1.4f, 3f, 9f)
                && !HeroineMotion.SplashLookable(true, 0.5f, 0.12f, 1.4f, 10f, 9f);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var pf = PondFish.Instance;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.LookEnabled || !m.Profile.LookSplashEnabled || pf == null || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_LOOKSPLASH no heroine/fish/look off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            m.LookIgnoreMonstersForTest = true;   // a monster nearby would otherwise take her eyes and leave this not judged
            try
            {
                float r0 = Time.realtimeSinceStartup;
                while (pf.Leaping && Time.realtimeSinceStartup - r0 < 3f) yield return null;

                Vector3 fwd = ctl.transform.forward; fwd.y = 0f; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
                Vector3 at = ctl.transform.position + fwd * Mathf.Min(3f, P.LookSplashRange * 0.5f);
                pf.SplashForTest(at);
                int ours = pf.Splashes;
                Vector3 want = at + Vector3.up * P.LookSplashLift;

                bool looked = false;
                r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < Mathf.Max(1f, P.LookScanInterval * 4f + P.LookSplashDelay + 0.5f))
                {
                    if (m.WatchingSplash && Vector3.Distance(m.SplashProbePos, want) < 0.01f) { looked = true; break; }
                    yield return null;
                }
                var other = m.LookTarget;
                bool monster = other != null && other.GetComponentInParent<MonsterAI>() != null;
                bool drop = other != null && other.GetComponentInParent<LootFx>() != null;
                bool inFront = Vector3.Dot(at - ctl.transform.position, ctl.transform.forward) > 0f;
                bool busy = pf.Splashes != ours || pf.Leaping;
                string live;
                bool liveOk = true;
                if (looked)
                {
                    // its time runs out: she lets it go
                    float g0 = Time.time; r0 = Time.realtimeSinceStartup;
                    float until = P.LookSplashDelay + P.LookSplashSeconds + P.LookScanInterval * 2f + 0.1f;
                    while (m.WatchingSplash && Time.time - g0 < until + 0.5f && Time.realtimeSinceStartup - r0 < until + 3f) yield return null;
                    bool letGo = !m.WatchingSplash;
                    if (pf.Splashes != ours) live = "looked=True (a real fish leapt after, letGo not judged)";
                    else { liveOk = letGo; live = $"looked=True letGo={letGo}"; }
                }
                else if (monster) live = "a monster had her eyes (not judged)";
                else if (drop) live = "a drop had her eyes (not judged)";
                else if (!inFront) live = "she turned away (not judged)";
                else if (busy) live = "a real fish leapt meanwhile (not judged)";
                else { liveOk = false; live = $"looked=False target={(other != null ? other.name : "none")}"; }

                bool ok = rule && liveOk;
                results.Add($"HMOTION_LOOKSPLASH rule={rule} {live} looks={m.SplashLooks} {(ok ? "PASS" : "FAIL")}");
            }
            finally { m.LookIgnoreMonstersForTest = false; }
        }
    }
}
