using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterKnockdownTests
    {
        // MMOTION_ULTKNOCKDOWN: rules (at rest at the start and the end; flat on its back when the fall ends; lying there
        // it stays near flat while its legs kick; it hops as it gets up; the length adds up). Live on a real creature
        // that is not the boss: the ultimate's blow on it (UltimateStrike's per-foe strike, the same call the bloom
        // makes) knocks it down; it shows pose 21, tips over past most of the fall, puffs dust as it lands, gets dizzy
        // stars if its profile has them, stays where it is, gets up by itself, and cannot go down again at once. It is
        // put back where it was. Interference is not judged.
        [AddonSelfTest]
        static IEnumerator MonsterKnockdownTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            float fall = M.KnockFallSeconds, lie = M.KnockLieSeconds, rise = M.KnockRiseSeconds, deg = M.KnockFallDeg;
            MonsterAI.KnockPose(M, 0f, out var o0, out var s0, out var t0);
            MonsterAI.KnockPose(M, fall + 0.001f, out _, out _, out var tFlat);
            bool flatAll = true;
            for (int i = 1; i < 20; i++)
            {
                MonsterAI.KnockPose(M, fall + lie * i / 20f, out _, out _, out var tl);
                if (Mathf.Abs(tl + deg) > M.KnockKickDeg + 0.01f) flatAll = false;
            }
            MonsterAI.KnockPose(M, fall + lie + rise * 0.5f, out var oUp, out _, out var tUp);
            MonsterAI.KnockPose(M, fall + lie + rise + 0.01f, out var oEnd, out var sEnd, out var tEnd);
            bool rest = o0.magnitude < 1e-4f && (s0 - Vector3.one).magnitude < 1e-4f && Mathf.Abs(t0) < 1e-3f
                        && oEnd.magnitude < 1e-4f && (sEnd - Vector3.one).magnitude < 1e-4f && Mathf.Abs(tEnd) < 1e-3f;
            bool flat = Mathf.Abs(tFlat + deg) < M.KnockKickDeg + 0.5f && flatAll;
            bool hop = oUp.y > M.KnockRiseHop * 0.5f && tUp > -deg && tUp < 0f;
            bool total = Mathf.Abs(MonsterAI.KnockSeconds(M) - (fall + lie + rise)) < 1e-4f;
            bool rules = rest && flat && hop && total && M.KnockdownEnabled;
            string ruleText = $"rest={rest} flat={flat} hop={hop} total={total}";
            Object.Destroy(M);

            string live = "no creature (not judged)"; bool liveOk = true;
            float wait0 = Time.realtimeSinceStartup;
            while ((Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) && Time.realtimeSinceStartup - wait0 < 3f) yield return null;
            var ult = Morion.Player.UltimateStrike.Instance;
            var hf = HitFeedback.Instance;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else if (ult == null || hf == null || hf.Data == null) live = "no ultimate (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FreezeBusy || ai.FrozenNow || ai.Launching || ai.KnockedDown || ai.Dreading
                        || ai.Panicking || ai.Motion == null || !ai.Motion.KnockdownEnabled) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    var PM = pick.Motion;
                    Vector3 home = pick.transform.position; Quaternion rot = pick.transform.rotation; bool aware = pick.AwareForTest;
                    var body = pick.GetComponent<Combatant>();
                    int k0 = pick.Knockdowns, d0 = pick.KnockdownsDone, u0 = ult.Knockdowns, st0 = DizzyStars.Shown;
                    try
                    {
                        pick.ClearKnockdownForTest();
                        ult.FoeStruckForTest(body, hf.Data);
                        bool started = pick.Knockdowns == k0 + 1 && ult.Knockdowns == u0 + 1 && pick.KnockedDown;
                        Vector3 at = home; at.y = 0f;
                        float minTilt = 0f, moved = 0f;
                        bool sawPose = false, sawLie = false;
                        float r0 = Time.realtimeSinceStartup;
                        while (pick.KnockedDown && pick.RunsForTest && Time.realtimeSinceStartup - r0 < MonsterAI.KnockSeconds(PM) + 3f)
                        {
                            yield return null;
                            if (pick.PoseSource == 21) { sawPose = true; minTilt = Mathf.Min(minTilt, pick.PoseTilt); }
                            if (pick.KnockLying) sawLie = true;
                            Vector3 p = pick.transform.position; p.y = 0f;
                            moved = Mathf.Max(moved, (p - at).magnitude);
                        }
                        if (!pick.RunsForTest || body.IsDead) live = "interrupted (not judged)";
                        else
                        {
                            bool tipped = minTilt < -Mathf.Clamp(PM.KnockFallDeg, 0f, 120f) * 0.8f;
                            bool dust = PM.KnockDust <= 0 || pick.LastKnockDust == PM.KnockDust;
                            bool stars = !PM.KnockStars || PM.DizzyStarCount <= 0 || DizzyStars.Shown > st0;
                            bool stayed = moved < 0.1f;
                            bool up = !pick.KnockedDown && pick.KnockdownsDone == d0 + 1 && pick.PoseSource != 21;
                            bool cooled = PM.KnockCooldown <= 0f || !pick.TryKnockdown(pick.transform.position + Vector3.forward);
                            liveOk = started && sawPose && sawLie && tipped && dust && stars && stayed && up && cooled;
                            live = $"on={pick.Data.Id} started={started} pose={sawPose} lie={sawLie} tipped={tipped}({minTilt:0}) dust={dust} stars={stars} stayed={stayed}({moved:0.###}) up={up} cooled={cooled}";
                        }
                    }
                    finally
                    {
                        pick.ClearKnockdownForTest();
                        pick.ResetForTest(home, aware);
                        pick.transform.rotation = rot;
                    }
                }
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_ULTKNOCKDOWN {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
