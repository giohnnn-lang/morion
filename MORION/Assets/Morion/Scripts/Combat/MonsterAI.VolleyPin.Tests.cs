using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterVolleyPinTests
    {
        // MMOTION_VOLLEYPIN: rules (enough arrows, not sturdy) and the pose (rears back and squashes at the start, at
        // rest by the end). Live, on one real light creature: arrows counted through her SkillCaster; one short of the
        // count does nothing, the next pins it, and a frame later it is rearing back and not moving; then it is put back.
        [AddonSelfTest]
        static IEnumerator MonsterVolleyPinTest(List<string> results)
        {
            var MD = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            MonsterAI.PinPose(MD, 0f, 0f, out var o0, out var s0, out var t0);
            MonsterAI.PinPose(MD, 1f, 0.3f, out var o1, out var s1, out var t1);
            Object.DestroyImmediate(MD);
            bool rule = MonsterAI.PinDue(true, 3, 3, false) && !MonsterAI.PinDue(true, 2, 3, false) && !MonsterAI.PinDue(true, 5, 3, true)
                        && !MonsterAI.PinDue(false, 5, 3, false)
                        && t0 < -1f && s0.y < 1f && o0.z < 0f && Mathf.Abs(t1) < 1e-4f && (s1 - Vector3.one).sqrMagnitude < 1e-8f && o1.sqrMagnitude < 1e-8f;

            string live = "no creature (not judged)"; bool liveOk = true;
            float w0 = Time.realtimeSinceStartup;
            while ((Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) && Time.realtimeSinceStartup - w0 < 3f) yield return null;
            var caster = Object.FindAnyObjectByType<Morion.SkillCaster>();
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FrozenNow || ai.FreezeBusy || ai.Launching || ai.KnockedDown || ai.Pinned
                        || ai.Motion == null || !ai.Motion.VolleyPinEnabled || ai.Motion.VolleyPinHits < 1 || ai.Motion.VolleyPinHits > 8
                        || ai.Motion.VolleyPinSeconds < 0.2f || ai.GetComponent<BossPulse>() != null) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    var M = pick.Motion; var body = pick.GetComponent<Combatant>();
                    Vector3 home = pick.transform.position; Quaternion rot = pick.transform.rotation; bool aware = pick.AwareForTest;
                    int p0 = pick.VolleyPins, c0 = caster != null ? caster.VolleyPinsCaused : 0;
                    Vector3 dir = -pick.transform.forward;   // arrows flying at its face
                    try
                    {
                        MonsterAI.VolleyPinLiveForTest = true;
                        pick.VolleyClearForTest();
                        for (int i = 0; i < M.VolleyPinHits - 1; i++)
                            if (caster != null) caster.VolleyHitForTest(body, dir); else pick.VolleyHit(dir);
                        bool waited = !pick.Pinned && pick.VolleyCount == M.VolleyPinHits - 1;
                        if (caster != null) caster.VolleyHitForTest(body, dir); else pick.VolleyHit(dir);
                        bool pinned = pick.Pinned && pick.VolleyPins == p0 + 1 && (caster == null || caster.VolleyPinsCaused == c0 + 1);
                        Vector3 at0 = pick.transform.position;
                        float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                        while (Time.time - g0 < 0.12f && Time.realtimeSinceStartup - r0 < 2f) yield return null;
                        Vector3 drift = pick.transform.position - at0; drift.y = 0f;
                        bool held = !pick.RunsForTest || (pick.Pinned && pick.PoseTilt < -0.5f && drift.magnitude < 0.05f);
                        liveOk = waited && pinned && held;
                        live = $"waited={waited} pinned={pinned} held={held}(tilt={pick.PoseTilt:0.0} drift={drift.magnitude:0.00})";
                    }
                    finally
                    {
                        MonsterAI.VolleyPinLiveForTest = false;
                        pick.VolleyClearForTest();
                        pick.ResetForTest(home, aware);
                        pick.transform.rotation = rot;
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_VOLLEYPIN rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
