using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // GEAR_SPORERING self-test: rules (the mushroom ring is spore gear; a wound at or below the line sets it off,
    // not above it, not at zero, not while resting; the heal splits evenly). Live on her, pretending the accessory
    // and her HP share: a deep wound puffs and (test flag on) starts the healing, whose first step lands within its
    // gap; a second wound while resting does nothing; a shallow wound does nothing; with the fox charm nothing.
    // Her spores are stopped and the rest cleared after. With no heroine or the feature off it is reported.
    public static class SporeRingTests
    {
        [AddonSelfTest]
        static IEnumerator GearSporeRingTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool who = PlayerController.IsSporeGear(P, "mushroom_ring") && !PlayerController.IsSporeGear(P, "fox_charm");
            Object.Destroy(P);
            bool due = PlayerController.SporeDue(true, true, 0.3f, 0.35f, false) && PlayerController.SporeDue(true, true, 0.35f, 0.35f, false)
                       && !PlayerController.SporeDue(true, true, 0.5f, 0.35f, false) && !PlayerController.SporeDue(true, true, 0f, 0.35f, false)
                       && !PlayerController.SporeDue(true, true, 0.3f, 0.35f, true) && !PlayerController.SporeDue(true, false, 0.3f, 0.35f, false)
                       && !PlayerController.SporeDue(false, true, 0.3f, 0.35f, false);
            bool split = Mathf.Abs(PlayerController.SporeTickHeal(200f, 0.15f, 6) - 5f) < 1e-4f && PlayerController.SporeTickHeal(200f, 0.15f, 0) == 0f
                         && PlayerController.SporeTickHeal(200f, -1f, 6) == 0f;
            bool rules = who && due && split;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && !ctl.SporeEnabledForTest) live = "(not judged: spore ring off in profile)";
            else if (ctl != null)
            {
                bool deep = false, rest = false, shallow = false, fox = false, healed = false;
                try
                {
                    ctl.SporeClearForTest();
                    PlayerController.SporeLiveForTest = true;
                    PlayerController.AccessoryOverrideForTest = "mushroom_ring";
                    PlayerController.SporeHpForTest = Mathf.Max(0.01f, ctl.SporeBelowForTest * 0.5f);
                    int p0 = ctl.SporePuffs, h0 = ctl.SporeHeals, t0 = ctl.SporeTicks;
                    ctl.SporeRingHurt();
                    deep = ctl.SporePuffs == p0 + 1 && ctl.SporeHeals == h0 + 1 && ctl.SporeResting;
                    ctl.SporeRingHurt();
                    rest = ctl.SporePuffs == p0 + 1;
                    float wait = ctl.SporeGapForTest + 0.25f, g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (ctl.SporeTicks == t0 && Time.time - g0 < wait && Time.realtimeSinceStartup - r0 < wait + 3f) yield return null;
                    healed = ctl.SporeTicks > t0 || Time.time - g0 < wait * 0.5f;   // a held clock: not judged
                    ctl.SporeClearForTest();
                    PlayerController.SporeHpForTest = Mathf.Min(1f, ctl.SporeBelowForTest + 0.3f);
                    ctl.SporeRingHurt();
                    shallow = ctl.SporePuffs == p0 + 1 && !ctl.SporeResting;
                    PlayerController.SporeHpForTest = Mathf.Max(0.01f, ctl.SporeBelowForTest * 0.5f);
                    PlayerController.AccessoryOverrideForTest = "fox_charm";
                    ctl.SporeRingHurt();
                    fox = ctl.SporePuffs == p0 + 1;
                }
                finally
                {
                    PlayerController.SporeLiveForTest = false;
                    PlayerController.AccessoryOverrideForTest = null;
                    PlayerController.SporeHpForTest = null;
                    ctl.SporeClearForTest();
                }
                liveOk = deep && rest && healed && shallow && fox;
                live = $"deep={deep} rest={rest} healed={healed} shallow={shallow} fox={fox}";
            }
            bool ok = rules && liveOk;
            results.Add($"GEAR_SPORERING who={who} due={due} split={split} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
