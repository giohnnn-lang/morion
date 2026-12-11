using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class BossPulseTests
    {
        // MMOTION_BOSS: on a throw-away test body with the boss asset, the mesh goes under a MotionPivot at its
        // base; a windup pose (crouch back + tilt) visibly moves and tilts it, the root scale is never touched,
        // the pose release counts a slam and the pivot returns to rest. A live scene boss must have its pivot too.
        [AddonSelfTest]
        static IEnumerator BossMotionTest(List<string> results)
        {
            var profile = Resources.Load<CreatureMotionProfile>("MorionMotion/Creature_slime_king");
            if (profile == null || !profile.BossDetails) { results.Add("MMOTION_BOSS boss profile missing/off FAIL"); yield break; }

            string scene = "none";
            foreach (var bp in Object.FindObjectsByType<BossPulse>(FindObjectsSortMode.None))
            {
                var c = bp.GetComponent<Combatant>();
                if (bp.isActiveAndEnabled && (c == null || !c.IsDead)) scene = bp.Pivot != null ? "pivot" : "NO-PIVOT";
            }

            var go = new GameObject("BossPulseSelfTest");
            go.transform.position = new Vector3(0f, -400f, 0f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localScale = new Vector3(2f, 2f, 2f);
            var boss = go.AddComponent<BossPulse>();
            boss.Profile = profile;
            yield return null; yield return null;
            var pivot = boss.Pivot;
            bool ok = false;
            string line;
            if (pivot == null) line = "no pivot built";
            else
            {
                Vector3 rootScale0 = go.transform.localScale;
                Vector3 lp0 = pivot.localPosition; Quaternion lr0 = pivot.localRotation;
                bool atBase = Mathf.Abs(pivot.position.y - go.transform.position.y) < 0.05f;
                int slams0 = boss.Slams;
                boss.DebugPose(true, new Vector3(0f, 0f, -0.25f), new Vector3(1.18f, 0.78f, 1.18f), -10f);   // windup
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.2f) yield return null;
                float moved = go.transform.TransformVector(pivot.localPosition - lp0).magnitude;
                float tilted = Quaternion.Angle(pivot.localRotation, lr0);
                boss.DebugPose(true, new Vector3(0f, 0.3f, 0.5f), Vector3.one, 20f);                          // pounce
                yield return null; yield return null;
                boss.DebugPose(true, Vector3.zero, Vector3.one, 0f);                                           // land
                yield return null; yield return null;
                bool slam = boss.Slams > slams0;
                boss.DebugPose(false);
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 2.5f) yield return null;
                float back = go.transform.TransformVector(pivot.localPosition - lp0).magnitude;
                bool rootKept = (go.transform.localScale - rootScale0).sqrMagnitude < 1e-10f;
                ok = atBase && moved > 0.3f && tilted > 3f && slam && back < 0.05f && rootKept && scene != "NO-PIVOT";
                line = $"atBase={atBase} moved={moved:F2}m tilt={tilted:F1}deg slam={slam} back={back:F2}m rootScaleKept={rootKept} sceneBoss={scene}";
            }
            Object.Destroy(go);
            results.Add($"MMOTION_BOSS {line} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
