using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_LEVELAWE self-test: rules (the rear rises fast, holds and is gone by 0.75; the head shake comes only after
    // 0.7 and is 0 at both ends). Broadcast: a level-up at a creature's spot dazzles it and is counted; one far outside
    // its radius does nothing. Live: its face rears up close to the full angle, its head shakes both ways, and it is
    // over by its length. No creature / time paused / awe off: that part is reported, not judged.
    public static class LevelAweTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterLevelAweTest(List<string> results)
        {
            bool rule = MonsterBounce.LevelAweRear(0f) == 0f && MonsterBounce.LevelAweRear(0.75f) == 0f && MonsterBounce.LevelAweRear(0.3f) == 1f
                        && MonsterBounce.LevelAweRear(0.1f) > 0f && MonsterBounce.LevelAweRear(0.1f) < 1f
                        && MonsterBounce.LevelAweShake(0.5f, 3f) == 0f && MonsterBounce.LevelAweShake(1f, 3f) == 0f
                        && Mathf.Abs(MonsterBounce.LevelAweShake(0.775f, 3f) + 0.7071f) < 2e-3f;

            string live = "live=(not judged: no creature or time paused)"; bool liveOk = true;
            MonsterAI pick = null; MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                    if (c == null || c.IsDead || b == null || b.Profile == null || !b.Profile.LevelAweEnabled || b.Profile.LevelAweRearDeg <= 1f
                        || b.Profile.LevelAweRadius < 1f || a.Vanished || a.FrozenNow) continue;
                    pick = a; mb = b; break;
                }
            if (pick != null)
            {
                bool far = false, told = false, over = false;
                float up = 0f, rHi = 0f, rLo = 0f;
                var P = mb.Profile;
                float len = Mathf.Max(0.1f, P.LevelAweSeconds);
                try
                {
                    var t = pick.transform;
                    mb.LevelAweClearForTest();
                    int n0 = mb.LevelAwes;
                    MonsterAI.LevelAwe(t.position + t.right * (P.LevelAweRadius + 5f) + Vector3.forward * 0.01f);
                    far = mb.LevelAwes == n0;
                    int s0 = MonsterAI.LevelShows;
                    told = MonsterAI.LevelAwe(t.position) >= 1 && MonsterAI.LevelShows == s0 + 1 && mb.LevelAwes == n0 + 1;
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (mb != null && mb.LevelAweNow && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                    {
                        yield return null;
                        if (mb == null) break;
                        up = Mathf.Max(up, mb.LevelAwePitchNow);
                        rHi = Mathf.Max(rHi, mb.LevelAweRollNow); rLo = Mathf.Min(rLo, mb.LevelAweRollNow);
                    }
                    over = mb != null && !mb.LevelAweNow && Time.time - g <= len + 0.2f;
                }
                finally
                {
                    foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude)) b.LevelAweClearForTest();
                }
                if (mb == null) live = "live=(creature gone mid-test, not judged)";
                else
                {
                    bool rose = up > P.LevelAweRearDeg * 0.9f && up <= P.LevelAweRearDeg + 1e-3f;
                    float sd = P.LevelAweShakeDeg;
                    bool shook = sd <= 0.5f || P.LevelAweShakes < 1f || (rHi > sd * 0.4f && rLo < -sd * 0.4f && rHi <= sd + 1e-3f && rLo >= -sd - 1e-3f);
                    liveOk = far && told && rose && shook && over;
                    live = $"far={far} told={told} rose={rose}({up:0.0}) shook={shook}({rLo:0.0}..{rHi:0.0}) over={over}";
                }
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"MMOTION_LEVELAWE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
