using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class CombatSteamTests
    {
        // COMBAT_STEAM: rules (a burst only on a living chilled creature, its damage a share of the fireball's hit,
        // at least 1). Live on stand-ins under the map: a burst hits for that share, puffs steam and counts; a burning
        // stand-in doused by the nova stops burning (no more ticks) and puffs; one that is not burning is left alone.
        [AddonSelfTest]
        static IEnumerator CombatSteamTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            bool due = Steam.BurstDue(true, 0.5f, true) && !Steam.BurstDue(true, 0f, true) && !Steam.BurstDue(true, 1f, false)
                       && !Steam.BurstDue(false, 1f, true);
            bool dmg = Mathf.Abs(Steam.BurstDamage(50f, D.SteamBurstShare) - 50f * D.SteamBurstShare) < 1e-3f && Steam.BurstDamage(0.1f, D.SteamBurstShare) == 1f;
            bool rules = due && dmg && D.SteamEnabled;
            string ruleText = $"due={due} dmg={dmg}";
            Object.Destroy(D);

            string live = "paused (not judged)"; bool liveOk = true;
            var hf = HitFeedback.Instance;
            // a hit stop or the ultimate's slow-down left by the test before can still hold time: wait it out (up to 3 s)
            float wait0 = Time.realtimeSinceStartup;
            while ((Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) && Time.realtimeSinceStartup - wait0 < 3f) yield return null;
            if (Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen && hf != null)
            {
                var F = hf.Data;
                var ult = Morion.Player.UltimateStrike.Instance;
                float keepGauge = ult != null ? ult.Gauge : 0f;
                var aGo = new GameObject("SteamTestA"); aGo.transform.position = new Vector3(744f, -470f, 756f);
                var a = aGo.AddComponent<Combatant>(); a.Init(1000f, 0f);
                var bGo = new GameObject("SteamTestB"); bGo.transform.position = new Vector3(756f, -470f, 756f);
                var b = bGo.AddComponent<Combatant>(); b.Init(1000f, 0f);
                var cGo = new GameObject("SteamTestC"); cGo.transform.position = new Vector3(750f, -470f, 744f);
                var c = cGo.AddComponent<Combatant>(); c.Init(1000f, 0f);
                try
                {
                    int s0 = Steam.Bursts, p0 = Steam.PuffsMade, d0 = Steam.Douses;
                    Steam.Burst(a, 50f, F);
                    float lostA = 1000f - a.HP;
                    bool burst = Steam.Bursts == s0 + 1 && Mathf.Abs(lostA - Steam.BurstDamage(50f, F.SteamBurstShare)) < 0.05f
                                 && (F.SteamBurstPuffs <= 0 || Steam.PuffsMade > p0);
                    var burn = Burning.Ignite(b, 50f);
                    bool doused = burn != null && Steam.TryDouse(b) && !burn.Lit && Steam.Douses == d0 + 1;
                    bool leftAlone = !Steam.TryDouse(c) && Steam.Douses == d0 + 1;
                    float hpB = b.HP;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < F.BurnEvery * 2.5f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                    bool noTicks = Mathf.Abs(b.HP - hpB) < 1e-4f;
                    liveOk = burst && doused && leftAlone && noTicks;
                    live = $"burst={burst}({lostA:0.#}) doused={doused} alone={leftAlone} noTicks={noTicks}";
                }
                finally
                {
                    Object.Destroy(aGo); Object.Destroy(bGo); Object.Destroy(cGo);
                    if (ult != null) ult.SetGaugeForTest(keepGauge);
                }
            }
            bool ok = rules && liveOk;
            results.Add($"COMBAT_STEAM {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
