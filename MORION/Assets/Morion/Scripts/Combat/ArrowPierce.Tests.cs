using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class ArrowPierceTests
    {
        // COMBAT_ARROWPIERCE: rules (the streak's head runs out first and its tail chases it, never past it; it fades
        // after; the punch ring widens as it fades). Live under the map: a pierce lines up with the arrow's flight,
        // its streak runs out near full length and it is gone after its time. On her: a multi-shot arrow's hit makes
        // one along the arrow's flight, a fireball's does not.
        [AddonSelfTest]
        static IEnumerator ArrowPierceTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float s = D.PierceSeconds, f = D.PierceFade, rs = D.PierceRingSeconds;
            bool streak = true;
            for (int i = 0; i <= 20; i++)
            {
                ArrowPierce.StreakAt(s * i / 20f, D, out float h, out float t);
                if (t > h + 1e-5f) streak = false;
            }
            ArrowPierce.StreakAt(s * 0.3f, D, out float h1, out float t1);
            ArrowPierce.StreakAt(s, D, out float h2, out float t2);
            streak &= h1 > 0.3f && t1 == 0f && h2 >= 0.999f && t2 > 0.5f
                      && ArrowPierce.StreakFadeAt(s * 0.5f, D) == 1f && ArrowPierce.StreakFadeAt(s + f, D) < 1e-4f;
            bool ring = ArrowPierce.RingAt(0f, D) == 0f && ArrowPierce.RingAt(rs * 0.5f, D) > 0.5f && ArrowPierce.RingAt(rs, D) >= 0.999f
                        && ArrowPierce.RingFadeAt(0f, D) == 1f && ArrowPierce.RingFadeAt(rs, D) < 1e-4f;
            Object.Destroy(D);
            bool rules = streak && ring;
            string ruleText = $"streak={streak} ring={ring}";

            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || !hf.Data.PierceEnabled)
            {
                results.Add($"COMBAT_ARROWPIERCE {ruleText} (live skipped: off or no feel data) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            ArrowPierce p = null;
            bool made = false, aligned = false, gone = false;
            float peak = 0f;
            try
            {
                int n0 = ArrowPierce.Spawned;
                p = ArrowPierce.Spawn(new Vector3(744f, -470f, 742f), new Vector3(1f, 0f, 1f), new Color(0.5f, 1f, 0.6f));
                made = p != null && ArrowPierce.Spawned == n0 + 1;
                aligned = p != null && Vector3.Dot(p.transform.forward, new Vector3(1f, 0f, 1f).normalized) > 0.999f;
                float t0 = Time.time;
                while (p != null && Time.time - t0 < 2f) { peak = Mathf.Max(peak, p.HeadShown); yield return null; }
                gone = p == null;
            }
            finally
            {
                if (p != null) Object.Destroy(p.gameObject);
            }
            bool live = made && aligned && peak > 0.9f && gone;

            string onHer = "skipped";
            bool herOk = true;
            var caster = Object.FindAnyObjectByType<SkillCaster>();
            var multi = Resources.Load<SkillData>("MorionSkills/multi_shot");
            var fire = Resources.Load<SkillData>("MorionSkills/fireball");
            if (caster != null && multi != null && fire != null)
            {
                Vector3 at = new Vector3(746f, -470f, 740f);
                int n0 = caster.Pierces;
                caster.ProjectileHitForTest(fire, at, Vector3.right);
                bool none = caster.Pierces == n0;
                caster.ProjectileHitForTest(multi, at, Vector3.right);
                bool one = caster.Pierces == n0 + 1 && ArrowPierce.Last != null && Vector3.Dot(ArrowPierce.Last.transform.forward, Vector3.right) > 0.999f;
                herOk = none && one;
                onHer = $"fireNone={none} arrowOne={one}";
                if (ArrowPierce.Last != null) Object.Destroy(ArrowPierce.Last.gameObject);
                if (FireBlast.Last != null) Object.Destroy(FireBlast.Last.gameObject);
            }
            bool ok = rules && live && herOk;
            results.Add($"COMBAT_ARROWPIERCE {ruleText} made={made} aligned={aligned} head={peak:0.00} gone={gone} her[{onHer}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
