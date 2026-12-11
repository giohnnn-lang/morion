using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class LookLootTests
    {
        // HMOTION_LOOKLOOT: only a resting drop within LookLootRange is lookable; live: a drop resting 3 m in
        // front of her becomes her look target (unless a monster in range takes her eyes first).
        [AddonSelfTest]
        static IEnumerator LookLootTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var P = m != null ? m.Profile : null;
            bool rule = HeroineMotion.LootLookable(LootFx.Phase.Rest, 2f, 5f) && !HeroineMotion.LootLookable(LootFx.Phase.Rest, 6f, 5f)
                && !HeroineMotion.LootLookable(LootFx.Phase.Arc, 2f, 5f) && !HeroineMotion.LootLookable(LootFx.Phase.Fly, 2f, 5f);
            var cat = ItemCatalog.Load();
            var item = cat != null ? cat.Create("moonlit_blade", 80) : null;
            if (m == null || P == null || !P.LookEnabled || !P.LookLootEnabled || item == null)
            {
                results.Add($"HMOTION_LOOKLOOT no heroine/look/item (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            Vector3 fwd = ctl.transform.forward; fwd.y = 0f; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
            Vector3 at = ctl.transform.position + fwd * Mathf.Min(3f, P.LookLootRange * 0.6f);
            var far = new GameObject("LookLootTestFar").transform;
            far.position = at + new Vector3(60f, 0f, 0f);   // the drop waits for this one, so it stays put
            var fx = LootFx.Spawn(at, item, far);
            if (fx == null) { Object.Destroy(far.gameObject); results.Add($"HMOTION_LOOKLOOT spawn failed rule={rule} FAIL"); yield break; }
            var L = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            for (float t = 0f; t < L.LootArcTime + 0.05f; t += 0.02f) fx.Step(0.02f);

            float t0 = Time.realtimeSinceStartup;
            bool looked = false;
            while (Time.realtimeSinceStartup - t0 < Mathf.Max(1f, P.LookScanInterval * 4f + 0.5f))
            {
                if (m.LookTarget == fx.Icon) { looked = true; break; }
                yield return null;
            }
            var other = m.LookTarget;
            bool monster = other != null && other.GetComponentInParent<MonsterAI>() != null;
            bool inFront = Vector3.Dot(fx.Icon.position - ctl.transform.position, ctl.transform.forward) > 0f;
            Object.Destroy(fx.gameObject);
            Object.Destroy(far.gameObject);
            string live = looked ? "looked=True" : monster ? "a monster had her eyes (not judged)" : !inFront ? "she turned away (not judged)" : $"looked=False target={(other != null ? other.name : "none")}";
            bool ok = rule && (looked || monster || !inFront);
            results.Add($"HMOTION_LOOKLOOT rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
