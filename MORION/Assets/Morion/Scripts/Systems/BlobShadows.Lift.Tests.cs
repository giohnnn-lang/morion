using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;

namespace Morion.Systems
{
    public static class BlobLiftTests
    {
        // LOOK_BLOBLIFT: a body lifted above its root adds that height, one sunk below adds none, and the shadow
        // centre follows its sideways offset by the share; live: a throw-away creature on a test floor whose body
        // hops 0.6 m up and 0.3 m forward gets a fainter, wider shadow that moves 0.3 m with it.
        [AddonSelfTest]
        static IEnumerator BlobLiftTest(List<string> results)
        {
            BlobShadows.LiftedShadow(new Vector3(1f, 2f, 3f), new Vector3(1.4f, 2.5f, 2.8f), 1f, 1f, out Vector3 c1, out float l1);
            BlobShadows.LiftedShadow(new Vector3(1f, 2f, 3f), new Vector3(1.4f, 1.8f, 2.8f), 1f, 0.5f, out Vector3 c2, out float l2);
            bool rule = Mathf.Abs(l1 - 0.5f) < 1e-4f && (c1 - new Vector3(1.4f, 2f, 2.8f)).sqrMagnitude < 1e-8f
                && l2 == 0f && (c2 - new Vector3(1.2f, 2f, 2.9f)).sqrMagnitude < 1e-8f;

            var s = BlobShadows.Instance;
            var look = LookDirector.Instance != null ? LookDirector.Instance.Data : Data.LookProfile.LoadOrDefault();
            if (s == null || !look.BlobShadowsEnabled || !look.BlobFollowVisual)
            {
                results.Add($"LOOK_BLOBLIFT no shadows or lift off (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            var root = new GameObject("BlobLiftSelfTest");
            root.transform.position = new Vector3(-80f, -620f, 0f);
            float aRest = 0f, aHop = 0f, wRest = 0f, wHop = 0f, moved = 0f; bool found = false;
            try
            {
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.transform.SetParent(root.transform, false);
                floor.transform.localScale = new Vector3(8f, 0.2f, 8f);
                floor.transform.localPosition = new Vector3(0f, -0.1f, 0f);
                var bodyGo = new GameObject("BlobLiftBody");
                bodyGo.transform.SetParent(root.transform, false);
                var visual = new GameObject("Visual").transform;
                visual.SetParent(bodyGo.transform, false);
                var bounce = bodyGo.AddComponent<MonsterBounce>();
                bounce.enabled = false;   // it would move the body itself; here the test moves it
                bounce.Visual = visual;
                var body = bodyGo.AddComponent<Combatant>();
                Physics.SyncTransforms();
                yield return null;
                s.ScanNow();
                yield return null; yield return null;
                var q = s.BlobOf(body);
                found = q != null;
                if (found)
                {
                    aRest = s.AlphaOf(body); wRest = q.localScale.x;
                    float xRest = q.position.x;
                    visual.localPosition = new Vector3(0.3f, 0.6f, 0f);
                    yield return null; yield return null;
                    aHop = s.AlphaOf(body); wHop = q.localScale.x;
                    moved = q.position.x - xRest;
                }
            }
            finally { Object.Destroy(root); }

            float wantFade = 0.6f * look.BlobLiftShare / Mathf.Max(0.05f, look.BlobFadeHeight);
            float wantMove = 0.3f * Mathf.Clamp01(look.BlobFollowXZShare);
            bool live = found && aRest > 0.9f && Mathf.Abs((aRest - aHop) - wantFade) < 0.02f && (look.BlobGrowPerMeter <= 0f || wHop > wRest)
                && Mathf.Abs(moved - wantMove) < 0.01f;
            bool ok = rule && live;
            results.Add($"LOOK_BLOBLIFT rule={rule} found={found} a {aRest:F2}->{aHop:F2} (fade {wantFade:F2}) width {wRest:F2}->{wHop:F2} moved={moved:F3}/{wantMove:F3} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
