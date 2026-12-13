using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class JustParryTests
    {
        // COMBAT_JUSTPARRY: rules (just only with the window open and a fresh raise; an end time stretches from now and
        // never shrinks). Live on her: a catch right at the raise is just ("완벽!" word, counted, a little more gauge);
        // a catch late in the window is a plain parry. Live on a creature: a just parry stretches its opening to her
        // counter. Her parry state, facing and gauge, and the creature's opening, go back after.
        [AddonSelfTest]
        static IEnumerator JustParryTest(List<string> results)
        {
            bool hit = PlayerController.JustParryHit(true, true, 0.05f, 0.09f) && !PlayerController.JustParryHit(true, true, 0.12f, 0.09f)
                       && !PlayerController.JustParryHit(true, false, 0.01f, 0.09f) && !PlayerController.JustParryHit(false, true, 0.01f, 0.09f);
            bool stretch = Mathf.Abs(MonsterAI.JustStretchUntil(11f, 10f, 1.5f) - 11.5f) < 1e-4f && MonsterAI.JustStretchUntil(9f, 10f, 2f) == 9f
                           && Mathf.Abs(MonsterAI.JustStretchUntil(11f, 10f, 0.5f) - 11f) < 1e-4f;
            bool rules = hit && stretch;

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            var her = ctl != null ? ctl.GetComponent<Combatant>() : null;
            if (ctl == null || P == null || !P.ParryEnabled || !P.JustParryEnabled || her == null || her.IsDead) live = "(not judged: no heroine)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "(not judged: paused)";
            else
            {
                var ult = UltimateStrike.Instance;
                float g0 = ult != null ? ult.Gauge : -1f;
                Quaternion rot = ctl.transform.rotation;
                Vector3 front = ctl.transform.position + ctl.transform.forward * 1.5f;
                MonsterAI pick = null;
                Quaternion pickRot = Quaternion.identity;
                try
                {
                    ctl.ParryChainResetForTest();
                    ctl.ParryResetForTest();
                    if (ult != null && ult.Now == UltimateStrike.Phase.Ready) ult.SetGaugeForTest(0f);
                    int j0 = ctl.JustParries;
                    ctl.JustParryRaiseForTest(Mathf.Max(0f, P.JustParrySeconds * 0.3f));
                    float a0 = ult != null ? ult.Gauge : 0f;
                    ctl.ParryLanded(front);
                    bool gaugeOk = ult == null || ult.Now != UltimateStrike.Phase.Ready || P.JustParryUltBonus <= 0f || ult.Gauge > a0 + ctl.LastParryFeed + P.JustParryUltBonus * 0.5f;
                    bool just = ctl.LastParryJust && ctl.JustParries == j0 + 1 && (string.IsNullOrEmpty(P.JustParryText) || ctl.LastParryWord.StartsWith(P.JustParryText)) && gaugeOk;
                    ctl.ParryChainResetForTest();
                    ctl.JustParryRaiseForTest(P.JustParrySeconds + 0.08f);
                    ctl.ParryLanded(front);
                    bool plain = !ctl.LastParryJust && ctl.JustParries == j0 + 1 && ctl.LastParryWord == P.ParryText;

                    string side = "no creature (not judged)"; bool sideOk = true;
                    foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                    {
                        if (!ai.RunsForTest || ai.Heavy || ai.Motion == null || !ai.Motion.RiposteEnabled || ai.Motion.RiposteSeconds <= 0.05f || ai.ParryExposed) continue;
                        pick = ai; break;
                    }
                    if (pick != null)
                    {
                        pickRot = pick.transform.rotation;   // a just parry also spins it (MonsterAI.JustSpin)
                        float len = pick.Motion.RiposteSeconds;
                        pick.RiposteOpenForTest(len);
                        pick.JustParryStretchForTest();
                        float want = len * Mathf.Max(1f, pick.Motion.JustParryStretch);
                        sideOk = pick.ParryExposed && Mathf.Abs(pick.RiposteWindowLen - want) < 0.05f;
                        side = $"open={pick.RiposteWindowLen:0.##}/{want:0.##}";
                    }
                    liveOk = just && plain && sideOk;
                    live = $"just={just}({ctl.LastParryWord}) plain={plain} {side}";
                }
                finally
                {
                    ctl.ParryChainResetForTest();
                    ctl.ParryResetForTest();
                    ctl.transform.rotation = rot;
                    if (g0 >= 0f && ult != null) ult.SetGaugeForTest(g0);
                    if (pick != null) { pick.JustSpinStopForTest(); pick.ParryClearForTest(); pick.transform.rotation = pickRot; }
                }
            }
            bool ok = rules && liveOk;
            results.Add($"COMBAT_JUSTPARRY hit={hit} stretch={stretch} {live} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
