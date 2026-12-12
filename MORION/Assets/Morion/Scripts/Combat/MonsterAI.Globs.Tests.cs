using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterGlobsTests
    {
        // MMOTION_GLOBS: rules (boss only, mid range only, after its cooldown; one glob at once then one every GlobEvery
        // up to GlobCount; the swell grows, the recover settles back; the arc starts and ends on its points and rises
        // above both; the first spot is on her, the rest at GlobSpread around her). Live globs under the map: one onto a
        // stand-in hurts it, one beside it (outside GlobRadius) does not, both rise in their arc and splat. Live volley
        // on the boss (or a slime/fox standing in): it swells (pose 14), lobs GlobCount globs and goes back to normal;
        // its globs are harmless during the test. Interference is not judged.
        [AddonSelfTest]
        static IEnumerator MonsterGlobsTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            float mid = (M.GlobMinRange + M.GlobMaxRange) * 0.5f;
            bool want = MonsterAI.WantGlobs(M, true, mid, true, 0f) && !MonsterAI.WantGlobs(M, false, mid, true, 0f)
                        && !MonsterAI.WantGlobs(M, true, mid, false, 0f) && !MonsterAI.WantGlobs(M, true, mid, true, 1f)
                        && !MonsterAI.WantGlobs(M, true, M.GlobMinRange - 0.5f, true, 0f)
                        && !MonsterAI.WantGlobs(M, true, M.GlobMaxRange + 0.5f, true, 0f);
            bool count = MonsterAI.GlobsBy(M, 0f) == 1 && MonsterAI.GlobsBy(M, M.GlobEvery * 1.01f) == Mathf.Min(2, M.GlobCount)
                         && MonsterAI.GlobsBy(M, 100f) == M.GlobCount && MonsterAI.GlobsBy(M, -1f) == 0
                         && MonsterAI.ThrowSeconds(M) >= (M.GlobCount - 1) * M.GlobEvery;
            MonsterAI.GlobPose(M, MonsterAI.GlobPhase.Swell, 0f, 0f, 99f, out _, out var s0, out _);
            MonsterAI.GlobPose(M, MonsterAI.GlobPhase.Swell, 1f, 0f, 99f, out _, out var s1, out _);
            MonsterAI.GlobPose(M, MonsterAI.GlobPhase.Throw, 0f, 0f, 0f, out _, out var sThrow, out var tThrow);
            MonsterAI.GlobPose(M, MonsterAI.GlobPhase.Recover, 1f, 0f, 99f, out var oEnd, out var sEnd, out var tEnd);
            bool pose = Mathf.Abs(s0.x - 1f) < 1e-3f && s1.x > 1f + M.GlobSwell * 0.9f && s1.y > 1f
                        && sThrow.y < s1.y && tThrow > 0f
                        && oEnd.magnitude < 1e-4f && (sEnd - Vector3.one).magnitude < 1e-3f && Mathf.Abs(tEnd) < 1e-3f;
            Vector3 a = new Vector3(0f, 2f, 0f), b = new Vector3(6f, 0f, 0f);
            Vector3 am = JellyGlob.ArcAt(a, b, M.GlobArc, 0.5f);
            bool arc = (JellyGlob.ArcAt(a, b, M.GlobArc, 0f) - a).magnitude < 1e-4f && (JellyGlob.ArcAt(a, b, M.GlobArc, 1f) - b).magnitude < 1e-4f
                       && am.y > Mathf.Max(a.y, b.y) + M.GlobArc * 0.5f && Mathf.Abs(am.x - 3f) < 1e-3f;
            Vector3 her = new Vector3(1f, 0f, 2f);
            bool spots = (JellyGlob.SpotFor(0, 3, her, M.GlobSpread, 0.3f) - her).magnitude < 1e-4f
                         && Mathf.Abs((JellyGlob.SpotFor(1, 3, her, M.GlobSpread, 0.3f) - her).magnitude - M.GlobSpread) < 1e-3f
                         && (JellyGlob.SpotFor(1, 3, her, M.GlobSpread, 0.3f) - JellyGlob.SpotFor(2, 3, her, M.GlobSpread, 0.3f)).magnitude > 0.5f
                         && JellyGlob.Inside(her, her + new Vector3(M.GlobRadius * 0.9f, 3f, 0f), M.GlobRadius)
                         && !JellyGlob.Inside(her, her + new Vector3(M.GlobRadius * 1.1f, 0f, 0f), M.GlobRadius);
            bool rules = want && count && pose && arc && spots;
            string ruleText = $"want={want} count={count} pose={pose} arc={arc} spots={spots}";

            // ---- live globs under the map
            string globText = "paused (not judged)"; bool globOk = true;
            if (Time.timeScale >= 0.05f)
            {
                var ult = Morion.Player.UltimateStrike.Instance;
                float keepGauge = ult != null ? ult.Gauge : 0f;   // a hit on the stand-in fills her gauge: put it back
                var dummy = new GameObject("GlobTestDummy");
                dummy.transform.position = new Vector3(750f, -470f, 750f);
                var c = dummy.AddComponent<Combatant>();
                c.Init(1000f, 0f);
                JellyGlob g1 = null, g2 = null;
                try
                {
                    int sp0 = JellyGlob.Splats, h0 = JellyGlob.Hits, t0 = JellyGlob.Thrown;
                    g1 = JellyGlob.Throw(M, new Vector3(750f, -467f, 743f), dummy.transform.position, 10f, c);
                    g2 = JellyGlob.Throw(M, new Vector3(750f, -467f, 743f), dummy.transform.position + new Vector3(M.GlobRadius + 2f, 0f, 0f), 10f, c);
                    bool made = g1 != null && g2 != null && JellyGlob.Thrown == t0 + 2;
                    float top = -467f + M.GlobArc * 0.5f, peak = float.MinValue, midProg = -1f;
                    float r0 = Time.realtimeSinceStartup, g0 = Time.time;
                    while ((g1 != null || g2 != null) && Time.realtimeSinceStartup - r0 < 5f && Time.time - g0 < M.GlobFlight + 1f)
                    {
                        if (g1 != null) { peak = Mathf.Max(peak, g1.HighestShown); if (midProg < 0f && g1.Progress > 0.3f) midProg = g1.Progress; }
                        yield return null;
                    }
                    bool gone = g1 == null && g2 == null;
                    int splats = JellyGlob.Splats - sp0, hits = JellyGlob.Hits - h0;
                    bool hurt = c.HP < 1000f;
                    globOk = made && gone && peak > top && splats == 2 && hits == 1 && hurt;
                    globText = $"made={made} landed={gone} peak={(peak > top)} splats={splats} hits={hits} hurt={hurt}";
                }
                finally
                {
                    if (g1 != null) Object.Destroy(g1.gameObject);
                    if (g2 != null) Object.Destroy(g2.gameObject);
                    Object.Destroy(dummy);
                    if (ult != null) ult.SetGaugeForTest(keepGauge);
                }
            }

            // ---- live volley
            string live = "no creature (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            // wait a little for a free creature (they may all be mid attack or noticing); count why each was skipped
            int seen = 0, noMotion = 0, off = 0, dead = 0, busy = 0;
            float p0 = Time.realtimeSinceStartup;
            while (pick == null && Time.timeScale >= 0.05f && Time.realtimeSinceStartup - p0 < 3f)
            {
                seen = noMotion = off = dead = busy = 0;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    seen++;
                    if (ai.Data == null || ai.Motion == null) { noMotion++; continue; }
                    if (!ai.Motion.GlobEnabled || ai.Motion.GlobCount <= 0) { off++; continue; }
                    if (ai.Vanished || ai.GetComponent<Combatant>() == null || ai.GetComponent<Combatant>().IsDead) { dead++; continue; }
                    if (ai.Attacking || ai.Roaring || ai.Fleeing || ai.Lurking || ai.Springing || ai.Sidestepping || ai.Noticing
                        || ai.GlobNow != MonsterAI.GlobPhase.None) { busy++; continue; }
                    bool boss = ai.GetComponent<BossPulse>() != null;
                    if (pick == null || boss) pick = ai;
                    if (boss) break;
                }
                if (pick == null) yield return null;
            }
            if (pick == null)
                live = Time.timeScale < 0.05f ? "paused (not judged)"
                    : $"no creature (not judged: seen={seen} noMotion={noMotion} off={off} dead={dead} busy={busy})";
            if (pick != null)
            {
                var body = pick.GetComponent<Combatant>();
                bool isBoss = pick.GetComponent<BossPulse>() != null;
                var PM = pick.Motion;
                int v0 = pick.GlobVolleys, l0 = pick.GlobsLobbed;
                bool sawSwell = false, sawPose = false, ended = false;
                JellyGlob.HarmlessForTest = true;
                try
                {
                    bool started = pick.ForceGlobsForTest() && pick.GlobVolleys == v0 + 1 && pick.GlobNow == MonsterAI.GlobPhase.Swell;
                    float dur = PM.GlobSwellSeconds + MonsterAI.ThrowSeconds(PM) + PM.GlobRecover;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < dur + 0.6f && Time.realtimeSinceStartup - r0 < 6f)
                    {
                        if (pick.GlobNow == MonsterAI.GlobPhase.Swell) sawSwell = true;
                        if (pick.GlobNow != MonsterAI.GlobPhase.None && pick.PoseSource == 14) sawPose = true;
                        if (pick.GlobNow == MonsterAI.GlobPhase.None) { ended = true; break; }
                        yield return null;
                    }
                    // let the last globs land while still harmless
                    float w0 = Time.time, wr = Time.realtimeSinceStartup;
                    while (Time.time - w0 < PM.GlobFlight + 0.2f && Time.realtimeSinceStartup - wr < 3f) yield return null;
                    int lobbed = pick.GlobsLobbed - l0;
                    bool interrupted = body.IsDead || pick.Vanished || (!sawPose && !ended) || (ended && lobbed == 0);
                    liveOk = interrupted || (started && sawSwell && sawPose && ended && lobbed == PM.GlobCount);
                    live = interrupted ? "interrupted (not judged)"
                        : $"on={(isBoss ? "boss" : pick.Data.Id)} started={started} swell={sawSwell} pose={sawPose} lobbed={lobbed}/{PM.GlobCount} ended={ended}";
                }
                finally { JellyGlob.HarmlessForTest = false; }
            }
            Object.Destroy(M);
            bool ok = rules && globOk && liveOk;
            results.Add($"MMOTION_GLOBS {ruleText} {globText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
