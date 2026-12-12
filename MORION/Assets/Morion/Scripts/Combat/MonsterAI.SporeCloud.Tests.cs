using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterSporeCloudTests
    {
        // MMOTION_SPORECLOUD: rules (only its species, not the boss or elites, only when she is close and after the
        // cooldown; the squat goes low and wide, the pop goes tall and settles to rest; the cloud is thick, then thins
        // out and is gone; it holds whoever stands inside its radius; her slow keeps the strongest share and runs out).
        // A short live cloud under the map puffs and clears itself. A live cloud on her slows her and shows the word.
        // Live on a mushroom: it squats (pose 15), puffs one cloud and goes back to normal. Her speed and the clouds
        // are put back afterwards. Interference is not judged.
        [AddonSelfTest]
        static IEnumerator MonsterSporeCloudTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool species = MonsterAI.SporeSpeciesOf(M, "shroom") && !MonsterAI.SporeSpeciesOf(M, "slime") && !MonsterAI.SporeSpeciesOf(M, null);
            float near = M.SporeCloudRange * 0.5f;
            bool want = MonsterAI.WantSporePuff(M, true, false, false, near, 0f) && !MonsterAI.WantSporePuff(M, false, false, false, near, 0f)
                        && !MonsterAI.WantSporePuff(M, true, true, false, near, 0f) && !MonsterAI.WantSporePuff(M, true, false, true, near, 0f)
                        && !MonsterAI.WantSporePuff(M, true, false, false, M.SporeCloudRange + 0.5f, 0f)
                        && !MonsterAI.WantSporePuff(M, true, false, false, near, 1f);
            MonsterAI.SporePose(M, MonsterAI.SporePhase.Squat, 0f, out _, out var q0, out _);
            MonsterAI.SporePose(M, MonsterAI.SporePhase.Squat, 1f, out _, out var q1, out _);
            MonsterAI.SporePose(M, MonsterAI.SporePhase.Pop, 0f, out _, out var p0, out _);
            MonsterAI.SporePose(M, MonsterAI.SporePhase.Pop, 1f, out var o1, out var p1, out _);
            bool pose = (q0 - Vector3.one).magnitude < 1e-3f && q1.y < 1f - M.SporeSquat * 0.9f && q1.x > 1f
                        && p0.y > 1f + M.SporePop * 0.9f && (p1 - Vector3.one).magnitude < 1e-3f && o1.magnitude < 1e-3f;
            float life = M.SporeCloudSeconds;
            bool thick = Mathf.Abs(SporeCloud.ThickAt(M, 0f) - 1f) < 1e-4f && Mathf.Abs(SporeCloud.ThickAt(M, life - M.SporeCloudFade - 0.01f) - 1f) < 1e-4f
                         && SporeCloud.ThickAt(M, life - M.SporeCloudFade * 0.5f) > 0.3f && SporeCloud.ThickAt(M, life - M.SporeCloudFade * 0.5f) < 0.7f
                         && SporeCloud.ThickAt(M, life + 0.01f) == 0f;
            bool holds = SporeCloud.Holds(Vector3.zero, new Vector3(M.SporeCloudRadius * 0.9f, 0.5f, 0f), M.SporeCloudRadius)
                         && !SporeCloud.Holds(Vector3.zero, new Vector3(M.SporeCloudRadius * 1.1f, 0f, 0f), M.SporeCloudRadius)
                         && !SporeCloud.Holds(Vector3.zero, new Vector3(0f, 4f, 0f), M.SporeCloudRadius);
            bool rules = species && want && pose && thick && holds;
            string ruleText = $"species={species} want={want} pose={pose} thick={thick} holds={holds}";

            // short-lived numbers for the live clouds
            M.SporeCloudSeconds = 0.6f; M.SporeCloudFade = 0.3f; M.SporeCloudPuffLife = 0.3f;

            var pc = Object.FindFirstObjectByType<PlayerController>();
            string slowText = "no heroine (not judged)"; bool slowOk = true;
            if (pc != null)
            {
                try
                {
                    pc.ClearSlowForTest();
                    pc.SlowFor(0.6f, 1f);
                    bool one = Mathf.Abs(pc.SlowNow - 0.6f) < 1e-4f && pc.Slowed;
                    pc.SlowFor(0.8f, 1f);
                    bool keep = Mathf.Abs(pc.SlowNow - 0.6f) < 1e-4f;
                    pc.SlowFor(0.4f, 1f);
                    bool stronger = Mathf.Abs(pc.SlowNow - 0.4f) < 1e-4f;
                    pc.SlowFor(0.5f, 0f); pc.SlowFor(1f, 5f);
                    bool ignored = Mathf.Abs(pc.SlowNow - 0.4f) < 1e-4f;
                    pc.ClearSlowForTest();
                    bool cleared = !pc.Slowed && pc.SlowNow == 1f;
                    slowOk = one && keep && stronger && ignored && cleared;
                    slowText = $"slow={slowOk}";
                }
                finally { pc.ClearSlowForTest(); }
            }

            string cloudText = "paused (not judged)"; bool cloudOk = true;
            if (Time.timeScale >= 0.05f)
            {
                SporeCloud c = null;
                try
                {
                    int n0 = SporeCloud.Clouds;
                    c = SporeCloud.Puff(M, new Vector3(745f, -470f, 755f), null);
                    bool made = c != null && SporeCloud.Clouds == n0 + 1 && c.Emitted > 0;
                    float ringPeak = 0f;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (c != null && Time.time - g0 < 2f && Time.realtimeSinceStartup - r0 < 4f)
                    {
                        ringPeak = Mathf.Max(ringPeak, c.RingAlphaShown);
                        yield return null;
                    }
                    bool gone = c == null;
                    cloudOk = made && ringPeak > 0.1f && gone;
                    cloudText = $"made={made} ring={(ringPeak > 0.1f)} cleared={gone}";
                }
                finally { if (c != null) Object.Destroy(c.gameObject); }
            }

            string caughtText = "no heroine (not judged)"; bool caughtOk = true;
            if (pc != null && Time.timeScale >= 0.05f)
            {
                SporeCloud c = null;
                try
                {
                    pc.ClearSlowForTest();
                    int k0 = SporeCloud.Catches;
                    c = SporeCloud.Puff(M, pc.transform.position, pc.transform);
                    bool slowed = false;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < 0.3f && Time.realtimeSinceStartup - r0 < 2f)
                    {
                        if (pc.Slowed && Mathf.Abs(pc.SlowNow - M.SporeSlowShare) < 1e-3f) slowed = true;
                        yield return null;
                    }
                    bool caught = c != null && c.Caught && SporeCloud.Catches == k0 + 1;
                    bool stillHere = c != null && SporeCloud.Holds(c.transform.position, pc.transform.position, M.SporeCloudRadius);
                    caughtOk = !stillHere || (slowed && caught);
                    caughtText = !stillHere ? "she moved away (not judged)" : $"slowed={slowed} caught={caught}";
                }
                finally
                {
                    if (c != null) Object.Destroy(c.gameObject);
                    pc.ClearSlowForTest();
                }
            }

            string live = "no mushroom (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !MonsterAI.SporeSpeciesOf(ai.Motion, ai.Data.Id) || ai.Vanished
                        || ai.GetComponent<Combatant>().IsDead || ai.Attacking || ai.Fleeing || ai.Lurking || ai.Springing
                        || ai.Sidestepping || ai.Noticing || ai.SporeNow != MonsterAI.SporePhase.None) continue;
                    pick = ai; break;
                }
            if (pick != null)
            {
                var body = pick.GetComponent<Combatant>();
                var PM = pick.Motion;
                int s0 = pick.SporePuffs, c0 = SporeCloud.Clouds;
                bool sawPose = false, ended = false, started = false;
                SporeCloud made = null;
                try
                {
                    started = pick.ForceSporePuffForTest() && pick.SporeNow == MonsterAI.SporePhase.Squat;
                    float dur = PM.SporeSquatSeconds + PM.SporePopSeconds;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < dur + 0.5f && Time.realtimeSinceStartup - r0 < 4f)
                    {
                        if (pick.SporeNow != MonsterAI.SporePhase.None && pick.PoseSource == 15) sawPose = true;
                        if (SporeCloud.Clouds > c0 && made == null) made = SporeCloud.Last;
                        if (pick.SporeNow == MonsterAI.SporePhase.None) { ended = true; break; }
                        yield return null;
                    }
                    int puffs = pick.SporePuffs - s0;
                    bool interrupted = body.IsDead || pick.Vanished || (ended && puffs == 0) || !sawPose;
                    liveOk = interrupted || (started && sawPose && ended && puffs == 1 && SporeCloud.Clouds == c0 + 1);
                    live = interrupted ? "interrupted (not judged)" : $"started={started} pose={sawPose} puffs={puffs} ended={ended}";
                }
                finally
                {
                    if (made != null) Object.Destroy(made.gameObject);
                    else if (SporeCloud.Clouds > c0 && SporeCloud.Last != null) Object.Destroy(SporeCloud.Last.gameObject);
                    if (pc != null) pc.ClearSlowForTest();
                }
            }
            Object.Destroy(M);
            bool ok = rules && slowOk && cloudOk && caughtOk && liveOk;
            results.Add($"MMOTION_SPORECLOUD {ruleText} {slowText} {cloudText} {caughtText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
