using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // GEAR_FOXCHARM self-test: rules (the fox charm is fox gear, the mushroom ring is not; the burst starts at the
    // full multiplier, halves its extra halfway, is gone at the end, never slows her). Live on her, pretending the
    // accessory: with the fox charm a dodge arms a burst; moved to now, her run is sped up by the multiplier (test
    // flag on) and wisps puff; with the flag off only the wisps; with the mushroom ring a dodge arms nothing. Her
    // burst is cleared after. With no heroine or the feature off it is reported, not judged.
    public static class FoxCharmTests
    {
        [AddonSelfTest]
        static IEnumerator GearFoxCharmTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool who = PlayerController.IsFoxGear(P, "fox_charm") && !PlayerController.IsFoxGear(P, "mushroom_ring") && !PlayerController.IsFoxGear(P, null);
            Object.Destroy(P);
            bool rule = Mathf.Abs(PlayerController.FoxSpeedMul(1f, 1f, 1.2f) - 1.2f) < 1e-4f && Mathf.Abs(PlayerController.FoxSpeedMul(0.5f, 1f, 1.2f) - 1.1f) < 1e-4f
                        && PlayerController.FoxSpeedMul(0f, 1f, 1.2f) == 1f && PlayerController.FoxSpeedMul(1f, 1f, 0.5f) == 1f && PlayerController.FoxSpeedMul(1f, 0f, 1.2f) == 1f;
            bool rules = who && rule;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && !ctl.FoxEnabledForTest) live = "(not judged: fox charm off in profile)";
            else if (ctl != null)
            {
                try
                {
                    PlayerController.AccessoryOverrideForTest = "fox_charm";
                    PlayerController.FoxLiveForTest = true;
                    int b0 = ctl.FoxBursts, w0 = ctl.FoxWispPuffs;
                    ctl.FoxDodgeForTest();
                    bool armed = ctl.FoxBursts == b0 + 1;
                    ctl.FoxStartNowForTest();
                    var v = ctl.FoxStrideForTest(new Vector3(3f, -1f, 4f));
                    float want = PlayerController.FoxSpeedMul(ctl.FoxSecondsForTest, ctl.FoxSecondsForTest, ctl.FoxMulForTest);
                    bool faster = Mathf.Abs(v.x - 3f * want) < 0.05f && Mathf.Abs(v.z - 4f * want) < 0.05f && v.y == -1f && (want <= 1f || v.x > 3f);
                    bool wisps = ctl.FoxWispPuffs >= w0 + 1 || HitFeedbackMissing();
                    PlayerController.FoxLiveForTest = false;
                    var vOff = ctl.FoxStrideForTest(new Vector3(3f, 0f, 4f));
                    bool lookOnly = vOff == new Vector3(3f, 0f, 4f);
                    ctl.FoxClearForTest();
                    PlayerController.AccessoryOverrideForTest = "mushroom_ring";
                    int b1 = ctl.FoxBursts;
                    ctl.FoxDodgeForTest();
                    bool ring = ctl.FoxBursts == b1 && ctl.FoxLeft == 0f;
                    liveOk = armed && faster && wisps && lookOnly && ring;
                    live = $"armed={armed} faster={faster}({v.x:0.##}) wisps={wisps} lookOnly={lookOnly} ring={ring}";
                }
                finally
                {
                    PlayerController.FoxLiveForTest = false;
                    PlayerController.AccessoryOverrideForTest = null;
                    ctl.FoxClearForTest();
                }
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"GEAR_FOXCHARM who={who} rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }

        static bool HitFeedbackMissing() => Morion.Combat.HitFeedback.Instance == null;
    }
}
