using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_RAGECHEER self-test: rules (whole hops, each grounded at its ends; the look up rises by 0.15, holds and
    // is gone at 1; the wiggle swings both ways; the roar's delay grows with distance and is capped). Broadcast: a roar
    // beside a small creature is heard and counted; one far outside its radius is not. Hook: a boss forced into its
    // second wind rallies once (then calmed again). Live: it waits for the roar, then hops close to the full height,
    // tips its face up, wiggles both ways, and is over in time. No creature / boss / time paused / cheer off: that
    // part is reported, not judged.
    public static class RageCheerTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterRageCheerTest(List<string> results)
        {
            bool rule = MonsterBounce.RageCheerHopCount(2.6f) == 3 && MonsterBounce.RageCheerHopCount(0f) == 1
                        && MonsterBounce.RageCheerHop(0f, 3f) == 0f && MonsterBounce.RageCheerHop(1f, 3f) == 0f
                        && Mathf.Abs(MonsterBounce.RageCheerHop(1f / 6f, 3f) - 1f) < 1e-4f
                        && MonsterBounce.RageCheerHop(1f / 3f, 3f) < 1e-3f
                        && MonsterBounce.RageCheerLook(0f) == 0f && MonsterBounce.RageCheerLook(1f) == 0f
                        && Mathf.Abs(MonsterBounce.RageCheerLook(0.5f) - 1f) < 1e-4f
                        && MonsterBounce.RageCheerLook(0.07f) > 0f && MonsterBounce.RageCheerLook(0.07f) < 1f
                        && MonsterBounce.RageCheerWiggle(0f, 3f) == 0f && MonsterBounce.RageCheerWiggle(1f, 3f) == 0f
                        && Mathf.Abs(MonsterBounce.RageCheerWiggle(0.5f, 3f) + 1f) < 1e-4f
                        && Mathf.Abs(MonsterBounce.RageCheerWiggle(1f / 6f, 3f) - 0.5f) < 1e-4f
                        && Mathf.Abs(MonsterBounce.RageCheerDelay(4f, 8f, 1f) - 0.5f) < 1e-4f
                        && Mathf.Abs(MonsterBounce.RageCheerDelay(40f, 8f, 1f) - 1f) < 1e-4f;

            // hook: a boss forced into its second wind rallies the small ones once
            string hook = "hook=(not judged: no boss)"; bool hookOk = true;
            MonsterAI boss = null;
            foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                var c = a.GetComponent<Combatant>();
                if (c == null || c.IsDead || a.Vanished || a.Enraged || a.GetComponent<BossPulse>() == null || a.Motion == null) continue;
                boss = a; break;
            }
            if (boss != null)
            {
                int r0 = MonsterAI.RageRallies;
                try { boss.ForceEnrageForTest(); hookOk = MonsterAI.RageRallies == r0 + 1; }
                finally
                {
                    if (boss != null) boss.CalmForTest();
                    foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude)) b.RageCheerClearForTest();
                }
                hook = $"hook={hookOk}";
            }

            string live = "live=(not judged: no creature or time paused)"; bool liveOk = true;
            MonsterAI pick = null; MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                    if (c == null || c.IsDead || b == null || b.Profile == null || !b.Profile.RageCheerEnabled || b.Profile.RageCheerHeight < 0.05f
                        || b.Profile.RageCheerRadius < 3f || a.Vanished || a.FrozenNow || a.Heavy || a.IsElite || a.GetComponent<BossPulse>() != null) continue;
                    pick = a; mb = b; break;
                }
            if (pick != null)
            {
                bool far = false, told = false, waited = false, over = false;
                float lift = 0f, look = 0f, wl = 0f, wr = 0f, firstAt = -1f;
                var P = mb.Profile;
                float len = Mathf.Max(0.1f, P.RageCheerSeconds);
                float wait = MonsterBounce.RageCheerDelay(2f, P.RageCheerRingSpeed, P.RageCheerMaxWait);
                try
                {
                    var t = pick.transform;
                    foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude)) b.RageCheerClearForTest();
                    int n0 = mb.RageCheers;
                    MonsterAI.RageCheerAround(t.position + Vector3.right * (P.RageCheerRadius + 5f), null);
                    far = mb.RageCheers == n0;
                    foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude)) b.RageCheerClearForTest();
                    int r0 = MonsterAI.RageRallies;
                    told = MonsterAI.RageCheerAround(t.position + Vector3.forward * 2f, null) >= 1 && MonsterAI.RageRallies == r0 + 1 && mb.RageCheers == n0 + 1;
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (mb != null && mb.RageCheerNow && Time.time - g < wait + len + 0.5f && Time.realtimeSinceStartup - r < wait + len + 5f)
                    {
                        yield return null;
                        if (mb == null) break;
                        if (firstAt < 0f && mb.RageCheerLookNow > 0.01f) firstAt = Time.time - g;
                        lift = Mathf.Max(lift, mb.RageCheerLiftNow);
                        look = Mathf.Max(look, mb.RageCheerLookNow);
                        wl = Mathf.Max(wl, mb.RageCheerWiggleNow); wr = Mathf.Min(wr, mb.RageCheerWiggleNow);
                    }
                    waited = firstAt >= wait - 0.02f;
                    over = mb != null && !mb.RageCheerNow && Time.time - g <= wait + len + 0.25f;
                }
                finally
                {
                    foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude)) b.RageCheerClearForTest();
                }
                if (mb == null) live = "live=(creature gone mid-test, not judged)";
                else
                {
                    bool hopped = lift > P.RageCheerHeight * 0.85f && lift <= P.RageCheerHeight + 1e-3f;
                    bool looked = P.RageCheerLookUpDeg <= 0.5f || (look > P.RageCheerLookUpDeg * 0.9f && look <= P.RageCheerLookUpDeg + 1e-3f);
                    bool wiggled = P.RageCheerWiggleDeg <= 0.5f || (wl > P.RageCheerWiggleDeg * 0.5f && wr < -P.RageCheerWiggleDeg * 0.5f);
                    liveOk = far && told && waited && hopped && looked && wiggled && over;
                    live = $"far={far} told={told} waited={waited}({firstAt:0.00}>={wait:0.00}) hopped={hopped}({lift:0.00}) looked={looked}({look:0.0}) wiggled={wiggled}({wr:0.0}..{wl:0.0}) over={over}";
                }
            }
            yield return null;
            bool ok = rule && hookOk && liveOk;
            results.Add($"MMOTION_RAGECHEER rule={rule} {hook} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
