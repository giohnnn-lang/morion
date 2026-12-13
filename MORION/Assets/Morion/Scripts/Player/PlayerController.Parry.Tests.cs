using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class ParryTests
    {
        // COMBAT_PARRY: rule (a press opens only when ready and alive). Live on her: a press opens the window, which
        // closes by itself after ParryWindow and waits out the cooldown. Then, with her blade held up by the test, a
        // real creature set beside her bites: the bite is turned aside (she loses no health), the creature reels and
        // is shoved away, and the button comes back.
        [AddonSelfTest]
        static IEnumerator ParryTest(List<string> results)
        {
            bool rule = PlayerController.ParryOpens(true, 0f, false) && !PlayerController.ParryOpens(true, 0.2f, false)
                        && !PlayerController.ParryOpens(false, 0f, false) && !PlayerController.ParryOpens(true, 0f, true);

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            var her = ctl != null ? ctl.GetComponent<Combatant>() : null;
            if (ctl != null && P != null && P.ParryEnabled && her != null && !her.IsDead && Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen)
            {
                MonsterAI pick = null;
                Vector3 home = Vector3.zero; Quaternion rot = Quaternion.identity; bool aware = false;
                float ult0 = UltimateStrike.Instance != null ? UltimateStrike.Instance.Gauge : -1f;   // PlayerController.ParryGain feeds it
                try
                {
                    // the window on its own
                    ctl.ParryResetForTest();
                    int p0 = ctl.ParryPresses;
                    ctl.ParryPressForTest();
                    bool opened = ctl.ParryActive && ctl.ParryPresses == p0 + 1;
                    ctl.ParryPressForTest();
                    bool waits = ctl.ParryPresses == p0 + 1;   // a second press inside the cooldown does nothing
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (ctl.ParryActive && Time.time - g0 < P.ParryWindow + 0.5f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                    bool closed = !ctl.ParryActive;
                    bool window = opened && waits && closed;

                    foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                    {
                        if (!ai.RunsForTest || ai.Heavy || ai.FreezeBusy || ai.FrozenNow || ai.Launching || ai.Dreading || ai.Motion == null || ai.Data == null) continue;
                        pick = ai; break;
                    }
                    if (pick == null) { liveOk = window; live = $"window={window} no creature (bite not judged)"; }
                    else
                    {
                        home = pick.transform.position; rot = pick.transform.rotation; aware = pick.AwareForTest;
                        ctl.ParryResetForTest();
                        ctl.ParryHoldForTest = true;
                        Vector3 side = home - ctl.transform.position; side.y = 0f;
                        if (side.sqrMagnitude < 0.01f) side = Vector3.forward;
                        pick.ResetForTest(ctl.transform.position + side.normalized * Mathf.Max(0.6f, pick.Data.AttackRange * 0.6f), true);
                        float hp0 = her.HP;
                        int pr0 = pick.Parried, pp0 = ctl.Parries, bl0 = pick.BitesLanded;
                        pick.ForceBiteForTest();
                        g0 = Time.time; r0 = Time.realtimeSinceStartup;
                        while (pick.Parried == pr0 && pick.BitesLanded == bl0 && Time.time - g0 < 2f && Time.realtimeSinceStartup - r0 < 5f && pick.RunsForTest) yield return null;
                        bool turned = pick.Parried == pr0 + 1 && ctl.Parries == pp0 + 1 && pick.BitesLanded == bl0;
                        bool unhurt = her.HP >= hp0 - 1e-3f;
                        bool reels = pick.Staggered;
                        var body = pick.GetComponent<Combatant>();
                        Vector3 kv = body != null ? body.KnockVelocity : Vector3.zero; kv.y = 0f;
                        Vector3 away = pick.transform.position - ctl.transform.position; away.y = 0f;
                        bool shoved = P != null && kv.sqrMagnitude > 0.01f && Vector3.Dot(kv.normalized, away.normalized) > 0.5f;
                        bool back = ctl.ParryCooldownLeft <= P.ParryCooldown * (1f - P.ParryRefund) + 1e-3f;
                        if (pick.Parried == pr0 && pick.BitesLanded == bl0) live = $"window={window} bite never came (not judged)";
                        else
                        {
                            liveOk = window && turned && unhurt && reels && shoved && back;
                            live = $"window={window} turned={turned} unhurt={unhurt} reels={reels} shoved={shoved} back={back}";
                        }
                    }
                }
                finally
                {
                    ctl.ParryResetForTest();
                    if (ult0 >= 0f && UltimateStrike.Instance != null) UltimateStrike.Instance.SetGaugeForTest(ult0);
                    if (pick != null) { pick.ParryClearForTest(); pick.ResetForTest(home, aware); pick.transform.rotation = rot; }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"COMBAT_PARRY rule={rule} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
