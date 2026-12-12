using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterSpacingTests
    {
        // MMOTION_SPACING: a neighbour inside the radius pushes straight away, harder when closer, nothing at or past
        // the radius or exactly on top; pushes add up but stay capped at 1; in biting range only the sideways part is
        // kept, so it circles her instead of backing off; live: every live monster's push this frame is within its
        // move speed times the strength.
        [AddonSelfTest]
        static IEnumerator SpacingTest(List<string> results)
        {
            Vector3 o = Vector3.zero;
            Vector3 near = MonsterAI.SpacingPush(o, new Vector3(0.325f, 0f, 0f), 1.3f);      // a quarter of the radius away
            Vector3 far = MonsterAI.SpacingPush(o, new Vector3(0f, 0f, 1.3f), 1.3f);
            Vector3 same = MonsterAI.SpacingPush(o, o, 1.3f);
            bool push = (near - new Vector3(-0.75f, 0f, 0f)).magnitude < 1e-4f && far == Vector3.zero && same == Vector3.zero
                && MonsterAI.SpacingPush(o, new Vector3(0.65f, 5f, 0f), 1.3f).y == 0f;
            var two = new List<Vector3> { new Vector3(0.1f, 0f, 0f), new Vector3(0f, 0f, 0.1f) };
            Vector3 sum = MonsterAI.SpacingSum(o, two, 1.3f, Vector3.forward, false);
            Vector3 side = MonsterAI.SpacingSum(o, new List<Vector3> { new Vector3(0.3f, 0f, -0.3f) }, 1.3f, Vector3.forward, true);
            Vector3 none = MonsterAI.SpacingSum(o, new List<Vector3>(), 1.3f, Vector3.forward, true);
            bool rule = push && Mathf.Abs(sum.magnitude - 1f) < 1e-4f && sum.x < 0f && sum.z < 0f
                && Mathf.Abs(side.z) < 1e-4f && side.x < -0.1f && none == Vector3.zero;

            yield return null;
            int n = 0; float worst = 0f; bool liveOk = true;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai.Data == null || ai.Motion == null) continue;
                n++;
                float cap = ai.Data.MoveSpeed * Mathf.Max(0f, ai.Motion.SpacingStrength) + 1e-3f;
                worst = Mathf.Max(worst, ai.SpacingNow / Mathf.Max(1e-3f, cap));
                if (ai.SpacingNow > cap) liveOk = false;
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_SPACING push={push} rule={rule} monsters={n} worstShare={worst:0.00} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
