using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    public static class FireArrowTests
    {
        // COMBAT_FIREARROW: rules (only a multi-shot arrow not yet on fire catches, and only within the catch radius
        // of a burning creature, none when off; the burn it lights takes the larger of its damage and the heat share).
        // Live with stand-ins far away: an arrow flown just past a burning stand-in catches fire, then strikes a second
        // stand-in behind it and sets it burning; an arrow of another kind passing the same way stays plain.
        [AddonSelfTest]
        static IEnumerator FireArrowTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            Vector3 chest = new Vector3(0f, 0.8f, 0f), near = chest + Vector3.right * (D.FireArrowCatchRadius * 0.8f), far = chest + Vector3.right * (D.FireArrowCatchRadius * 1.2f);
            bool catches = SkillCaster.ArrowCatches(D, true, false, near, chest) && !SkillCaster.ArrowCatches(D, true, false, far, chest)
                           && !SkillCaster.ArrowCatches(D, false, false, near, chest) && !SkillCaster.ArrowCatches(D, true, true, near, chest);
            D.FireArrowEnabled = false;
            catches &= !SkillCaster.ArrowCatches(D, true, false, near, chest);
            D.FireArrowEnabled = true;
            bool burn = Mathf.Abs(SkillCaster.ArrowBurnHit(D, 10f, 100f) - 100f * D.FireArrowHeatShare) < 1e-4f
                        && Mathf.Abs(SkillCaster.ArrowBurnHit(D, 200f, 100f) - 200f) < 1e-4f;
            Object.Destroy(D);
            bool rules = catches && burn;
            string ruleText = $"catches={catches} burn={burn}";

            string live = "no caster (not judged)"; bool liveOk = true;
            var sc = Object.FindFirstObjectByType<SkillCaster>();
            var LD = MonsterAI.Feel;
            if (sc != null && sc.isActiveAndEnabled && LD.FireArrowEnabled && LD.BurnEnabled && Time.timeScale >= 0.05f)
            {
                var multi = ScriptableObject.CreateInstance<SkillData>(); multi.Id = "firearrow_test"; multi.Kind = SkillKind.MultiProjectile; multi.EffectColor = Color.cyan;
                var single = ScriptableObject.CreateInstance<SkillData>(); single.Id = "firearrow_plain"; single.Kind = SkillKind.Single; single.EffectColor = Color.cyan;
                var goA = new GameObject("FireArrowSource"); var goB = new GameObject("FireArrowTarget");
                Vector3 baseP = new Vector3(366f, 64f, -366f);
                // the source stands a little to the side of the flight line; the target stands on it further on
                goA.transform.position = baseP + Vector3.right * (LD.FireArrowCatchRadius * 0.75f);
                goB.transform.position = baseP + Vector3.forward * 6f;
                bool was = SkillCaster.FireArrowLiveForTest;
                try
                {
                    var A = goA.AddComponent<Combatant>(); A.Init(1000f, 0f);
                    var B = goB.AddComponent<Combatant>(); B.Init(1000f, 0f);
                    SkillCaster.FireArrowLiveForTest = true;
                    bool sourceLit = Burning.Ignite(A, 40f) != null;
                    int c0 = sc.FireArrowsCaught, l0 = sc.FireArrowsLit;
                    Vector3 from = baseP + Vector3.up * 0.8f - Vector3.forward * 3f;
                    sc.FireArrowForTest(multi, from, Vector3.forward, 300f, null, 0f);
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < 1f && Time.realtimeSinceStartup - r0 < 3f && sc.FireArrowsLit == l0) yield return null;
                    bool caught = sc.FireArrowsCaught == c0 + 1;
                    var bb = B.GetComponent<Burning>();
                    bool lit = sc.FireArrowsLit == l0 + 1 && bb != null && bb.Lit;
                    bool sourceSpared = A.HP > 1000f - 150f;   // not struck by the 300 arrow (only its own small burn ticks)

                    // a plain arrow of another kind passing the same way stays plain
                    if (bb != null) Object.Destroy(bb);
                    yield return null;
                    int c1 = sc.FireArrowsCaught;
                    sc.FireArrowForTest(single, from, Vector3.forward, 300f, null, 0f);
                    float g1 = Time.time, r1 = Time.realtimeSinceStartup;
                    while (Time.time - g1 < 0.6f && Time.realtimeSinceStartup - r1 < 3f) yield return null;
                    bool plain = sc.FireArrowsCaught == c1 && (B.GetComponent<Burning>() == null || !B.GetComponent<Burning>().Lit);

                    liveOk = !sourceLit || (caught && lit && sourceSpared && plain);
                    live = !sourceLit ? "burn off (not judged)" : $"caught={caught} lit={lit} spared={sourceSpared} plain={plain}";
                }
                finally
                {
                    SkillCaster.FireArrowLiveForTest = was;
                    Object.Destroy(goA); Object.Destroy(goB);
                    Object.Destroy(multi); Object.Destroy(single);
                }
            }
            bool ok = rules && liveOk;
            results.Add($"COMBAT_FIREARROW {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
