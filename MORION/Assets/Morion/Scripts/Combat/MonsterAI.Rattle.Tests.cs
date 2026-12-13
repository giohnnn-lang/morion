using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class RattleTests
    {
        // MMOTION_RATTLE: rule (inside the window rattles, past it or when off does not). Live, on a real creature:
        // one parry alone leaves it steady; a second straight after rattles it, its next bite waits the extra time,
        // and nervous drops flick off its head while it lasts. It is put back steady after.
        [AddonSelfTest]
        static IEnumerator RattleTest(List<string> results)
        {
            bool rule = MonsterAI.RattleDue(true, 1f, 3f) && !MonsterAI.RattleDue(true, 4f, 3f) && !MonsterAI.RattleDue(false, 1f, 3f)
                        && !MonsterAI.RattleDue(true, -1f, 3f);

            string live = "no creature (not judged)"; bool liveOk = true;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    var M = ai.Motion;
                    if (!ai.RunsForTest || ai.Heavy || ai.FrozenNow || M == null || !M.RattleEnabled || M.RattleSeconds < 0.5f || M.RattleWindow <= 0f) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    var M = pick.Motion;
                    try
                    {
                        pick.RattleClearForTest();
                        int r0 = pick.Rattles, d0 = pick.RattleDrops;
                        pick.RattleNoteForTest();
                        bool steady = !pick.Rattled && pick.Rattles == r0;
                        pick.RattleNoteForTest();
                        bool rattled = pick.Rattled && pick.Rattles == r0 + 1;
                        bool waits = pick.AttackCdForTest >= M.AttackCooldown + Mathf.Max(0f, M.RattleExtraCooldown) - 0.05f;
                        float g0 = Time.time, t0 = Time.realtimeSinceStartup;
                        while (pick.RattleDrops == d0 && Time.time - g0 < M.RattleDropEvery + 0.3f && Time.realtimeSinceStartup - t0 < 3f) yield return null;
                        bool drops = M.RattleDropSparks <= 0 || HitFeedback.Instance == null || pick.RattleDrops > d0;
                        liveOk = steady && rattled && waits && drops;
                        live = $"live {pick.name} steady={steady} rattled={rattled} waits={waits} drops={drops}";
                    }
                    finally { pick.RattleClearForTest(); }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_RATTLE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
