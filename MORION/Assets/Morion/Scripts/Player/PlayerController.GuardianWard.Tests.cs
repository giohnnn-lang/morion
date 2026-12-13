using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // GEAR_GUARDIANWARD self-test: rules (the guardian shield is ward gear, the wooden one is not; the ward lasts its
    // seconds, longer after a just parry; a softened blow keeps 1 - share). Live on her, pretending the shield: a parry
    // with the guardian shield wards her for its seconds (a just parry for longer); with the test flag on a blow is
    // softened by the share, with it off it is not; once the ward runs out nothing is softened; with the wooden shield
    // no ward starts. No heroine or the feature off: reported, not judged.
    public static class GuardianWardTests
    {
        [AddonSelfTest]
        static IEnumerator GearGuardianWardTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool who = PlayerController.IsWardGear(P, "guardian_shield") && !PlayerController.IsWardGear(P, "novice_shield") && !PlayerController.IsWardGear(P, null);
            Object.Destroy(P);
            bool rule = Mathf.Abs(PlayerController.WardSeconds(2f, false, 1.5f) - 2f) < 1e-4f && Mathf.Abs(PlayerController.WardSeconds(2f, true, 1.5f) - 3f) < 1e-4f
                        && PlayerController.WardSeconds(-1f, true, 1.5f) == 0f
                        && Mathf.Abs(PlayerController.WardSoftened(100f, 0.35f) - 65f) < 1e-3f && PlayerController.WardSoftened(100f, 2f) == 0f;
            bool rules = who && rule;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && !ctl.WardEnabledForTest) live = "(not judged: guardian ward off in profile)";
            else if (ctl != null)
            {
                bool wardOn = false, justLonger = false, softened = false, flagOff = false, ranOut = false, wooden = false;
                try
                {
                    PlayerController.ShieldOverrideForTest = "guardian_shield";
                    ctl.WardClearForTest();
                    int w0 = ctl.GuardWards;
                    ctl.GuardianWardForTest(false);
                    float plain = ctl.WardLeft;
                    wardOn = ctl.GuardWards == w0 + 1 && Mathf.Abs(plain - ctl.WardSecondsForTest) < 0.05f;
                    ctl.GuardianWardForTest(true);
                    justLonger = Mathf.Abs(ctl.WardLeft - PlayerController.WardSeconds(ctl.WardSecondsForTest, true, ctl.WardJustMulForTest)) < 0.05f;

                    float raw = 100f;
                    ctl.GuardianWardTake(ref raw);
                    flagOff = Mathf.Abs(raw - 100f) < 1e-4f;
                    PlayerController.WardLiveForTest = true;
                    raw = 100f;
                    ctl.GuardianWardTake(ref raw);
                    softened = Mathf.Abs(raw - PlayerController.WardSoftened(100f, ctl.WardShareForTest)) < 1e-3f;

                    ctl.WardClearForTest();
                    raw = 100f;
                    ctl.GuardianWardTake(ref raw);
                    ranOut = ctl.WardLeft == 0f && Mathf.Abs(raw - 100f) < 1e-4f;

                    PlayerController.ShieldOverrideForTest = "novice_shield";
                    int w1 = ctl.GuardWards;
                    ctl.GuardianWardForTest(false);
                    wooden = ctl.GuardWards == w1 && ctl.WardLeft == 0f;
                }
                finally
                {
                    PlayerController.WardLiveForTest = false;
                    PlayerController.ShieldOverrideForTest = null;
                    if (ctl != null) ctl.WardClearForTest();
                }
                liveOk = wardOn && justLonger && softened && flagOff && ranOut && wooden;
                live = $"ward={wardOn} justLonger={justLonger} softened={softened} flagOff={flagOff} ranOut={ranOut} wooden={wooden}";
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"GEAR_GUARDIANWARD who={who} rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
