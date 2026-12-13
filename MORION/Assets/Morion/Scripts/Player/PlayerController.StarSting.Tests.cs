using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // COMBAT_STARSTING self-test: rule (damage is cost x share, never negative). Live on her with two stand-in
    // creatures (one inside the sting's reach, one outside): with the test flag on the dust's landing stings the near
    // one and not the far one, and counts one sting; with the flag off the ring still shows but nobody is hurt.
    // No heroine or the feature off: reported, not judged.
    public static class StarStingTests
    {
        [AddonSelfTest]
        static IEnumerator CombatStarStingTest(List<string> results)
        {
            bool rule = Mathf.Abs(PlayerController.StarStingDamage(20f, 0.6f) - 12f) < 1e-4f && PlayerController.StarStingDamage(-5f, 0.6f) == 0f
                        && PlayerController.StarStingDamage(20f, -1f) == 0f;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && (!ctl.StarStingEnabledForTest || ctl.StarStingRadiusForTest < 0.5f || ctl.StarStingPerManaForTest <= 0f))
                live = "(not judged: star sting off in profile)";
            else if (ctl != null)
            {
                var here = ctl.transform.position;
                float r = ctl.StarStingRadiusForTest;
                var nearGo = new GameObject("StingNear"); nearGo.transform.position = here + ctl.transform.forward * (r * 0.5f);
                var farGo = new GameObject("StingFar"); farGo.transform.position = here + ctl.transform.forward * (r + 3f);
                var near = nearGo.AddComponent<Combatant>(); near.Init(1000f, 0f);
                var far = farGo.AddComponent<Combatant>(); far.Init(1000f, 0f);
                bool hit = false, spared = false, counted = false, quiet = false;
                try
                {
                    PlayerController.StingOnlyForTest = new List<Combatant> { near, far };
                    PlayerController.StarStingLiveForTest = true;
                    int s0 = ctl.StarStings, h0 = ctl.StarStingHits;
                    ctl.StarStingForTest(20f);
                    hit = near.HP < 1000f - 1e-3f;
                    spared = Mathf.Abs(far.HP - 1000f) < 1e-3f;
                    counted = ctl.StarStings == s0 + 1 && ctl.StarStingHits == h0 + 1;
                    PlayerController.StarStingLiveForTest = false;
                    float hpN = near.HP; int s1 = ctl.StarStings;
                    ctl.StarStingForTest(20f);
                    quiet = MonsterAI.AutoRuns || (Mathf.Abs(near.HP - hpN) < 1e-3f && ctl.StarStings == s1 + 1);
                }
                finally
                {
                    PlayerController.StingOnlyForTest = null;
                    PlayerController.StarStingLiveForTest = false;
                    Object.Destroy(nearGo); Object.Destroy(farGo);
                }
                liveOk = hit && spared && counted && quiet;
                live = $"hit={hit} spared={spared} counted={counted} quiet={quiet}";
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"COMBAT_STARSTING rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
