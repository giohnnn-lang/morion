using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class StatusPipsTests
    {
        // UI_STATUSPIPS: rules (the mask holds one bit per status; the chill pip drains with the time left; pips line
        // up leftward from the bar). Live, on a real monster with its bar shown by the test and a chill set by the
        // test: the bar shows the chill pip and stays up past its normal hold and fade; with the chill taken off the
        // pip goes. The monster's slow is put back and its bar released.
        [AddonSelfTest]
        static IEnumerator StatusPipsTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool mask = MonsterBars.StatusMaskFor(true, false, false) == MonsterBars.StatusBurn
                        && MonsterBars.StatusMaskFor(false, true, true) == (MonsterBars.StatusChill | MonsterBars.StatusFrozen)
                        && MonsterBars.StatusMaskFor(false, false, false) == 0;
            bool chill = Mathf.Abs(MonsterBars.ChillLeft01(11.5f, 10f, 3f) - 0.5f) < 1e-4f && MonsterBars.ChillLeft01(20f, 10f, 3f) == 1f
                         && MonsterBars.ChillLeft01(9f, 10f, 3f) == 0f;
            bool lay = MonsterBars.PipX(0, 10f, 2f) < 0f && MonsterBars.PipX(1, 10f, 2f) < MonsterBars.PipX(0, 10f, 2f)
                       && Mathf.Abs(MonsterBars.PipX(0, 10f, 2f) - MonsterBars.PipX(1, 10f, 2f) - 12f) < 1e-4f;
            bool rules = mask && chill && lay;

            string live = "(not judged)"; bool liveOk = true;
            var bars = MonsterBars.Instance;
            if (L.MonsterBarsEnabled && L.StatusPipsEnabled && bars != null && Time.timeScale >= 0.05f && !PauseMenu.IsOpen)
            {
                MonsterAI pick = null; Combatant c = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (ai.Data == null || ai.Data.XPReward >= 100 || ai.FrozenNow || !ai.gameObject.activeInHierarchy) continue;
                    var cc = ai.GetComponent<Combatant>();
                    if (cc == null || cc.IsDead || bars.TryGet(cc, out _, out _, out _)) continue;
                    var burn = ai.GetComponent<Burning>();
                    if (burn != null && burn.Lit) continue;
                    pick = ai; c = cc; break;
                }
                if (pick != null)
                {
                    float sf0 = pick.SlowFactor, su0 = pick.SlowUntil;
                    try
                    {
                        float keep = Mathf.Max(0f, L.MonsterBarHold) + Mathf.Max(0.05f, L.MonsterBarFade) + 0.4f;
                        pick.SlowFactor = 0.5f; pick.SlowUntil = Time.time + keep + 2f;
                        bars.ShowForTest(c);
                        yield return null; yield return null;
                        bool shows = (bars.StatusOf(c, out _) & MonsterBars.StatusChill) != 0;
                        float r0 = Time.realtimeSinceStartup;
                        while (Time.realtimeSinceStartup - r0 < keep) yield return null;
                        bool kept = !L.StatusKeepsBar || bars.TryGet(c, out _, out _, out _);
                        pick.SlowFactor = sf0; pick.SlowUntil = Mathf.Min(su0, Time.time - 0.01f);
                        yield return null; yield return null;
                        bool cleared = (bars.StatusOf(c, out _) & MonsterBars.StatusChill) == 0;
                        liveOk = shows && kept && cleared;
                        live = $"shows={shows} kept={kept} cleared={cleared}";
                    }
                    finally
                    {
                        pick.SlowFactor = sf0; pick.SlowUntil = su0;
                        bars.HideForTest(c);
                    }
                }
            }
            bool ok = rules && liveOk;
            results.Add($"UI_STATUSPIPS mask={mask} chill={chill} lay={lay} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
