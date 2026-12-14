using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class NpcChestTests
    {
        // NPC_CHESTPEEK: rule: the tiptoe is 0 at both ends and full mid-way. Live (a throwaway villager under the
        // map, stepped directly, a chest opening fed straight in off to its side): it turns toward the chest, rises
        // taller on tiptoe and leans in, hops once part-way, and is back to its own height and no lean by the end.
        [AddonSelfTest]
        static IEnumerator NpcChestTest(List<string> results)
        {
            bool rule = NpcLife.ChestTiptoeCurve(0f) < 1e-4f && NpcLife.ChestTiptoeCurve(1f) < 1e-4f
                && Mathf.Abs(NpcLife.ChestTiptoeCurve(0.45f) - 1f) < 1e-4f
                && NpcLife.ChestTiptoeCurve(0.1f) > 0f && NpcLife.ChestTiptoeCurve(0.1f) < 1f;

            var life = NpcLife.Instance;
            var L = Morion.UiSkin.Look;
            if (life == null || L == null || !L.NpcLifeEnabled || !L.NpcChestEnabled)
            {
                results.Add($"NPC_CHESTPEEK no NpcLife or off (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var root = new GameObject("NpcChestTestRoot");
            var vis = new GameObject("Visual");
            float tall = 0f, lean = 0f, hop = 0f, yawMid = 0f, want = 0f, endSag = 1f, endPitch = 1f;
            int peeks = 0;
            try
            {
                root.transform.position = new Vector3(0f, -620f, 0f);
                root.transform.rotation = Quaternion.identity;
                vis.transform.SetParent(root.transform, false);
                var n = new NpcLife.Npc { Root = root.transform, Visual = vis.transform, BasePos = Vector3.zero, BaseRot = Quaternion.identity, BaseScale = Vector3.one };
                const float dt = 0.02f;
                for (int i = 0; i < 30; i++) life.Step(n, L, dt, null);
                Vector3 chest = root.transform.position + new Vector3(5f, 0f, 4f);
                want = NpcLife.FaceYaw(root.transform, chest, L.NpcMaxTurn);
                int p0 = life.ChestPeeks;
                life.ChestPeekForTest(n, chest);
                float len = Mathf.Max(0.3f, L.NpcChestSeconds);
                int steps = Mathf.CeilToInt(len / dt) + 3;
                for (int i = 0; i < steps; i++)
                {
                    life.Step(n, L, dt, null);
                    tall = Mathf.Max(tall, -n.ChestSag); lean = Mathf.Max(lean, n.ChestPitch); hop = Mathf.Max(hop, n.Bounce);
                    if (i == Mathf.RoundToInt(steps * 0.6f)) yawMid = n.Yaw;
                }
                endSag = n.ChestSag; endPitch = n.ChestPitch;
                peeks = life.ChestPeeks - p0;
            }
            finally { Object.Destroy(root); }
            bool live = peeks == 1 && tall > L.NpcChestTiptoe * 0.9f && lean > L.NpcChestLeanDeg * 0.9f
                && (L.NpcChestHop <= 0.01f || hop > L.NpcGreetBounce * L.NpcChestHop * 0.3f)
                && Mathf.Abs(want) > 20f && Mathf.Abs(yawMid - want) < 8f
                && Mathf.Abs(endSag) < 1e-4f && Mathf.Abs(endPitch) < 1e-4f;
            bool ok = rule && live;
            results.Add($"NPC_CHESTPEEK rule={rule} peeks={peeks} tall={tall:F3} lean={lean:F1} hop={hop:F3} yaw={yawMid:F0}~{want:F0} end={endSag:F3}/{endPitch:F2} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
