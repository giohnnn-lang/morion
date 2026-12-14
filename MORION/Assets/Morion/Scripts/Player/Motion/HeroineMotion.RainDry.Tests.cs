using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class RainDryTests
    {
        // HMOTION_RAINDRY: rules (due only after a real soaking once the rain counts as stopped; the twist goes both
        // ways, dies away and is 0 at both ends; a new turn every half cycle; the shrug is up early and gone by
        // halfway). Live on the heroine: a soaking with the rain then pretended stopped puts a shake in waiting; a
        // shake started by hand twists both ways near the set angle, shrugs, flings droplets at its turns and ends by
        // itself. No heroine / off / time paused: live part reported, not judged.
        [AddonSelfTest]
        static IEnumerator RainDryTest(List<string> results)
        {
            const float eps = 1e-3f;
            float early = Mathf.Abs(HeroineMotion.RainDryTwist(0.06f, 1.1f, 4.5f, 16f));
            float late = Mathf.Abs(HeroineMotion.RainDryTwist(0.06f + 4f / 4.5f, 1.1f, 4.5f, 16f));
            bool rule = HeroineMotion.RainDryDue(true, 9f, 8f, 0.1f, 0.15f)
                        && !HeroineMotion.RainDryDue(true, 5f, 8f, 0.1f, 0.15f)
                        && !HeroineMotion.RainDryDue(true, 9f, 8f, 0.4f, 0.15f)
                        && !HeroineMotion.RainDryDue(false, 9f, 8f, 0.1f, 0.15f)
                        && Mathf.Abs(HeroineMotion.RainDryTwist(0f, 1.1f, 4.5f, 16f)) < eps
                        && Mathf.Abs(HeroineMotion.RainDryTwist(1.1f, 1.1f, 4.5f, 16f)) < eps
                        && early > 10f && early <= 16f + eps && late < early * 0.4f
                        && HeroineMotion.RainDryTwist(1f / 18f, 1.1f, 4.5f, 16f) > 0f && HeroineMotion.RainDryTwist(3f / 18f, 1.1f, 4.5f, 16f) < 0f
                        && HeroineMotion.RainDryTurn(0f, 4.5f) == 0 && HeroineMotion.RainDryTurn(1f / 18f + 0.001f, 4.5f) == 1
                        && HeroineMotion.RainDryTurn(3f / 18f + 0.001f, 4.5f) == 2 && HeroineMotion.RainDryTurn(-1f, 4.5f) == -1
                        && Mathf.Abs(HeroineMotion.RainDryShrug(0.25f) - 1f) < eps && Mathf.Abs(HeroineMotion.RainDryShrug(0.6f)) < eps;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || m.Profile == null || !m.Profile.Enabled || !m.Profile.RainDryEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_RAINDRY rule={rule} live=(not judged: no heroine, off or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            bool pending = false, started = false, over = false;
            float pos = 0f, neg = 0f, shrug = 0f; int flicks = 0;
            try
            {
                m.RainDryClearForTest();
                m.RainWetOverride = 0f;
                m.RainDrySoakForTest(P.RainDryMinSeconds + 1f);
                yield return null;
                if (m == null) { results.Add($"HMOTION_RAINDRY rule={rule} live=(not judged: heroine gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                pending = m.RainDryPending || m.RainDrying;
                m.RainDryClearForTest();
                int n0 = m.RainDries, f0 = m.RainDryFlicks;
                m.RainDryStartForTest();
                started = m.RainDrying && m.RainDries == n0 + 1;
                float dur = Mathf.Max(0.2f, P.RainDrySeconds);
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (m != null && m.RainDrying && Time.time - g < dur + 0.5f && Time.realtimeSinceStartup - r < dur + 5f)
                {
                    yield return null;
                    if (m == null) break;
                    pos = Mathf.Max(pos, m.RainDryTwistNow); neg = Mathf.Min(neg, m.RainDryTwistNow);
                    shrug = Mathf.Max(shrug, m.RainDryShrugNow);
                }
                if (m == null) { results.Add($"HMOTION_RAINDRY rule={rule} live=(not judged: heroine gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                flicks = m.RainDryFlicks - f0;
                over = !m.RainDrying && Mathf.Abs(m.RainDryTwistNow) < eps;
            }
            finally
            {
                if (m != null) { m.RainDryClearForTest(); m.RainWetOverride = null; }
            }
            bool ctlDodged = ctl != null && ctl.IsDodging;
            bool pose = (P.RainDryTwistDeg <= 1f || (pos > P.RainDryTwistDeg * 0.4f && neg < -P.RainDryTwistDeg * 0.25f))
                        && (P.RainDryShrugDeg <= 0.5f || shrug > P.RainDryShrugDeg * 0.5f)
                        && (P.RainDryDrops <= 0 || HitFeedbackMissing() || flicks >= 2);
            bool ok = rule && pending && started && (pose || ctlDodged) && over;
            results.Add($"HMOTION_RAINDRY rule={rule} pending={pending} started={started} pose={pose}(+{pos:0.#} {neg:0.#} shrug {shrug:0.#} flicks {flicks}) over={over} {(ok ? "PASS" : "FAIL")}");
        }

        static bool HitFeedbackMissing() => Morion.Combat.HitFeedback.Instance == null;
    }
}
