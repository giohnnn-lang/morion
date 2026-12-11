using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class CanopyDappleTests
    {
        // LOOK_DAPPLE: the shade of a crown lands where the sun's ray through the crown centre meets the ground
        // (math check for a 45 degree sun: offset = crown height), no shade when the sun is below the horizon;
        // a throw-away tree placed next to the heroine is picked up and handed to the shaders with its shade
        // disc on the sun-away side, and the shader globals (count, spot settings) are set.
        [AddonSelfTest]
        static IEnumerator DappleTest(List<string> results)
        {
            var look = LookDirector.Instance != null ? LookDirector.Instance.Data : Data.LookProfile.LoadOrDefault();
            var L = new Vector3(1f, -1f, 0f).normalized;
            bool mathOk = CanopyDapple.ShadeCenter(new Vector3(0f, 4f, 0f), 0f, L, out var c45)
                          && Mathf.Abs(c45.x - 4f) < 0.01f && Mathf.Abs(c45.y) < 0.01f
                          && !CanopyDapple.ShadeCenter(new Vector3(0f, 4f, 0f), 0f, new Vector3(1f, 0.2f, 0f).normalized, out _);
            var d = CanopyDapple.Instance;
            if (!look.DappleEnabled) { results.Add($"LOOK_DAPPLE off in profile math={mathOk} {(mathOk ? "PASS" : "FAIL")}"); yield break; }
            if (d == null) { results.Add("LOOK_DAPPLE no CanopyDapple FAIL"); yield break; }

            Transform player = null;
            foreach (var cb in Object.FindObjectsByType<Combat.Combatant>(FindObjectsSortMode.None)) if (cb.IsPlayer) { player = cb.transform; break; }
            Light sun = RenderSettings.sun;
            if (sun == null) foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional && l.isActiveAndEnabled) { sun = l; break; }
            if (player == null || sun == null || sun.transform.forward.y > -0.1f)
            {
                results.Add($"LOOK_DAPPLE trees={d.TreeCount} math={mathOk} (no heroine/sun up, live part skipped) {(mathOk ? "PASS" : "FAIL")}");
                yield break;
            }

            // throw-away tree 2 m beside the heroine (no collider, so nothing blocks her)
            var tree = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(tree.GetComponent<Collider>());
            tree.name = "DappleSelfTestTree";
            tree.transform.position = player.position + new Vector3(2f, 2.5f, 0f);
            tree.transform.localScale = new Vector3(2f, 5f, 2f);
            d.AddTree(tree.transform, look);
            yield return null; yield return null;

            Vector3 Ls = sun.transform.forward;
            CanopyDapple.ShadeCenter(new Vector3(tree.transform.position.x, player.position.y + 5f * look.DappleCrownHeight, tree.transform.position.z), player.position.y, Ls, out var want);
            bool found = false;
            for (int i = 0; i < d.ActiveCount; i++)
            {
                var v = d.PackedAt(i);
                if (Mathf.Abs(v.x - want.x) < 0.05f && Mathf.Abs(v.y - want.z) < 0.05f && v.z > 0.5f) { found = true; break; }
            }
            float count = Shader.GetGlobalFloat("_MorionCanopyCount");
            Vector4 spot = Shader.GetGlobalVector("_MorionDapple");
            d.RemoveTree(tree.transform);
            Object.Destroy(tree);

            bool ok = mathOk && found && count >= 1f && spot.w > 0f;
            results.Add($"LOOK_DAPPLE trees={d.TreeCount} active={d.ActiveCount} testTree={found} count={count:F0} spot={1f / Mathf.Max(spot.x, 1e-4f):F2}m math={mathOk} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
