using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;

namespace Morion.Systems
{
    public static class BlobShadowsTests
    {
        // LOOK_BLOB: the heroine has a soft shadow on the ground right under her (within 5 cm of her feet in
        // x/z, at the ground height), visible while she stands; a throw-away body lifted 1.5 m above a test
        // floor gets a fainter, wider shadow on that floor than at 0.1 m.
        [AddonSelfTest]
        static IEnumerator BlobTest(List<string> results)
        {
            var s = BlobShadows.Instance;
            var look = LookDirector.Instance != null ? LookDirector.Instance.Data : Data.LookProfile.LoadOrDefault();
            if (!look.BlobShadowsEnabled) { results.Add("LOOK_BLOB off in profile PASS"); yield break; }
            if (s == null) { results.Add("LOOK_BLOB no BlobShadows FAIL"); yield break; }

            // Live heroine
            string hero = "none";
            Combatant player = null;
            foreach (var c in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer && !c.IsDead) { player = c; break; }
            bool heroOk = true;
            if (player != null)
            {
                s.ScanNow(); yield return null; yield return null;
                var q = s.BlobOf(player);
                if (q == null) { hero = "MISSING"; heroOk = false; }
                else
                {
                    Vector3 d = q.position - player.transform.position; d.y = 0f;
                    hero = $"off={d.magnitude * 100f:F1}cm a={s.AlphaOf(player):F2}";
                    heroOk = d.magnitude < 0.05f && s.AlphaOf(player) > 0.3f;
                }
            }

            // Throw-away floor + body far away
            var root = new GameObject("BlobSelfTest");
            root.transform.position = new Vector3(-60f, -600f, 0f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(root.transform, false);
            floor.transform.localScale = new Vector3(8f, 0.2f, 8f);
            floor.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            var bodyGo = new GameObject("BlobBody");
            bodyGo.transform.SetParent(root.transform, false);
            var cc = bodyGo.AddComponent<CharacterController>();
            cc.radius = 0.4f; cc.height = 1.6f; cc.center = new Vector3(0f, 0.8f, 0f);
            var body = bodyGo.AddComponent<Combatant>();
            yield return null;
            s.ScanNow();
            bodyGo.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            Physics.SyncTransforms();   // raycasts must see the moved test floor without waiting for a physics step
            yield return null; yield return null;
            var bq = s.BlobOf(body);
            float aLow = s.AlphaOf(body), wLow = bq != null ? bq.localScale.x : 0f;
            float yLow = bq != null ? bq.position.y - root.transform.position.y : -9f;
            bodyGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            Physics.SyncTransforms();
            yield return null; yield return null;
            float aHigh = s.AlphaOf(body), wHigh = bq != null ? bq.localScale.x : 0f;
            Object.Destroy(root);

            bool liftOk = bq != null && aLow > 0.8f && aHigh < aLow - 0.3f && wHigh > wLow && Mathf.Abs(yLow) < 0.06f;
            bool ok = heroOk && liftOk;
            results.Add($"LOOK_BLOB blobs={s.Count} hero={hero} test a {aLow:F2}->{aHigh:F2} width {wLow:F2}->{wHigh:F2}m onFloor={Mathf.Abs(yLow) < 0.06f} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
