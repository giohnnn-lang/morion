using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class FireBlastTests
    {
        // COMBAT_FIREBLAST: rules (the tongues shoot out to full reach quickly, come back in more slowly and are
        // gone at the end; bright while out, fading on the way back). Live under the map: a blast has its tongues,
        // reaches near full length, and is gone after its time. On her: a fireball's hit makes one, a multi-shot
        // arrow's hit does not.
        [AddonSelfTest]
        static IEnumerator FireBlastTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float o = D.BlastOut, b = D.BlastBack;
            bool reach = FireBlast.ReachAt(0f, D) == 0f && FireBlast.ReachAt(o * 0.5f, D) > 0.5f && Mathf.Abs(FireBlast.ReachAt(o, D) - 1f) < 0.01f
                         && FireBlast.ReachAt(o + b * 0.5f, D) < 1f && FireBlast.ReachAt(o + b + 0.01f, D) == 0f && o < b;
            bool fade = FireBlast.FadeAt(o * 0.5f, D) == 1f && FireBlast.FadeAt(o + b * 0.5f, D) < 1f && FireBlast.FadeAt(o + b, D) < 1e-4f;
            Object.Destroy(D);
            bool rules = reach && fade;
            string ruleText = $"reach={reach} fade={fade}";

            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || !hf.Data.BlastEnabled)
            {
                results.Add($"COMBAT_FIREBLAST {ruleText} (live skipped: off or no feel data) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            var F = hf.Data;
            FireBlast fb = null;
            bool made = false, full = false, gone = false;
            float peak = 0f;
            try
            {
                int spawned = FireBlast.Spawned;
                fb = FireBlast.Spawn(new Vector3(742f, -470f, 758f), new Color(1f, 0.45f, 0.15f));
                made = fb != null && FireBlast.Spawned == spawned + 1 && fb.Tongues == Mathf.Clamp(F.BlastTongues, 1, 32);
                float t0 = Time.time;
                while (fb != null && Time.time - t0 < 2f) { peak = Mathf.Max(peak, fb.ReachShown); yield return null; }
                full = peak > 0.8f;
                gone = fb == null;
            }
            finally
            {
                if (fb != null) Object.Destroy(fb.gameObject);
            }
            bool live = made && full && gone;

            string onHer = "skipped";
            bool herOk = true;
            var caster = Object.FindAnyObjectByType<SkillCaster>();
            var fire = Resources.Load<SkillData>("MorionSkills/fireball");
            var multi = Resources.Load<SkillData>("MorionSkills/multi_shot");
            if (caster != null && fire != null && multi != null)
            {
                Vector3 at = new Vector3(744f, -470f, 760f);
                int n0 = caster.FireBlasts;
                caster.ProjectileHitForTest(multi, at);
                bool none = caster.FireBlasts == n0;
                caster.ProjectileHitForTest(fire, at);
                bool one = caster.FireBlasts == n0 + 1 && FireBlast.Last != null;
                herOk = none && one;
                onHer = $"multiNone={none} fireOne={one}";
            }
            bool ok = rules && live && herOk;
            results.Add($"COMBAT_FIREBLAST {ruleText} made={made} peak={peak:0.00} gone={gone} her[{onHer}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
