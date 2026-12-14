using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class NpcBeckonTests
    {
        // NPC_BECKON: rule: beckons only with something for her, with her between greeting range and beckon range;
        // each lean is 0 at both ends and never past 1. Live (a throwaway villager under the map, stepped directly,
        // her held in beckon range off to its side): with an offer it turns to her, beckons at least twice (hops and
        // leans toward her); with nothing to offer it does not beckon; with her close, the beckon stops.
        [AddonSelfTest]
        static IEnumerator NpcBeckonTest(List<string> results)
        {
            bool rule = NpcLife.BeckonOn(true, true, 8f, 4.5f, 12f) && !NpcLife.BeckonOn(true, false, 8f, 4.5f, 12f)
                && !NpcLife.BeckonOn(true, true, 3f, 4.5f, 12f) && !NpcLife.BeckonOn(true, true, 13f, 4.5f, 12f)
                && !NpcLife.BeckonOn(false, true, 8f, 4.5f, 12f);
            float leanMax = 0f;
            for (int i = 0; i <= 200; i++) leanMax = Mathf.Max(leanMax, NpcLife.BeckonLean(i / 200f));
            rule &= NpcLife.BeckonLean(0f) < 1e-4f && NpcLife.BeckonLean(1f) < 1e-4f && leanMax <= 1f + 1e-4f && leanMax > 0.99f;

            var life = NpcLife.Instance;
            var L = Morion.UiSkin.Look;
            if (life == null || L == null || !L.NpcLifeEnabled || !L.NpcBeckonEnabled || L.NpcBeckonRange <= L.NpcFaceRange + 0.5f)
            {
                results.Add($"NPC_BECKON no NpcLife, off or no room between ranges (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var root = new GameObject("NpcBeckonTestRoot");
            var vis = new GameObject("Visual");
            float yaw = 0f, want = 0f, lean = 0f, hop = 0f, closeW = 1f;
            int beckons = 0, idle = 0;
            try
            {
                life.NightForTest = 0f;   // by day: a dozing villager doesn't beckon (NpcLife.Doze)
                root.transform.position = new Vector3(0f, -660f, 0f);
                root.transform.rotation = Quaternion.identity;
                vis.transform.SetParent(root.transform, false);
                var n = new NpcLife.Npc { Root = root.transform, Visual = vis.transform, BasePos = Vector3.zero, BaseRot = Quaternion.identity, BaseScale = Vector3.one };
                const float dt = 0.02f;
                float dist = (L.NpcFaceRange + L.NpcBeckonRange) * 0.5f;
                Vector3 her = root.transform.position + new Vector3(dist * 0.6f, 0f, dist * 0.8f);
                want = NpcLife.FaceYaw(root.transform, her, L.NpcMaxTurn);
                float run = 1f / Mathf.Max(0.05f, L.NpcBeckonRate) + Mathf.Max(0.3f, L.NpcBeckonGap) * 1.5f + 0.4f;
                // nothing to offer: no beckon
                n.OfferForTest = false;
                int b0 = life.Beckons;
                for (int i = 0; i < Mathf.CeilToInt(run / dt); i++) life.Step(n, L, dt, her);
                idle = life.Beckons - b0;
                // an offer: turns to her and beckons
                n.OfferForTest = true;
                int b1 = life.Beckons;
                for (int i = 0; i < Mathf.CeilToInt(run / dt); i++) { life.Step(n, L, dt, her); lean = Mathf.Max(lean, n.BeckonPitch); hop = Mathf.Max(hop, n.Bounce); }
                yaw = n.Yaw;
                beckons = life.Beckons - b1;
                // she comes close: the beckon stops
                Vector3 close = root.transform.position + root.transform.forward * (L.NpcFaceRange * 0.5f);
                for (int i = 0; i < Mathf.CeilToInt((1f / Mathf.Max(0.05f, L.NpcBeckonRate) + 0.2f) / dt); i++) life.Step(n, L, dt, close);
                closeW = n.BeckonW;
            }
            finally { life.NightForTest = null; Object.Destroy(root); }
            bool live = idle == 0 && beckons >= 2 && Mathf.Abs(want) > 20f && Mathf.Abs(yaw - want) < 6f
                && lean > L.NpcBeckonLeanDeg * 0.7f && hop > L.NpcGreetBounce * L.NpcBeckonHop * 0.3f && closeW < 1e-4f;
            bool ok = rule && live;
            results.Add($"NPC_BECKON rule={rule} idle={idle} beckons={beckons} yaw={yaw:F0}~{want:F0} lean={lean:F1} hop={hop:F3} close={closeW:F2} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
