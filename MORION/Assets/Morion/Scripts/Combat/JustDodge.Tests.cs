using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class CombatJustDodgeTests
    {
        // COMBAT_JUSTDODGE: rules (perfect only while dodging and within JustWindow of the dodge starting; the slow
        // holds JustSlowScale, eases back and ends at 1; the counter multiplies only when ready). Live, on stand-ins
        // under the map: a bite reaching a stand-in heroine late in her evade is still dodged but not perfect; one right
        // after her evade opens is perfect (counted, the world slows to JustSlowScale, then back to 1); her next hit on
        // a stand-in monster lands at JustBonusMul and uses the counter up, the hit after that is normal. Time it
        // cannot own (pause, hit stop, ultimate) is reported, not judged.
        [AddonSelfTest]
        static IEnumerator CombatJustDodgeTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            bool just = JustDodge.IsJust(0f, D.JustWindow, true) && JustDodge.IsJust(D.JustWindow * 0.9f, D.JustWindow, true)
                        && !JustDodge.IsJust(D.JustWindow * 1.1f, D.JustWindow, true) && !JustDodge.IsJust(0.01f, D.JustWindow, false)
                        && !JustDodge.IsJust(-0.01f, D.JustWindow, true);
            float h = D.JustSlowHold, e = D.JustSlowEase, sc = D.JustSlowScale;
            bool slow = Mathf.Abs(JustDodge.SlowAt(-0.1f, sc, h, e) - 1f) < 1e-4f && Mathf.Abs(JustDodge.SlowAt(0f, sc, h, e) - sc) < 1e-4f
                        && Mathf.Abs(JustDodge.SlowAt(h * 0.9f, sc, h, e) - sc) < 1e-4f
                        && JustDodge.SlowAt(h + e * 0.5f, sc, h, e) > sc && JustDodge.SlowAt(h + e * 0.5f, sc, h, e) < 1f
                        && Mathf.Abs(JustDodge.SlowAt(h + e + 0.01f, sc, h, e) - 1f) < 1e-4f && sc < 1f;
            bool bonus = Mathf.Abs(JustDodge.BonusDamage(10f, true, D.JustBonusMul, out bool c1) - 10f * D.JustBonusMul) < 1e-4f && c1
                         && Mathf.Abs(JustDodge.BonusDamage(10f, false, D.JustBonusMul, out bool c2) - 10f) < 1e-4f && !c2;
            bool rules = just && slow && bonus && D.JustEnabled;
            string ruleText = $"just={just} slow={slow} bonus={bonus}";
            Object.Destroy(D);

            string live = "paused (not judged)"; bool liveOk = true;
            var hf = HitFeedback.Instance;
            if (Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen && hf != null)
            {
                var F = hf.Data;
                var ult = Morion.Player.UltimateStrike.Instance;
                float keepGauge = ult != null ? ult.Gauge : 0f;
                var herGo = new GameObject("JustDodgeTestHer");
                herGo.transform.position = new Vector3(745f, -470f, 745f);
                var her = herGo.AddComponent<Combatant>(); her.IsPlayer = true; her.Init(1000f, 0f);
                var foeGo = new GameObject("JustDodgeTestFoe");
                foeGo.transform.position = new Vector3(755f, -470f, 755f);
                var foe = foeGo.AddComponent<Combatant>(); foe.Init(1000f, 0f);
                JustDodge.ForceForTest = true;
                try
                {
                    // late in the evade: dodged, not perfect
                    int p0 = JustDodge.Perfects;
                    her.Evade(1f);
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < F.JustWindow * 1.5f + 0.05f && Time.realtimeSinceStartup - r0 < 2f) yield return null;
                    bool lateDodged = her.TryEvade();
                    bool lateNotPerfect = JustDodge.Perfects == p0;
                    her.EndEvade();
                    yield return null;

                    // right after the evade opens: perfect
                    her.Evade(1f);
                    bool dodged = her.TryEvade();
                    bool perfect = JustDodge.Perfects == p0 + 1 && JustDodge.Instance != null && JustDodge.Instance.BonusReady;
                    yield return null; yield return null;
                    var J = JustDodge.Instance;
                    float total = F.JustSlowHold + F.JustSlowEase;
                    bool owned = !Morion.PauseMenu.IsOpen && Time.realtimeSinceStartup >= hf.HitStopEndRealtime
                                 && (ult == null || ult.Now == Morion.Player.UltimateStrike.Phase.Ready);
                    bool slowed = J != null && J.Slowing && Mathf.Abs(Time.timeScale - F.JustSlowScale) < 0.05f;
                    float w0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - w0 < total + 0.3f) yield return null;
                    bool back = J != null && !J.Slowing && Mathf.Abs(Time.timeScale - 1f) < 1e-3f;
                    her.EndEvade();

                    // her counter: next hit times JustBonusMul, then normal
                    int k0 = JustDodge.Counters;
                    float hp0 = foe.HP;
                    foe.TakeDamage(100f, Vector3.forward, 0f, false);
                    float first = hp0 - foe.HP;
                    float hp1 = foe.HP;
                    foe.TakeDamage(100f, Vector3.forward, 0f, false);
                    float second = hp1 - foe.HP;
                    bool counter = Mathf.Abs(first - 100f * F.JustBonusMul) < 0.5f && Mathf.Abs(second - 100f) < 0.5f
                                   && JustDodge.Counters == k0 + 1 && !J.BonusReady;
                    string slowText = owned ? $"slowed={slowed} back={back}" : "time held elsewhere (slow not judged)";
                    bool slowOk = !owned || (slowed && back);
                    liveOk = lateDodged && lateNotPerfect && dodged && perfect && slowOk && counter;
                    live = $"late={lateDodged}/{lateNotPerfect} perfect={dodged}/{perfect} {slowText} counter={first:0}/{second:0} ({counter})";
                }
                finally
                {
                    JustDodge.ForceForTest = false;
                    if (JustDodge.Instance != null) JustDodge.Instance.ClearForTest();
                    Object.Destroy(herGo); Object.Destroy(foeGo);
                    if (ult != null) ult.SetGaugeForTest(keepGauge);
                }
            }
            bool ok = rules && liveOk;
            results.Add($"COMBAT_JUSTDODGE {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
