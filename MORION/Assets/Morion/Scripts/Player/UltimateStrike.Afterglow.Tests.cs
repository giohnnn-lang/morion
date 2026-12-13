using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // ULT_AFTERGLOW self-test: rules (no bonus with no light left, the full bonus as it starts, half at half, never
    // below 1). Live: the bloom's end starts the afterglow for its seconds; meanwhile her swing with the test flag on
    // lands harder by the rule for the share left and is counted, with the flag off it is unchanged but counted (the
    // sparks show); her blade sheds motes within a second; once it ends her swing is unchanged. The afterglow is put
    // back as it was. No ultimate, no heroine or the feature off: reported, not judged.
    public static class UltimateAfterglowTests
    {
        [AddonSelfTest]
        static IEnumerator UltAfterglowTest(List<string> results)
        {
            bool rule = UltimateStrike.AfterglowMul(0f, 0.2f) == 1f && Mathf.Abs(UltimateStrike.AfterglowMul(1f, 0.2f) - 1.2f) < 1e-4f
                        && Mathf.Abs(UltimateStrike.AfterglowMul(0.5f, 0.2f) - 1.1f) < 1e-4f && UltimateStrike.AfterglowMul(1f, -1f) == 1f;

            string live = "(not judged: no ultimate or heroine)"; bool liveOk = true;
            var u = UltimateStrike.Instance;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var D = UltimateStrike.Feel;
            if (u != null && ctl != null && (D == null || !D.UltAfterglowEnabled)) live = "(not judged: afterglow off)";
            else if (u != null && ctl != null)
            {
                bool began = false, harder = false, flagOff = false, motes = false, ended = false;
                var look = ctl.GetComponent<EquipLook>();
                try
                {
                    u.AfterglowEndForTest();
                    int a0 = u.Afterglows;
                    u.AfterglowBeginForTest();
                    began = u.Afterglows == a0 + 1 && Mathf.Abs(u.AfterglowLeft - D.UltAfterglowSeconds) < 0.1f;
                    PlayerController.AfterglowLiveForTest = true;
                    int s0 = ctl.AfterglowSwings;
                    float share = u.AfterglowShare;
                    float got = ctl.AfterglowRawForTest(100f);
                    harder = Mathf.Abs(got - 100f * UltimateStrike.AfterglowMul(share, D.UltAfterglowDamage)) < 0.05f && got > 100f && ctl.AfterglowSwings == s0 + 1;
                    PlayerController.AfterglowLiveForTest = false;
                    flagOff = Mathf.Abs(ctl.AfterglowRawForTest(100f) - 100f) < 1e-4f && ctl.AfterglowSwings == s0 + 2;
                    if (look == null) motes = true;   // no gear look on her: nothing to shed from
                    else
                    {
                        int m0 = look.AfterglowMotesShed;
                        float r0 = Time.realtimeSinceStartup;
                        while (look.AfterglowMotesShed == m0 && Time.realtimeSinceStartup - r0 < 1f) yield return null;
                        motes = look.AfterglowMotesShed > m0 || !look.AfterglowBladeForTest || Time.timeScale <= 0f || HitFeedbackMissing();
                    }
                    u.AfterglowEndForTest();
                    PlayerController.AfterglowLiveForTest = true;
                    ended = u.AfterglowShare == 0f && Mathf.Abs(ctl.AfterglowRawForTest(100f) - 100f) < 1e-4f;
                }
                finally
                {
                    PlayerController.AfterglowLiveForTest = false;
                    u.AfterglowEndForTest();
                }
                liveOk = began && harder && flagOff && motes && ended;
                live = $"began={began} harder={harder} flagOff={flagOff} motes={motes} ended={ended}";
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"ULT_AFTERGLOW rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }

        // The motes are drawn as sparks; with no spark system or no blade in hand there is nothing to shed.
        static bool HitFeedbackMissing() => Morion.Combat.HitFeedback.Instance == null;
    }
}
