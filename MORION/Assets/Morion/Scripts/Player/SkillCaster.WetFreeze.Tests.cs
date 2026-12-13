using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    public static class WetFreezeTests
    {
        // COMBAT_WETFREEZE: rules (heavy rain or pond water soaks a creature, light rain does not, the boss only if the
        // profile says so). Live, on a real creature with the wetness set by the test: dry, the first nova's freeze
        // check leaves it as it is; soaked, it freezes at once. The ice is taken off and its cooldown cleared after.
        [AddonSelfTest]
        static IEnumerator WetFreezeTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            bool rain = SkillCaster.Soaked(D, 1f, false, false) && !SkillCaster.Soaked(D, D.WetFreezeMinWet * 0.5f, false, false);
            bool pond = SkillCaster.Soaked(D, 0f, true, false);
            bool boss = SkillCaster.Soaked(D, 1f, false, true) == D.WetFreezeBoss;
            D.WetFreezeEnabled = false;
            bool off = !SkillCaster.Soaked(D, 1f, true, false);
            Object.Destroy(D);
            bool rules = rain && pond && boss && off;

            string live = "(not judged)"; bool liveOk = true;
            var sc = Object.FindAnyObjectByType<SkillCaster>();
            var F = MonsterAI.Feel;
            if (sc != null && F != null && F.WetFreezeEnabled && F.FreezeEnabled && Time.timeScale >= 0.05f && !PauseMenu.IsOpen)
            {
                MonsterAI pick = null; Combatant c = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FrozenNow || ai.FreezeBusy || ai.GetComponent<BossPulse>() != null) continue;
                    pick = ai; c = ai.GetComponent<Combatant>(); break;
                }
                if (pick != null && c != null)
                {
                    try
                    {
                        var old = c.GetComponent<Frozen>();
                        if (old != null) old.ClearCooldownForTest();
                        SkillCaster.WetFreezeLiveForTest = true;
                        SkillCaster.WetFreezeWetForTest = 0f;
                        int n0 = sc.WetFreezes;
                        sc.WetFreezeForTest(c);
                        yield return null;
                        bool dryLeft = !pick.FrozenNow && sc.WetFreezes == n0;
                        SkillCaster.WetFreezeWetForTest = 1f;
                        sc.WetFreezeForTest(c);
                        yield return null;
                        bool froze = pick.FrozenNow && sc.WetFreezes == n0 + 1;
                        liveOk = dryLeft && froze;
                        live = $"dryLeft={dryLeft} froze={froze}";
                    }
                    finally
                    {
                        SkillCaster.WetFreezeClearForTest();
                        var fz = c != null ? c.GetComponent<Frozen>() : null;
                        if (fz != null) fz.ForceThawForTest();
                    }
                }
            }
            bool ok = rules && liveOk;
            results.Add($"COMBAT_WETFREEZE rain={rain} pond={pond} boss={boss} off={off} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
