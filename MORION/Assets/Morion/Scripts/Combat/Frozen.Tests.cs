using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class CombatFreezeTests
    {
        // COMBAT_FREEZE: rules (frozen only when still chilled, alive, not busy and off cooldown; a boss for a share of
        // the time; the shatter raises the hit by ShatterShare). Live on stand-ins under the map: a chilled one freezes
        // with its crystal shell grown, one that was not chilled does not; a hit shatters it for the raised damage and
        // breaks the shell, the next hit is plain, and it cannot refreeze until the cooldown is cleared; another thaws
        // when its time is up and its shell melts away. On a real creature, if one is free: frozen, it holds still.
        [AddonSelfTest]
        static IEnumerator CombatFreezeTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            bool due = Frozen.FreezeDue(true, true, true, false, 10f, 5f) && !Frozen.FreezeDue(true, false, true, false, 10f, 5f)
                       && !Frozen.FreezeDue(true, true, false, false, 10f, 5f) && !Frozen.FreezeDue(true, true, true, true, 10f, 5f)
                       && !Frozen.FreezeDue(true, true, true, false, 4f, 5f) && !Frozen.FreezeDue(false, true, true, false, 10f, 5f);
            bool secs = Mathf.Abs(Frozen.SecondsFor(1.5f, true, 0.5f) - 0.75f) < 1e-4f && Mathf.Abs(Frozen.SecondsFor(1.5f, false, 0.5f) - 1.5f) < 1e-4f;
            bool raw = Mathf.Abs(Frozen.ShatterRaw(100f, 0.5f) - 150f) < 1e-3f && Mathf.Abs(Frozen.ShatterRaw(100f, -1f) - 100f) < 1e-3f;
            bool grow = Frozen.GrowAt(0.1f, 0.2f, 0.1f) == 0f && Frozen.GrowAt(1f, 0f, 0.1f) == 1f && Frozen.GrowAt(0.05f, 0f, 0.1f) > 0.5f;
            bool rules = due && secs && raw && grow && D.FreezeEnabled && D.ShatterShare > 0f;
            string ruleText = $"due={due} secs={secs} raw={raw} grow={grow}";
            Object.Destroy(D);

            string live = "paused (not judged)"; bool liveOk = true;
            string hold = "no creature (not judged)"; bool holdOk = true;
            var hf = HitFeedback.Instance;
            if (Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen && hf != null)
            {
                var F = hf.Data;
                var ult = Morion.Player.UltimateStrike.Instance;
                float keepGauge = ult != null ? ult.Gauge : 0f;
                var aGo = new GameObject("FreezeTestA"); aGo.transform.position = new Vector3(744f, -470f, 756f);
                var a = aGo.AddComponent<Combatant>(); a.Init(1000f, 0f);
                var bGo = new GameObject("FreezeTestB"); bGo.transform.position = new Vector3(756f, -470f, 756f);
                var b = bGo.AddComponent<Combatant>(); b.Init(1000f, 0f);
                var cGo = new GameObject("FreezeTestC"); cGo.transform.position = new Vector3(750f, -470f, 744f);
                var c = cGo.AddComponent<Combatant>(); c.Init(1000f, 0f);
                Frozen real = null;
                try
                {
                    int f0 = Frozen.Freezes, s0 = Frozen.Shatters, t0 = Frozen.Thaws;
                    var fa = Frozen.TryFreeze(a, true);
                    bool notCold = Frozen.TryFreeze(c, false) == null;
                    bool froze = fa != null && fa.Holding && fa.ShellUp && fa.CrystalCount == Mathf.Clamp(F.FreezeCrystals, 1, 48)
                                 && Frozen.Freezes == f0 + 1 && notCold;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < F.FreezeGrowSeconds * 1.2f + 0.1f && Time.realtimeSinceStartup - r0 < 2f) yield return null;
                    bool grown = fa != null && fa.GrowNow > 0.9f;
                    bool again = Frozen.TryFreeze(a, true) == null;   // already frozen: no second freeze

                    float hp0 = a.HP;
                    a.TakeDamage(40f, Vector3.forward, 0f, false);
                    float hit1 = hp0 - a.HP;
                    bool shattered = Mathf.Abs(hit1 - Frozen.ShatterRaw(40f, F.ShatterShare)) < 0.05f && Frozen.Shatters == s0 + 1
                                     && fa != null && !fa.Holding && !fa.ShellUp;
                    hp0 = a.HP;
                    a.TakeDamage(40f, Vector3.forward, 0f, false);
                    bool plain = Mathf.Abs(hp0 - a.HP - 40f) < 0.05f && Frozen.Shatters == s0 + 1;
                    bool cooled = F.FreezeCooldown <= 0f || Frozen.TryFreeze(a, true) == null;
                    if (fa != null) fa.ClearCooldownForTest();
                    bool refreeze = Frozen.TryFreeze(a, true) != null;

                    var fb = Frozen.TryFreeze(b, true);
                    yield return null;
                    if (fb != null) fb.ThawNowForTest();
                    yield return null;
                    bool thawing = fb != null && !fb.Holding && fb.Thawing && Frozen.Thaws == t0 + 1;
                    g0 = Time.time; r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < F.FreezeThawSeconds + 0.15f && Time.realtimeSinceStartup - r0 < 2f) yield return null;
                    bool melted = fb != null && !fb.ShellUp && !fb.Thawing;

                    liveOk = froze && grown && again && shattered && plain && cooled && refreeze && thawing && melted;
                    live = $"froze={froze} grown={grown} again={again} shatter={shattered}({hit1:0.#}) plain={plain} cooled={cooled} refreeze={refreeze} thaw={thawing} melted={melted}";

                    // a real creature, frozen, holds still: no walking, its bounce stopped where it was
                    MonsterAI pick = null; MonsterBounce bounce = null;
                    foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                    {
                        var body = ai.GetComponent<Combatant>();
                        var mb = ai.GetComponent<MonsterBounce>();
                        if (body == null || body.IsDead || mb == null || mb.Visual == null || ai.FreezeBusy || ai.FrozenNow) continue;
                        var old = ai.GetComponent<Frozen>();
                        if (old != null) old.ClearCooldownForTest();
                        pick = ai; bounce = mb; break;
                    }
                    if (pick != null)
                    {
                        real = Frozen.TryFreeze(pick.GetComponent<Combatant>(), true);
                        yield return null;
                        Vector3 p0 = pick.transform.position, v0 = bounce.Visual.localPosition, s0v = bounce.Visual.localScale;
                        g0 = Time.time; r0 = Time.realtimeSinceStartup;
                        while (Time.time - g0 < 0.3f && Time.realtimeSinceStartup - r0 < 2f) yield return null;
                        bool frozen = real != null && pick.FrozenNow;
                        float walked = Vector3.Distance(p0, pick.transform.position);
                        bool still = (bounce.Visual.localPosition - v0).sqrMagnitude < 1e-8f && (bounce.Visual.localScale - s0v).sqrMagnitude < 1e-8f;
                        if (real != null) real.ForceThawForTest();
                        yield return null;
                        bool free = !pick.FrozenNow;
                        if (real == null || pick.GetComponent<Combatant>().IsDead) hold = "busy (not judged)";
                        else
                        {
                            holdOk = frozen && still && walked < 0.05f && free;
                            hold = $"hold frozen={frozen} still={still} walked={walked:0.###} free={free}";
                        }
                    }
                }
                finally
                {
                    if (real != null) real.ForceThawForTest();
                    Object.Destroy(aGo); Object.Destroy(bGo); Object.Destroy(cGo);
                    if (ult != null) ult.SetGaugeForTest(keepGauge);
                }
            }
            bool ok = rules && liveOk && holdOk;
            results.Add($"COMBAT_FREEZE {ruleText} {live} {hold} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
