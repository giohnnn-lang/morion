using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class ParryBufferTests
    {
        // COMBAT_PARRYBUFFER: rule (kept only inside the last buffer seconds of a cooldown, never when ready). Live
        // on her: with a little cooldown left, a press is kept and opens the parry by itself once the cooldown is
        // over; with a lot left, a press is dropped. Her parry state goes back after.
        [AddonSelfTest]
        static IEnumerator ParryBufferTest(List<string> results)
        {
            bool rule = PlayerController.ParryBufferTakes(0.1f, 0.15f) && !PlayerController.ParryBufferTakes(0.5f, 0.15f)
                        && !PlayerController.ParryBufferTakes(0f, 0.15f) && !PlayerController.ParryBufferTakes(0.1f, 0f);

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            var her = ctl != null ? ctl.GetComponent<Morion.Combat.Combatant>() : null;
            if (ctl == null || P == null || !P.ParryEnabled || !P.ParryBufferEnabled || P.ParryBufferSeconds < 0.05f || her == null || her.IsDead) live = "(not judged: no heroine)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                try
                {
                    ctl.ParryResetForTest();
                    float small = P.ParryBufferSeconds * 0.5f;
                    ctl.ParryCooldownForTest(small);
                    int p0 = ctl.ParryPresses, f0 = ctl.ParryBufferedFires;
                    ctl.ParryPressForTest();
                    bool kept = ctl.ParryBuffered && ctl.ParryPresses == p0;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (ctl.ParryPresses == p0 && Time.time - g0 < small + 0.5f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                    bool fired = ctl.ParryPresses == p0 + 1 && ctl.ParryBufferedFires == f0 + 1 && !ctl.ParryBuffered;
                    ctl.ParryResetForTest();
                    ctl.ParryCooldownForTest(Mathf.Max(0.5f, P.ParryBufferSeconds * 4f));
                    int p1 = ctl.ParryPresses;
                    ctl.ParryPressForTest();
                    bool dropped = !ctl.ParryBuffered && ctl.ParryPresses == p1;
                    liveOk = kept && fired && dropped;
                    live = $"kept={kept} fired={fired} dropped={dropped}";
                }
                finally { ctl.ParryResetForTest(); }
            }
            bool ok = rule && liveOk;
            results.Add($"COMBAT_PARRYBUFFER rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
