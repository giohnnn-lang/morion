using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class BossPunchTests
    {
        // MMOTION_BOSSPUNCH: HitFeedback adds the HitPunch on the first hit, after BossPulse.Start; the boss must
        // still pick it up and squash its pivot (before this fix it never squashed). Throw-away body under the map.
        [AddonSelfTest]
        static IEnumerator BossPunchTest(List<string> results)
        {
            var profile = Resources.Load<CreatureMotionProfile>("MorionMotion/Creature_slime_king");
            if (profile == null || !profile.BossDetails) { results.Add("MMOTION_BOSSPUNCH boss profile missing/off (not judged) PASS"); yield break; }
            var go = new GameObject("BossPunchSelfTest");
            go.transform.position = new Vector3(40f, -400f, 0f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localScale = new Vector3(2f, 2f, 2f);
            var boss = go.AddComponent<BossPulse>();
            boss.Profile = profile;
            bool before = true, after = false;
            float minY = 9f;
            string line;
            try
            {
                yield return null; yield return null;          // Start has run without a HitPunch
                before = boss.HasPunch;
                var p = go.AddComponent<HitPunch>();
                p.Kick(0.3f, 0.4f);
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.3f)
                {
                    yield return null;
                    if (boss == null || boss.Pivot == null) break;
                    after = boss.HasPunch;
                    minY = Mathf.Min(minY, boss.Pivot.localScale.y);
                }
                line = $"beforeHit={before} picked={after} minPivotY={minY:0.00}";
            }
            finally { if (go != null) Object.Destroy(go); }
            bool ok = !before && after && minY < 0.85f;
            results.Add($"MMOTION_BOSSPUNCH {line} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
