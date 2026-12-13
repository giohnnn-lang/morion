using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class LuckGleamTests
    {
        // GEAR_LUCKGLEAM: live on her, with a blade in hand: while the lucky swing is pretended ready, gold twinkles wink
        // on the blade (a few within a second); when it is not ready, none. No blade / paused / gleam off: reported,
        // not judged.
        [AddonSelfTest]
        static IEnumerator LuckGleamTest(List<string> results)
        {
            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var look = ctl != null ? ctl.GetComponent<EquipLook>() : null;
            var P = ctl != null ? ctl.MotionProfileForLook : null;
            if (ctl == null || look == null || P == null || !P.NoviceLuckGleamEnabled || P.NoviceLuckGleamMotes <= 0) live = "(not judged: no heroine look or gleam off)";
            else if (!look.HasBladeForTest || !look.isActiveAndEnabled || HitFeedback.Instance == null) live = "(not judged: no blade in hand or no sparks)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                bool winks = false, quiet = false;
                try
                {
                    WeaponSlash.LuckReadyForTest = true;
                    int g0 = look.LuckGleams;
                    float wait = Mathf.Max(0.05f, P.NoviceLuckGleamEvery) * 3f + 0.2f;
                    float t0 = Time.time, w0 = Time.realtimeSinceStartup;
                    while (Time.time - t0 < wait && Time.realtimeSinceStartup - w0 < wait + 4f) yield return null;
                    winks = look.LuckGleams >= g0 + 2;
                    WeaponSlash.LuckReadyForTest = false;
                    yield return null;
                    int g1 = look.LuckGleams;
                    t0 = Time.time; w0 = Time.realtimeSinceStartup;
                    while (Time.time - t0 < wait && Time.realtimeSinceStartup - w0 < wait + 4f) yield return null;
                    quiet = look.LuckGleams == g1;
                }
                finally { WeaponSlash.LuckReadyForTest = null; }
                liveOk = winks && quiet;
                live = $"winks={winks} quiet={quiet}";
            }
            results.Add($"GEAR_LUCKGLEAM {live} {(liveOk ? "PASS" : "FAIL")}");
        }
    }
}
