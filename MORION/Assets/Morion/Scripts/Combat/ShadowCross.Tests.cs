using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class ShadowCrossTests
    {
        // COMBAT_SHADOWCROSS: rules (the first stroke is cut before the second starts; each is fully cut after its
        // stroke time, bright while held and dark at the end of its fade). Live under the map: a cross has both
        // strokes cut, sparks once they cross and is gone after its time. On her: the shadow strike's landing makes
        // one, the power slash's does not (only the dash lands this way).
        [AddonSelfTest]
        static IEnumerator ShadowCrossTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float st = D.ShadowStroke, gap = D.ShadowGap, hold = D.ShadowHold, fd = D.ShadowFade;
            bool order = ShadowCross.RevealAt(gap * 0.5f, 0, D) > 0f && ShadowCross.RevealAt(gap * 0.5f, 1, D) == 0f
                         && ShadowCross.RevealAt(st, 0, D) >= 1f && ShadowCross.RevealAt(gap + st, 1, D) >= 1f && gap > 0f;
            bool fade = ShadowCross.FadeAt(st + hold * 0.5f, 0, D) == 1f && ShadowCross.FadeAt(st + hold + fd, 0, D) < 1e-4f
                        && ShadowCross.FadeAt(gap + st + hold + fd * 0.5f, 1, D) < 1f && ShadowCross.FadeAt(ShadowCross.Life(D), 1, D) < 1e-4f;
            Object.Destroy(D);
            bool rules = order && fade;
            string ruleText = $"order={order} fade={fade}";

            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || !hf.Data.ShadowEnabled)
            {
                results.Add($"COMBAT_SHADOWCROSS {ruleText} (live skipped: off or no feel data) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            ShadowCross sc = null;
            bool made = false, cut = false, sparked = false, gone = false;
            try
            {
                int spawned = ShadowCross.Spawned;
                sc = ShadowCross.Spawn(new Vector3(752f, -470f, 742f), Vector3.right, new Color(0.7f, 0.5f, 1f));
                made = sc != null && ShadowCross.Spawned == spawned + 1 && ShadowCross.Last == sc;
                float t0 = Time.time;
                while (sc != null && Time.time - t0 < 2f)
                {
                    if (sc.RevealShown(0) >= 1f && sc.RevealShown(1) >= 1f) cut = true;
                    if (sc.Sparked) sparked = true;
                    yield return null;
                }
                gone = sc == null;
            }
            finally
            {
                if (sc != null) Object.Destroy(sc.gameObject);
            }
            bool live = made && cut && sparked && gone;

            string onHer = "skipped";
            bool herOk = true;
            var caster = Object.FindAnyObjectByType<SkillCaster>();
            var shadow = Resources.Load<SkillData>("MorionSkills/shadow_strike");
            var slash = Resources.Load<SkillData>("MorionSkills/power_slash");
            if (caster != null && shadow != null && slash != null)
            {
                Vector3 at = new Vector3(754f, -470f, 744f);
                int n0 = caster.Crosses;
                caster.DashArriveForTest(slash, at);
                bool none = caster.Crosses == n0;
                caster.DashArriveForTest(shadow, at);
                bool one = caster.Crosses == n0 + 1 && ShadowCross.Last != null;
                herOk = none && one;
                onHer = $"slashNone={none} shadowOne={one}";
                if (ShadowCross.Last != null) Object.Destroy(ShadowCross.Last.gameObject);
            }
            bool ok = rules && live && herOk;
            results.Add($"COMBAT_SHADOWCROSS {ruleText} made={made} cut={cut} sparked={sparked} gone={gone} her[{onHer}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
