using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterChargeWaryTests
    {
        // MMOTION_CHARGEWARY: rules (wary only with a full charge and in reach; nerve breaks at the limit; backs off
        // until it stands at the keep distance). On a real creature set 2.5 m from her, as if her charge were full:
        // it turns wary once, braces low and leans back, gives ground; past the limit its nerve breaks and it stops
        // bracing (and does not brace again while that charge is still held).
        [AddonSelfTest]
        static IEnumerator MonsterChargeWaryTest(List<string> results)
        {
            var M0 = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool due = MonsterAI.WaryDue(true, 4f, 4.5f) && !MonsterAI.WaryDue(false, 1f, 4.5f) && !MonsterAI.WaryDue(true, 4.6f, 4.5f) && !MonsterAI.WaryDue(true, 0f, 0f);
            bool nerve = MonsterAI.WaryNerveBroken(1.8f, 1.8f) && !MonsterAI.WaryNerveBroken(1.7f, 1.8f) && !MonsterAI.WaryNerveBroken(5f, 0f);
            bool back = MonsterAI.WaryBackShare(3.8f, 3.8f) == 0f && MonsterAI.WaryBackShare(5f, 3.8f) == 0f && MonsterAI.WaryBackShare(1f, 3.8f) == 1f
                        && MonsterAI.WaryBackShare(1f, 0f) == 0f;
            bool rules = due && nerve && back && M0.WaryEnabled && M0.WaryKeepDistance < M0.WaryRadius;
            string ruleText = $"due={due} nerve={nerve} back={back}";
            Object.Destroy(M0);

            string live = "no creature (not judged)"; bool liveOk = true;
            var her = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (her == null) live = "no heroine (not judged)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FreezeBusy || ai.FrozenNow || ai.Launching || ai.Dreading || ai.Motion == null || !ai.Motion.WaryEnabled) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    Vector3 home = pick.transform.position; Quaternion rot = pick.transform.rotation; bool aware = pick.AwareForTest;
                    var M = pick.Motion;
                    int w0 = pick.Waries, b0 = pick.WaryBreaks;
                    try
                    {
                        MonsterAI.WaryLiveForTest = true;
                        pick.WaryReadyForTest = true;
                        Vector3 away = home - her.transform.position; away.y = 0f;
                        if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                        Vector3 start = her.transform.position + away.normalized * 2.5f;
                        pick.ResetForTest(start, true);
                        float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                        while (!pick.Wary && Time.time - g0 < 1.5f && Time.realtimeSinceStartup - r0 < 4f && pick.RunsForTest) yield return null;
                        bool started = pick.Wary && pick.Waries == w0 + 1;
                        // Once braced, set it well inside the keep distance (so it backs off at full share), wherever it
                        // had got to; whether it gives ground is read from its own back-off speed as well as from the
                        // distance, so a fence or a rock behind it cannot fail the check.
                        if (started)
                        {
                            Vector3 a = pick.transform.position - her.transform.position; a.y = 0f;
                            if (a.sqrMagnitude < 0.01f) a = away;
                            float keep = Mathf.Max(0.5f, M.WaryKeepDistance);
                            pick.ResetForTest(her.transform.position + a.normalized * Mathf.Clamp(keep * 0.45f, 1.2f, 2f), true);
                            yield return null;
                        }
                        Vector3 d = pick.transform.position - her.transform.position; d.y = 0f;
                        float d0 = d.magnitude;
                        float peakAway = 0f;
                        g0 = Time.time; r0 = Time.realtimeSinceStartup;
                        while (pick.Wary && Time.time - g0 < 0.7f && Time.realtimeSinceStartup - r0 < 4f)
                        {
                            peakAway = Mathf.Max(peakAway, pick.WaryAwaySpeed);
                            yield return null;
                        }
                        bool braced = pick.Wary && pick.PoseScale.y < 1f - M.WaryCrouch * 0.6f && pick.PoseTilt < -M.WaryLeanDeg * 0.6f;
                        d = pick.transform.position - her.transform.position; d.y = 0f;
                        float wantAway = pick.Data.MoveSpeed * Mathf.Max(0f, M.WaryBackSpeedShare);
                        bool gaveGround = wantAway <= 0.01f || d.magnitude > d0 + 0.1f || peakAway > wantAway * 0.3f;
                        g0 = Time.time; r0 = Time.realtimeSinceStartup;
                        while (pick.WaryBreaks == b0 && Time.time - g0 < M.WaryMaxSeconds + 0.5f && Time.realtimeSinceStartup - r0 < M.WaryMaxSeconds + 4f && pick.RunsForTest) yield return null;
                        bool broke = pick.WaryBreaks == b0 + 1 && !pick.Wary;
                        // still "full", it must not brace again
                        g0 = Time.time; r0 = Time.realtimeSinceStartup;
                        bool rebraced = false;
                        while (Time.time - g0 < 0.2f && Time.realtimeSinceStartup - r0 < 2f) { if (pick.Wary) rebraced = true; yield return null; }
                        pick.WaryReadyForTest = false;
                        pick.ResetForTest(home, aware);
                        liveOk = started && braced && gaveGround && broke && !rebraced;
                        live = $"started={started} braced={braced}({pick.PoseScale.y:0.##}) gaveGround={gaveGround}({d0:0.0}->{d.magnitude:0.0},v{peakAway:0.0}/{wantAway:0.0}) broke={broke} rebraced={rebraced}";
                    }
                    finally
                    {
                        MonsterAI.WaryLiveForTest = false;
                        pick.WaryClearForTest();
                        pick.ResetForTest(home, aware);
                        pick.transform.rotation = rot;
                    }
                }
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_CHARGEWARY {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
