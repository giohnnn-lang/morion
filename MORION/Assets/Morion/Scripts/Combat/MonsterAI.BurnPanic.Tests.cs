using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterBurnPanicTests
    {
        // MMOTION_BURNPANIC: rules (never the boss or an elite, by chance; the run swings either side of straight away;
        // hops up and down). On a real creature, a panic started by the test: it gets farther from her, its heading
        // swings, it hops, and it ends by itself after PanicSeconds; then it is put back.
        [AddonSelfTest]
        static IEnumerator MonsterBurnPanicTest(List<string> results)
        {
            var M0 = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool due = MonsterAI.PanicDue(true, false, false, 0.1f, 0.6f) && !MonsterAI.PanicDue(true, true, false, 0.1f, 0.6f)
                       && !MonsterAI.PanicDue(true, false, true, 0.1f, 0.6f) && !MonsterAI.PanicDue(true, false, false, 0.7f, 0.6f)
                       && !MonsterAI.PanicDue(false, false, false, 0f, 1f);
            Vector3 d0 = MonsterAI.PanicDir(Vector3.forward, 0f, 50f, 1f);
            Vector3 dq = MonsterAI.PanicDir(Vector3.forward, 0.25f, 50f, 1f);
            Vector3 d3 = MonsterAI.PanicDir(Vector3.forward, 0.75f, 50f, 1f);
            bool dir = Vector3.Angle(d0, Vector3.forward) < 0.1f && Mathf.Abs(Vector3.Angle(dq, Vector3.forward) - 50f) < 0.2f
                       && Mathf.Abs(Vector3.Angle(d3, Vector3.forward) - 50f) < 0.2f && Vector3.Dot(Vector3.Cross(dq, d3), Vector3.up) != 0f;
            MonsterAI.PanicPose(M0, 0f, out var o0, out _, out _);
            MonsterAI.PanicPose(M0, 0.5f / Mathf.Max(0.01f, M0.PanicHopRate), out var o1, out var s1, out _);
            bool pose = o0.y < 1e-4f && Mathf.Abs(o1.y - M0.PanicHopHeight) < 1e-3f && s1.y > 1f;
            bool rules = due && dir && pose && M0.PanicEnabled;
            string ruleText = $"due={due} dir={dir} pose={pose}";
            Object.Destroy(M0);

            string live = "no creature (not judged)"; bool liveOk = true;
            float wait0 = Time.realtimeSinceStartup;
            while ((Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) && Time.realtimeSinceStartup - wait0 < 3f) yield return null;
            var her = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else if (her != null)
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.IsElite || ai.FreezeBusy || ai.FrozenNow || ai.Launching || ai.Dreading
                        || ai.Panicking || ai.Fleeing || ai.Motion == null || ai.Data.MoveSpeed <= 0f) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    Vector3 home = pick.transform.position; Quaternion rot = pick.transform.rotation; bool aware = pick.AwareForTest;
                    var M = pick.Motion;
                    int p0 = pick.Panics, e0 = pick.PanicEnds;
                    try
                    {
                        pick.ForcePanicForTest();
                        float startDist = Vector3.Distance(Flat(home), Flat(her.transform.position));
                        float yaw0 = pick.transform.eulerAngles.y, minYaw = 0f, maxYaw = 0f, hop = 0f;
                        float r0 = Time.realtimeSinceStartup, g0 = Time.time;
                        float mid = Mathf.Min(1f, Mathf.Max(0.1f, M.PanicSeconds) * 0.8f);
                        float midDist = startDist;
                        while (pick.Panicking && Time.realtimeSinceStartup - r0 < M.PanicSeconds + 3f && pick.RunsForTest)
                        {
                            float rel = Mathf.DeltaAngle(yaw0, pick.transform.eulerAngles.y);
                            minYaw = Mathf.Min(minYaw, rel); maxYaw = Mathf.Max(maxYaw, rel);
                            hop = Mathf.Max(hop, pick.PoseOffset.y);
                            if (Time.time - g0 <= mid) midDist = Vector3.Distance(Flat(pick.transform.position), Flat(her.transform.position));
                            yield return null;
                        }
                        if (!pick.RunsForTest) live = "interrupted (not judged)";
                        else
                        {
                            bool started = pick.Panics == p0 + 1;
                            bool away = midDist > startDist + 0.3f;
                            bool swung = M.PanicZigDeg < 10f || maxYaw - minYaw > 20f;
                            bool hopped = hop > M.PanicHopHeight * 0.5f;
                            bool ended = !pick.Panicking && pick.PanicEnds == e0 + 1;
                            liveOk = started && away && swung && hopped && ended;
                            live = $"started={started} away={away}({startDist:0.#}->{midDist:0.#}) swung={swung}({maxYaw - minYaw:0}) hopped={hopped} ended={ended}";
                        }
                    }
                    finally
                    {
                        pick.EndPanicForTest();
                        pick.ResetForTest(home, aware);
                        pick.transform.rotation = rot;
                    }
                }
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_BURNPANIC {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
