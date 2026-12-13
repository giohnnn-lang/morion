using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_LUCKDAZE self-test: rules (the daze rises fast, dies away, is 0 at both ends). Hook (pretending the
    // wooden sword, a creature as the target): the lucky swing dazes the creature it lands on, the swings before it do
    // not. Live: a daze swings its head both ways side to side and forward-back near the set angle, and is over by its
    // duration. No heroine / no creature / time paused / luck off: that part is reported, not judged.
    public static class LuckDazeTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterLuckDazeTest(List<string> results)
        {
            bool rule = MonsterBounce.LuckDazeAmp(0f, 1.4f) == 0f && MonsterBounce.LuckDazeAmp(1.4f, 1.4f) == 0f && MonsterBounce.LuckDazeAmp(2f, 1.4f) == 0f
                        && Mathf.Abs(MonsterBounce.LuckDazeAmp(0.7f, 1.4f) - 0.5f) < 1e-3f
                        && MonsterBounce.LuckDazeAmp(0.03f, 1.4f) > 0f && MonsterBounce.LuckDazeAmp(0.03f, 1.4f) < MonsterBounce.LuckDazeAmp(0.12f, 1.4f)
                        && MonsterBounce.LuckDazeAmp(1.3f, 1.4f) < MonsterBounce.LuckDazeAmp(0.5f, 1.4f) && MonsterBounce.LuckDazeAmp(0.5f, 0f) == 0f;

            MonsterAI pick = null; MonsterBounce mb = null; Combatant body = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                    if (c == null || c.IsDead || b == null || b.Profile == null || !b.Profile.LuckDazeEnabled || b.Profile.LuckDazeDeg <= 1f
                        || b.Profile.LuckDazeDuration < 0.3f || a.Vanished || a.FrozenNow) continue;
                    pick = a; mb = b; body = c; break;
                }

            string hook = "hook=(not judged: no heroine or creature)"; bool hookOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && pick != null && (!ctl.NoviceEnabledForTest || ctl.NoviceEveryForTest < 2)) hook = "hook=(not judged: novice luck off)";
            else if (ctl != null && pick != null)
            {
                var woodD = ScriptableObject.CreateInstance<ItemData>(); woodD.Id = "novice_sword"; woodD.Rarity = Rarity.Common; woodD.Slot = ItemSlot.Weapon;
                bool quiet = false, dazed = false;
                try
                {
                    WeaponSlash.UseOverrideForTest = true;
                    WeaponSlash.OverrideForTest = new ItemInstance(woodD, 50, 0);
                    ctl.NoviceClearForTest(); mb.LuckDazeClearForTest();
                    int d0 = mb.LuckDazes;
                    for (int i = 0; i < ctl.NoviceEveryForTest - 1; i++) { ctl.NoviceRawForTest(100f); ctl.NoviceHitForTest(body, 10f); }
                    quiet = mb.LuckDazes == d0;
                    ctl.NoviceRawForTest(100f); ctl.NoviceHitForTest(body, 10f);   // the lucky one
                    dazed = mb.LuckDazes == d0 + 1;
                }
                finally
                {
                    WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                    if (ctl != null) ctl.NoviceClearForTest();
                    if (mb != null) mb.LuckDazeClearForTest();
                    Object.Destroy(woodD);
                }
                hookOk = quiet && dazed;
                hook = $"quiet={quiet} dazed={dazed}";
            }

            string live = "live=(not judged: no creature or time paused)"; bool liveOk = true;
            if (pick != null && mb != null)
            {
                bool started = false, over = false;
                float rHi = 0f, rLo = 0f, pHi = 0f, pLo = 0f;
                float dur = Mathf.Max(0.05f, mb.Profile.LuckDazeDuration);
                try
                {
                    mb.LuckDazeClearForTest();
                    started = mb.LuckDaze();
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (mb != null && mb.LuckDazed && Time.time - g < dur + 0.5f && Time.realtimeSinceStartup - r < dur + 5f)
                    {
                        yield return null;
                        if (mb == null) break;
                        rHi = Mathf.Max(rHi, mb.LuckDazeRollNow); rLo = Mathf.Min(rLo, mb.LuckDazeRollNow);
                        pHi = Mathf.Max(pHi, mb.LuckDazePitchNow); pLo = Mathf.Min(pLo, mb.LuckDazePitchNow);
                    }
                    over = mb != null && !mb.LuckDazed && Time.time - g <= dur + 0.2f;
                }
                finally { if (mb != null) mb.LuckDazeClearForTest(); }
                if (mb == null) live = "live=(creature gone mid-test, not judged)";
                else
                {
                    var P = mb.Profile;
                    float deg = P.LuckDazeDeg, pdeg = deg * Mathf.Clamp01(P.LuckDazePitchShare);
                    bool roll = rHi > deg * 0.3f && rLo < -deg * 0.3f && rHi <= deg + 1e-3f && rLo >= -deg - 1e-3f;
                    bool pitch = pdeg <= 0.5f || P.LuckDazeTurns <= 0f || (pHi > pdeg * 0.3f && pLo < -pdeg * 0.3f && pHi <= pdeg + 1e-3f);
                    liveOk = started && roll && pitch && over;
                    live = $"started={started} roll={roll}({rLo:0.0}..{rHi:0.0}) pitch={pitch}({pLo:0.0}..{pHi:0.0}) over={over}";
                }
            }
            yield return null;
            bool ok = rule && hookOk && liveOk;
            results.Add($"MMOTION_LUCKDAZE rule={rule} {hook} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
