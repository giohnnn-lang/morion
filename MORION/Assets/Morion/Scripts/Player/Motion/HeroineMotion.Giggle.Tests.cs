using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class GiggleTests
    {
        // HMOTION_GIGGLE: rules (due only near, in front, off guard and past the cooldown; the giggle is nothing before
        // the delay or after its length and full in the middle; the bounce is 0 at the start and full a half bounce in).
        // Live: a playful creature straight in front starts a giggle, one behind does not, and a second within the
        // cooldown does not; during it her shoulders bounce and her head tilts, and it is over by its length. Cue: a
        // creature raising its play cue reaches anyone listening (the count rises). No heroine, giggle off or time
        // paused: the live parts are reported, not judged.
        [AddonSelfTest]
        static IEnumerator GiggleTest(List<string> results)
        {
            bool rule = HeroineMotion.GiggleDue(true, 5f, 9f, 20f, 80f, 0f, 0.3f, 50f, 30f, 12f)
                        && !HeroineMotion.GiggleDue(false, 5f, 9f, 20f, 80f, 0f, 0.3f, 50f, 30f, 12f)
                        && !HeroineMotion.GiggleDue(true, 10f, 9f, 20f, 80f, 0f, 0.3f, 50f, 30f, 12f)
                        && !HeroineMotion.GiggleDue(true, 5f, 9f, 120f, 80f, 0f, 0.3f, 50f, 30f, 12f)
                        && !HeroineMotion.GiggleDue(true, 5f, 9f, 20f, 80f, 0.6f, 0.3f, 50f, 30f, 12f)
                        && !HeroineMotion.GiggleDue(true, 5f, 9f, 20f, 80f, 0f, 0.3f, 35f, 30f, 12f)
                        && Mathf.Abs(HeroineMotion.GiggleEnvelope(0.2f, 0.35f, 1.3f)) < 1e-6f
                        && Mathf.Abs(HeroineMotion.GiggleEnvelope(2f, 0.35f, 1.3f)) < 1e-6f
                        && Mathf.Abs(HeroineMotion.GiggleEnvelope(0.35f + 0.65f, 0.35f, 1.3f) - 1f) < 1e-4f
                        && Mathf.Abs(HeroineMotion.GiggleBounce(0f, 5f)) < 1e-6f
                        && Mathf.Abs(HeroineMotion.GiggleBounce(0.1f, 5f) - 1f) < 1e-4f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.GiggleEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_GIGGLE no heroine/giggle off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            bool front = false, behindNo = false, againNo = false, moved = false, over = false, cue = false;
            string cueNote = "no creature";
            try
            {
                m.GiggleClearForTest();
                behindNo = !m.GiggleAtForTest(m.GiggleBehindForTest(3f));
                front = m.GiggleAtForTest(m.GiggleFrontForTest(3f));
                againNo = !m.GiggleAtForTest(m.GiggleFrontForTest(3f));
                float len = Mathf.Max(0f, P.GiggleDelay) + Mathf.Max(0.05f, P.GiggleSeconds);
                float t = 0f, maxB = 0f, maxTilt = 0f;
                while (t < len + 0.4f && m.Giggling)
                {
                    yield return null;
                    t += Time.deltaTime;
                    maxB = Mathf.Max(maxB, m.GiggleBounceNow);
                    maxTilt = Mathf.Max(maxTilt, Mathf.Abs(m.GiggleTiltNow));
                }
                moved = maxB > P.GiggleShoulderDeg * 0.5f && maxTilt > P.GiggleHeadTiltDeg * 0.5f;
                over = !m.Giggling;

                var bodies = Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude);
                if (bodies.Length > 0)
                {
                    int before = MonsterBounce.PlayCues;
                    m.GiggleClearForTest();
                    int g0 = m.Giggles;
                    bodies[0].PlayCueForTest();
                    cue = MonsterBounce.PlayCues == before + 1;
                    cueNote = $"heard={(m.Giggles > g0)}";
                }
                else cue = true;
            }
            finally { m.GiggleClearForTest(); }
            bool ok = rule && front && behindNo && againNo && moved && over && cue;
            results.Add($"HMOTION_GIGGLE rule={rule} front={front} behindNo={behindNo} againNo={againNo} moved={moved} over={over} cue={cue} ({cueNote}) {(ok ? "PASS" : "FAIL")}");
        }
    }
}
