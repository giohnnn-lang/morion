using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;
using Morion.Player;

namespace Morion.Combat
{
    public static class TargetRingTests
    {
        // LOOK_TARGETRING: with a creature closer to the heroine than any other, the ring picks it (the one her
        // swing would turn toward), fades in under it on the ground with a radius from its footprint, flashes
        // when it is hit and fades away when it is gone; nothing beyond TargetRingRange is picked.
        [AddonSelfTest]
        static IEnumerator RingTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.TargetRingEnabled) { results.Add("LOOK_TARGETRING off in profile PASS"); yield break; }
            var ring = TargetRing.Instance;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ring == null || ctl == null) { results.Add("LOOK_TARGETRING no ring/heroine (skipped) PASS"); yield break; }
            if (!ring.HasMaterial) { results.Add("LOOK_TARGETRING no Morion/Ring material FAIL"); yield break; }
            if (Morion.MenuState.AnyOpen) { results.Add("LOOK_TARGETRING a menu is open (skipped) PASS"); yield break; }

            var root = ctl.transform;
            Vector3 at = root.position + root.forward * 0.9f;
            var go = new GameObject("TargetRingProbe");
            go.transform.position = at;
            var cap = go.AddComponent<CapsuleCollider>();
            cap.radius = 0.4f; cap.height = 1f; cap.center = Vector3.up * 0.5f; cap.isTrigger = true;   // no shove on her
            var body = go.AddComponent<Combatant>();
            body.Init(1000f, 0f);
            ring.ResetForTest();

            float t = 0f;
            while (t < 0.4f) { t += Time.deltaTime; yield return null; }
            bool picked = ring.Target == body;
            float alpha = ring.Alpha;
            bool under = new Vector2(ring.Position.x - at.x, ring.Position.z - at.z).magnitude < 0.1f && Mathf.Abs(ring.Position.y - root.position.y) < 1f;
            // trigger colliders don't give a footprint, so the fallback radius applies
            float wantR = TargetRing.RingRadius(go.transform, L);
            bool radiusOk = Mathf.Abs(ring.Radius - wantR) < 0.05f;
            bool drawn = ring.Draws == 1;

            body.TakeDamage(1f, Vector3.zero, 0f);
            yield return null;
            float pulse = ring.Pulse;

            var far = ring.PickTarget(root.position + Vector3.up * 500f, L.TargetRingRange);   // nothing up there

            go.SetActive(false);
            t = 0f;
            while (t < Mathf.Max(0.3f, L.TargetRingFade * 3f)) { t += Time.deltaTime; yield return null; }
            bool gone = ring.Target != body && (ring.Target != null || ring.Alpha < 0.05f);
            Object.Destroy(go);

            bool ok = picked && alpha > 0.9f && under && radiusOk && drawn && pulse > 0.3f && far == null && gone;
            results.Add($"LOOK_TARGETRING picked={picked} alpha={alpha:F2} under={under} r={ring.Radius:F2}/{wantR:F2} drawn={drawn} pulse={pulse:F2} far={(far == null ? "none" : far.name)} gone={gone} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
