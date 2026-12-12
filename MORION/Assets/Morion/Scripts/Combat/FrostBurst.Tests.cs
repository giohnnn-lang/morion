using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class FrostBurstTests
    {
        // COMBAT_FROSTNOVA: rules (a crystal starts flat, overshoots while shooting up, settles at full height,
        // holds, and is gone after shattering; the wave starts later the farther out). Live under the map: a burst
        // has its crystal count, the far ones start after the near ones, all stand near full height once the wave
        // and the rise are over, every crystal throws its shards and the burst is gone by its end. On her: the ice
        // nova's impact makes a burst at her feet, a sword skill makes none.
        [AddonSelfTest]
        static IEnumerator FrostNovaTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float r = D.FrostRise;
            float peak = 0f;
            for (int i = 1; i < 20; i++) peak = Mathf.Max(peak, FrostBurst.GrowAt(r * i / 20f, D));
            bool grow = FrostBurst.GrowAt(0f, D) == 0f && peak > 1.05f && Mathf.Abs(FrostBurst.GrowAt(r + 1e-4f, D) - 1f) < 0.01f
                        && Mathf.Abs(FrostBurst.GrowAt(r + D.FrostHold * 0.5f, D) - 1f) < 1e-3f
                        && FrostBurst.GrowAt(r + D.FrostHold + D.FrostShatter * 0.5f, D) < 1f
                        && FrostBurst.GrowAt(r + D.FrostHold + D.FrostShatter + 0.01f, D) == 0f;
            bool wave = FrostBurst.DelayFor(0f, 4f, D) == 0f && FrostBurst.DelayFor(2f, 4f, D) < FrostBurst.DelayFor(4f, 4f, D)
                        && Mathf.Abs(FrostBurst.DelayFor(4f, 4f, D) - D.FrostWave) < 1e-4f;
            Object.Destroy(D);
            bool rules = grow && wave;
            string ruleText = $"grow={grow}(peak {peak:0.00}) wave={wave}";

            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || !hf.Data.FrostEnabled)
            {
                results.Add($"COMBAT_FROSTNOVA {ruleText} (live skipped: off or no feel data) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            var F = hf.Data;
            FrostBurst fb = null;
            bool counted = false, ordered = true, stood = false, shards = false, gone = false;
            float minStand = 9f;
            try
            {
                int spawned = FrostBurst.Spawned;
                fb = FrostBurst.Spawn(new Vector3(746f, -470f, 752f), 4f, new Color(0.55f, 0.85f, 1f));
                counted = fb != null && fb.Count == Mathf.Clamp(F.FrostCount, 1, 64) && FrostBurst.Spawned == spawned + 1;
                if (fb != null)
                {
                    for (int i = 0; i < fb.Count; i++)
                        for (int j = 0; j < fb.Count; j++)
                            if (fb.DistanceOf(i) < fb.DistanceOf(j) - 0.01f && fb.DelayOf(i) > fb.DelayOf(j) + 1e-4f) ordered = false;
                    float standAt = F.FrostWave + F.FrostRise + 0.03f;
                    float t0 = Time.time;
                    while (fb != null && fb.Age < standAt && Time.time - t0 < 3f) yield return null;
                    if (fb != null && fb.Age < F.FrostRise + F.FrostHold)
                    {
                        for (int i = 0; i < fb.Count; i++) minStand = Mathf.Min(minStand, fb.GrowShown(i));
                        stood = minStand > 0.8f;
                    }
                    int expect = fb != null ? fb.Count * Mathf.Max(0, F.FrostShards) : 0;
                    int thrown = 0;
                    while (fb != null && Time.time - t0 < 4f) { thrown = fb.ShardsThrown; yield return null; }
                    shards = thrown == expect;
                    gone = fb == null;
                }
            }
            finally
            {
                if (fb != null) Object.Destroy(fb.gameObject);
            }
            bool live = counted && ordered && stood && shards && gone;

            string onHer = "skipped";
            bool herOk = true;
            var caster = Object.FindAnyObjectByType<SkillCaster>();
            var nova = Resources.Load<SkillData>("MorionSkills/ice_nova");
            var slash = Resources.Load<SkillData>("MorionSkills/power_slash");
            if (caster != null && nova != null && slash != null)
            {
                int n0 = caster.FrostBursts;
                caster.ImpactForTest(slash);
                bool none = caster.FrostBursts == n0;
                caster.ImpactForTest(nova);
                var made = FrostBurst.Last;
                bool one = caster.FrostBursts == n0 + 1 && made != null;
                bool atFeet = false;
                if (made != null)
                {
                    Vector3 d = made.transform.position - caster.transform.position; d.y = 0f;
                    atFeet = d.magnitude < 0.05f;
                }
                herOk = none && one && atFeet;
                onHer = $"slashNone={none} novaOne={one} atFeet={atFeet}";
            }
            bool ok = rules && live && herOk;
            results.Add($"COMBAT_FROSTNOVA {ruleText} count={counted} ordered={ordered} stood={stood}({minStand:0.00}) shards={shards} gone={gone} her[{onHer}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
