using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class ParrySkidTests
    {
        // COMBAT_PARRYSKID: rule (full at once, eased, gone by its length, nothing when off). Live on her: a caught
        // bite in front slides her backwards, away from it, and the slide stops by itself. She is put back where she
        // stood, facing as before, with her parry state and ult gauge as they were.
        [AddonSelfTest]
        static IEnumerator ParrySkidTest(List<string> results)
        {
            bool rule = PlayerController.SkidSpeedAt(0f, 4f, 0.2f) == 4f && PlayerController.SkidSpeedAt(0.2f, 4f, 0.2f) == 0f
                        && Mathf.Abs(PlayerController.SkidSpeedAt(0.1f, 4f, 0.2f) - 1f) < 1e-4f && PlayerController.SkidSpeedAt(0.1f, 4f, 0f) == 0f;

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            var her = ctl != null ? ctl.GetComponent<Combatant>() : null;
            var cc = ctl != null ? ctl.GetComponent<CharacterController>() : null;
            if (ctl == null || P == null || !P.ParryEnabled || !P.ParrySkidEnabled || P.ParrySkidSpeed <= 0f || her == null || her.IsDead || cc == null || !cc.enabled) live = "(not judged: no heroine)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen || MenuState.AnyOpen) live = "paused (not judged)";
            else
            {
                Vector3 start = ctl.transform.position;
                Quaternion rot = ctl.transform.rotation;
                float ult0 = UltimateStrike.Instance != null ? UltimateStrike.Instance.Gauge : -1f;
                try
                {
                    Vector3 fwd = ctl.transform.forward; fwd.y = 0f; fwd.Normalize();
                    int s0 = ctl.ParrySkids;
                    ctl.ParryLanded(start + fwd * 1.5f);
                    bool began = ctl.ParrySkids == s0 + 1;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < P.ParrySkidSeconds + 0.1f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                    Vector3 moved = ctl.transform.position - start; moved.y = 0f;
                    float want = P.ParrySkidSpeed * P.ParrySkidSeconds / 3f;
                    bool back = moved.magnitude > want * 0.3f && Vector3.Dot(moved.normalized, -fwd) > 0.5f;
                    bool stopped = ctl.SkidSpeedNow <= 0f;
                    liveOk = began && back && stopped;
                    live = $"began={began} back={back}({moved.magnitude:0.00}m of ~{want:0.00}) stopped={stopped}";
                }
                finally
                {
                    ctl.ParrySkidStopForTest();
                    ctl.ParryResetForTest();
                    ctl.ParryChainResetForTest();
                    cc.enabled = false; ctl.transform.position = start; ctl.transform.rotation = rot; cc.enabled = true;
                    if (ult0 >= 0f && UltimateStrike.Instance != null) UltimateStrike.Instance.SetGaugeForTest(ult0);
                }
            }
            bool ok = rule && liveOk;
            results.Add($"COMBAT_PARRYSKID rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
