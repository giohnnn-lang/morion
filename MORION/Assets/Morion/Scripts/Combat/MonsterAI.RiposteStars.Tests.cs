using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class RiposteStarsTests
    {
        // MMOTION_RIPOSTESTARS: rule (on + stars + none circling → show). On a real creature opened as if just
        // parried: one ring appears over it; it stays while the opening holds; opening it again adds no second ring;
        // once the opening closes the ring fades and is gone. The creature is put back after.
        [AddonSelfTest]
        static IEnumerator RiposteStarsTest(List<string> results)
        {
            bool rule = MonsterAI.RiposteStarsDue(true, 3, false) && !MonsterAI.RiposteStarsDue(false, 3, false)
                && !MonsterAI.RiposteStarsDue(true, 0, false) && !MonsterAI.RiposteStarsDue(true, 3, true);

            string live = "no creature (not judged)"; bool liveOk = true;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    var M = ai.Motion;
                    if (!ai.RunsForTest || ai.DizzyExposed || ai.KnockLying || ai.BreakGroggy || M == null) continue;
                    if (!M.RiposteEnabled || !M.RiposteStars || M.DizzyStarCount <= 0 || M.RiposteSeconds < 0.3f) continue;
                    var b = ai.GetComponent<Combatant>();
                    if (b == null || b.IsDead) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    Vector3 home = pick.transform.position; bool aware = pick.AwareForTest;
                    DizzyStars s = null;
                    try
                    {
                        int n0 = pick.RiposteStarsShown, all0 = DizzyStars.Shown;
                        pick.OpenRiposteForTest();
                        s = DizzyStars.Current;
                        bool shown = pick.RiposteStarsShown == n0 + 1 && DizzyStars.Shown == all0 + 1 && s != null && s.Over == pick;

                        float t0 = Time.realtimeSinceStartup;
                        while (Time.realtimeSinceStartup - t0 < 0.25f) yield return null;
                        bool held = s != null && pick.ParryExposed && s.Fade > 0.5f;

                        pick.OpenRiposteForTest();
                        bool single = pick.RiposteStarsShown == n0 + 1 && DizzyStars.Shown == all0 + 1;

                        pick.RiposteClearForTest();
                        t0 = Time.realtimeSinceStartup;
                        while (s != null && Time.realtimeSinceStartup - t0 < 2f) yield return null;
                        bool gone = s == null;

                        liveOk = shown && held && single && gone;
                        live = $"live {pick.name} shown={shown} held={held} single={single} gone={gone}";
                    }
                    finally
                    {
                        pick.RiposteClearForTest();
                        if (s != null) Object.Destroy(s.gameObject);
                        pick.ResetForTest(home, aware);
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_RIPOSTESTARS rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
