using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class WhirlSpinTests
    {
        // HMOTION_WHIRLSPIN: rules (no turn at the start, whole turns at the end, part way between; the other
        // direction turns the other way; it turns fastest at the start and not at all at the end). Live on her: a
        // whirlwind with two follow-ups spins her three turns over its time, part way round at mid-time with her
        // facing unchanged, and stops square at the end; with the spin off nothing starts.
        [AddonSelfTest]
        static IEnumerator WhirlSpinTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool angle = Mathf.Abs(PlayerController.WhirlSpinAngle(P, 0f, 2f)) < 1e-4f && Mathf.Abs(PlayerController.WhirlSpinAngle(P, 1f, 2f) - 720f) < 1e-3f
                      && PlayerController.WhirlSpinAngle(P, 0.5f, 2f) > 360f && PlayerController.WhirlSpinAngle(P, 0.5f, 2f) < 720f;
            P.WhirlSpinDirection = -1f;
            angle &= PlayerController.WhirlSpinAngle(P, 1f, 1f) < -359f;
            bool pace = Mathf.Abs(PlayerController.WhirlSpinPace(P, 0f) - 1f) < 1e-4f && PlayerController.WhirlSpinPace(P, 1f) < 1e-4f;
            Object.Destroy(P);
            bool rules = angle && pace;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl == null || ctl.WhirlSpinProfileForTest == null || Time.timeScale < 0.05f) { results.Add($"HMOTION_WHIRLSPIN angle={angle} pace={pace} (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            var MPf = ctl.WhirlSpinProfileForTest;
            bool starts = false, mid = false, facing = false, square = false, offQuiet = false;
            float midYaw = 0f;
            float yaw0 = ctl.transform.eulerAngles.y;
            bool wasOn = MPf.WhirlSpinEnabled;
            try
            {
                MPf.WhirlSpinEnabled = true;
                int n0 = ctl.WhirlSpins;
                ctl.BeginWhirlSpin(2, 0.16f);
                starts = ctl.WhirlSpinning && ctl.WhirlSpins == n0 + 1;
                ctl.AgeWhirlSpinForTest(ctl.WhirlSpinSecondsForTest * 0.5f);
            }
            catch (System.Exception e) { Debug.LogException(e); }
            yield return null;
            midYaw = ctl.WhirlSpinYawNow;
            mid = Mathf.Abs(midYaw) > 30f && Mathf.Abs(midYaw) < 1080f;
            facing = Mathf.Abs(Mathf.DeltaAngle(ctl.transform.eulerAngles.y, yaw0)) < 25f;   // her own facing barely moves
            ctl.AgeWhirlSpinForTest(ctl.WhirlSpinSecondsForTest + 0.05f);
            yield return null;
            square = !ctl.WhirlSpinning && Mathf.Abs(ctl.WhirlSpinYawNow) < 1e-4f;
            try
            {
                MPf.WhirlSpinEnabled = false;
                int n1 = ctl.WhirlSpins;
                ctl.BeginWhirlSpin(2, 0.16f);
                offQuiet = !ctl.WhirlSpinning && ctl.WhirlSpins == n1;
            }
            finally
            {
                MPf.WhirlSpinEnabled = wasOn;
                ctl.EndWhirlSpinForTest();
            }
            bool ok = rules && starts && mid && facing && square && offQuiet;
            results.Add($"HMOTION_WHIRLSPIN angle={angle} pace={pace} starts={starts} mid={mid}({midYaw:0}deg) facing={facing} square={square} offQuiet={offQuiet} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
