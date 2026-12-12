using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterTrembleTests
    {
        // MMOTION_TREMBLE: the quiver is off until the crouch has settled, grows to full at the spring, is off when
        // disabled, and its wave stays within -1..1; live: a creature told it is nearly ready to spring shivers both
        // ways within the profile's amplitude, and stops shivering when told it is early in the windup.
        [AddonSelfTest]
        static IEnumerator TrembleTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            float s0 = MonsterBounce.TrembleShareAt(0f, P), sStart = MonsterBounce.TrembleShareAt(P.WindupTrembleStart, P);
            float sMid = MonsterBounce.TrembleShareAt(0.65f, P), sEnd = MonsterBounce.TrembleShareAt(1f, P);
            float wantMid = Mathf.Pow((0.65f - P.WindupTrembleStart) / (1f - P.WindupTrembleStart), P.WindupTrembleRamp);
            P.WindupTrembleEnabled = false;
            float sOff = MonsterBounce.TrembleShareAt(1f, P);
            Object.DestroyImmediate(P);
            float waveMax = 0f;
            for (int i = 0; i < 2000; i++) waveMax = Mathf.Max(waveMax, Mathf.Abs(MonsterBounce.TrembleWave(i * 0.0007f, 20f)));
            bool rule = s0 == 0f && sStart == 0f && Mathf.Abs(sMid - wantMid) < 1e-4f && sMid > 0f && sMid < 1f
                && Mathf.Approximately(sEnd, 1f) && sOff == 0f && waveMax <= 1f + 1e-4f && waveMax > 0.8f;

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null; float pickGap = -1f;
            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>();
                    var ai = b.GetComponent<MonsterAI>();
                    if (b.Visual == null || b.Profile == null || !b.Profile.WindupTrembleEnabled || (c != null && c.IsDead) || (ai != null && ai.Vanished)) continue;
                    float gap = hero != null ? Vector3.Distance(hero.transform.position, b.transform.position) : 0f;
                    if (gap > pickGap) { pickGap = gap; pick = b; }
                }
            if (pick != null)
            {
                var Q = pick.Profile;
                var body = pick.GetComponent<Combatant>();
                var mai = pick.GetComponent<MonsterAI>();
                float lo = 0f, hi = 0f, worstShare = 0f, over = 0f, early = 0f; int frames = 0, earlyFrames = 0, gone = 0;
                try
                {
                    foreach (float prog in new[] { 0.98f, 0.1f })
                    {
                        pick.TrembleProgressOverride = prog;
                        float want = MonsterBounce.TrembleShareAt(prog, Q), lim = Q.WindupTrembleAmp * want + 1e-5f;
                        float secs = prog > 0.5f ? 0.6f : 0.25f, g = Time.time, r = Time.realtimeSinceStartup;
                        yield return null;   // the override reaches its Update this frame
                        while (Time.time - g < secs && Time.realtimeSinceStartup - r < secs + 5f)
                        {
                            yield return null;
                            if (Time.deltaTime <= 0f) continue;
                            if (pick == null || !pick.isActiveAndEnabled || (body != null && body.IsDead) || (mai != null && mai.Vanished)) { gone++; if (pick == null) break; continue; }
                            worstShare = Mathf.Max(worstShare, Mathf.Abs(pick.TrembleShare - want));
                            if (prog > 0.5f)
                            {
                                lo = Mathf.Min(lo, pick.TrembleSideNow); hi = Mathf.Max(hi, pick.TrembleSideNow);
                                over = Mathf.Max(over, Mathf.Abs(pick.TrembleSideNow) - lim);
                                frames++;
                            }
                            else { early = Mathf.Max(early, Mathf.Abs(pick.TrembleSideNow)); earlyFrames++; }
                        }
                        if (pick == null) break;
                    }
                }
                finally { if (pick != null) pick.TrembleProgressOverride = null; }
                float full = Q.WindupTrembleAmp * MonsterBounce.TrembleShareAt(0.98f, Q);
                bool notJudged = pick == null || gone > 0 || frames < 8 || earlyFrames < 3;
                liveOk = notJudged || (worstShare < 1e-4f && over <= 0f && lo < -full * 0.5f && hi > full * 0.5f && early == 0f);
                live = (notJudged ? "died, hidden or paused (not judged) " : "") + $"{(pick != null ? pick.SpeciesId : "gone")} share={worstShare:0.0000} side={lo:0.0000}/{hi:0.0000} full={full:0.0000} early={early:0.0000} frames={frames}/{earlyFrames}";
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_TREMBLE rule={rule} mid={sMid:0.000}/{wantMid:0.000} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
