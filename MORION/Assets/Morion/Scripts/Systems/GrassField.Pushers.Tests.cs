using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;

namespace Morion.Systems
{
    public static class GrassPushersTests
    {
        // LOOK_GRASSPUSH: a creature standing near the heroine is sent to the grass shader as a pusher (its feet
        // and a radius of its collider's size plus GrassPushersPad), nearest first; pushers stay within
        // GrassPushersRange of her; one that goes away (inactive) drops out; the grass material carries the bend.
        [AddonSelfTest]
        static IEnumerator PushersTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.GrassEnabled || !L.GrassPushersEnabled || L.GrassPushersMax <= 0) { results.Add("LOOK_GRASSPUSH off in profile PASS"); yield break; }
            var g = GrassField.Instance;
            if (g == null) { results.Add("LOOK_GRASSPUSH no GrassField FAIL"); yield break; }
            if (!g.HasGround) { results.Add("LOOK_GRASSPUSH no Morion/Ground in scene (skipped) PASS"); yield break; }

            Vector3 at = g.Focus + new Vector3(0.9f, 0f, 0.4f);
            var go = new GameObject("GrassPushProbe");
            go.transform.position = at;
            var cap = go.AddComponent<CapsuleCollider>();
            cap.radius = 0.5f; cap.height = 1.2f; cap.center = Vector3.up * 0.6f;
            go.AddComponent<Combatant>();
            g.RescanPushersForTest();
            yield return null; yield return null;

            bool found = false; float radius = 0f; bool sorted = true, inRange = true; float prev = -1f;
            for (int i = 0; i < g.ActivePushers; i++)
            {
                var p = g.PusherOf(i);
                float d = new Vector2(p.x - g.Focus.x, p.z - g.Focus.z).magnitude;
                if (d < prev - 0.001f) sorted = false;
                prev = d;
                if (d > L.GrassPushersRange + 0.01f) inRange = false;
                if (new Vector2(p.x - at.x, p.z - at.z).magnitude < 0.05f) { found = true; radius = p.w; }
            }
            float want = 0.5f + L.GrassPushersPad;
            bool radiusOk = found && Mathf.Abs(radius - want) < 0.05f;
            int before = g.ActivePushers;

            go.SetActive(false);
            yield return null; yield return null;
            bool dropped = true;
            for (int i = 0; i < g.ActivePushers; i++)
                if (new Vector2(g.PusherOf(i).x - at.x, g.PusherOf(i).z - at.z).magnitude < 0.05f) dropped = false;
            Object.Destroy(go);
            g.RescanPushersForTest();

            bool matOk = Mathf.Abs(g.MaterialPushOthers - L.GrassPushersStrength) < 0.001f;
            bool ok = found && radiusOk && sorted && inRange && dropped && matOk && before <= Mathf.Min(L.GrassPushersMax, GrassField.MaxPushers);
            results.Add($"LOOK_GRASSPUSH pushers={before} found={found} r={radius:F2}/{want:F2} sorted={sorted} inRange={inRange} dropped={dropped} bend={g.MaterialPushOthers:F2} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
