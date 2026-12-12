using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class SkillLinkTests
    {
        // COMBAT_SKILLLINK: rules (a different skill inside the window links, one more each time up to the cap; the
        // same skill or a late one starts over; damage grows by the step per link; the rings open fast and fade late;
        // longer links make them bigger). Live under the map: the rings open out to their radius, spin and are gone
        // after their time. On her: a second, different skill cast at once links (damage up by one step) and its
        // landing opens the rings; the same skill again does not link. Her link state is cleared afterwards.
        [AddonSelfTest]
        static IEnumerator SkillLinkTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float w = D.SkillLinkWindow; int max = D.SkillLinkMax;
            bool next = SkillCaster.LinkNext(0, 1f, false, w, max) == 1 && SkillCaster.LinkNext(1, 1f, false, w, max) == 2
                        && SkillCaster.LinkNext(max, 1f, false, w, max) == max && SkillCaster.LinkNext(3, 1f, true, w, max) == 0
                        && SkillCaster.LinkNext(3, w + 0.1f, false, w, max) == 0 && SkillCaster.LinkNext(0, -1f, false, w, max) == 0;
            bool mul = Mathf.Approximately(SkillCaster.LinkMul(0, D.SkillLinkStep), 1f)
                       && Mathf.Abs(SkillCaster.LinkMul(2, D.SkillLinkStep) - (1f + 2f * D.SkillLinkStep)) < 1e-5f;
            float sec = D.SkillLinkSeconds;
            bool look = SkillLinkFx.OpenAt(0f, sec) == 0f && SkillLinkFx.OpenAt(sec * 0.3f, sec) > 0.6f && SkillLinkFx.OpenAt(sec, sec) >= 0.999f
                        && SkillLinkFx.FadeAt(sec * 0.3f, sec) == 1f && SkillLinkFx.FadeAt(sec, sec) < 1e-4f
                        && SkillLinkFx.SizeFor(D, 3) > SkillLinkFx.SizeFor(D, 1) && Mathf.Approximately(SkillLinkFx.SizeFor(D, 1), 1f);
            Object.Destroy(D);
            bool rules = next && mul && look;
            string ruleText = $"next={next} mul={mul} look={look}";

            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || !hf.Data.SkillLinkEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"COMBAT_SKILLLINK {ruleText} (live skipped: off, no feel data or paused) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            var F = hf.Data;

            // rings under the map
            var anchor = new GameObject("SkillLinkTestAnchor");
            anchor.transform.position = new Vector3(744f, -470f, 744f);
            bool opened = false, spun = false, gone = false;
            SkillLinkFx fx = null;
            try
            {
                int s0 = SkillLinkFx.Spawned;
                fx = SkillLinkFx.Spawn(anchor.transform, Color.cyan, new Color(1f, 0.5f, 0.2f), 2);
                bool made = fx != null && SkillLinkFx.Spawned == s0 + 1;
                float rMax = 0f, spinMax = 0f;
                float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                while (fx != null && Time.time - g0 < F.SkillLinkSeconds + 0.5f && Time.realtimeSinceStartup - r0 < 3f)
                {
                    rMax = Mathf.Max(rMax, fx.RadiusShown); spinMax = Mathf.Max(spinMax, Mathf.Abs(fx.SpinShown));
                    yield return null;
                }
                gone = fx == null;
                opened = made && rMax > F.SkillLinkRadius * 0.8f;
                spun = spinMax > 30f;
            }
            finally
            {
                if (fx != null) Object.Destroy(fx.gameObject);
                Object.Destroy(anchor);
            }
            string ringText = $"opened={opened} spun={spun} gone={gone}";
            bool ringOk = opened && spun && gone;

            // on her
            string herText = "no heroine (not judged)"; bool herOk = true;
            var caster = Object.FindAnyObjectByType<SkillCaster>();
            if (caster != null)
            {
                var a = ScriptableObject.CreateInstance<SkillData>(); a.Id = "linktest_a"; a.EffectColor = Color.cyan;
                var b = ScriptableObject.CreateInstance<SkillData>(); b.Id = "linktest_b"; b.EffectColor = Color.magenta;
                SkillLinkFx made = null;
                try
                {
                    caster.ClearLinkForTest();
                    float d0 = caster.LinkCastForTest(a, 100f);
                    bool first = Mathf.Approximately(d0, 100f) && caster.Links == 0;
                    float d1 = caster.LinkCastForTest(b, 100f);
                    bool linked = caster.Links == 1 && Mathf.Abs(d1 - 100f * (1f + F.SkillLinkStep)) < 1e-3f;
                    int shown0 = caster.LinksShown, sp0 = SkillLinkFx.Spawned;
                    caster.LinkLandForTest(b);
                    made = SkillLinkFx.Spawned == sp0 + 1 ? SkillLinkFx.Last : null;
                    bool landed = caster.LinksShown == shown0 + 1 && made != null;
                    caster.LinkLandForTest(b);   // only once per cast
                    bool once = caster.LinksShown == shown0 + 1;
                    float d2 = caster.LinkCastForTest(b, 100f);
                    bool same = caster.Links == 0 && Mathf.Approximately(d2, 100f);
                    herOk = first && linked && landed && once && same;
                    herText = $"first={first} linked={linked} landed={landed} once={once} sameBreaks={same}";
                }
                finally
                {
                    caster.ClearLinkForTest();
                    if (made != null) Object.Destroy(made.gameObject);
                    Object.Destroy(a); Object.Destroy(b);
                }
            }
            bool ok = rules && ringOk && herOk;
            results.Add($"COMBAT_SKILLLINK {ruleText} {ringText} {herText} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
