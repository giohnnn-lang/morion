using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class NpcGlanceTests
    {
        // LOOK_NPCGLANCE: a glance turns between the min and max angle to either side and never past NpcMaxTurn;
        // the sway never leans past NpcSwayDeg; live (a throwaway villager under the map, stepped directly): left
        // alone for 30 s it glances at least twice, turns well off its facing and comes back near its own facing
        // between glances, and leans; with her near, the glance is dropped and it turns to her.
        [AddonSelfTest]
        static IEnumerator NpcGlanceTest(List<string> results)
        {
            bool rule = Mathf.Approximately(NpcLife.GlanceYawFor(0f, 0f, 18f, 40f, 70f), -18f)
                && Mathf.Approximately(NpcLife.GlanceYawFor(0.9f, 1f, 18f, 40f, 70f), 40f)
                && Mathf.Approximately(NpcLife.GlanceYawFor(0.9f, 1f, 18f, 40f, 25f), 25f);
            float maxSway = 0f;
            for (int i = 0; i < 400; i++) maxSway = Mathf.Max(maxSway, Mathf.Abs(NpcLife.SwayRoll(i * 0.37f, 1.2f, 0.11f)));
            rule &= maxSway <= 1.2f + 1e-4f && maxSway > 0.6f;

            var life = NpcLife.Instance;
            var L = Morion.UiSkin.Look;
            if (life == null || L == null || !L.NpcLifeEnabled || !L.NpcGlanceEnabled)
            {
                results.Add($"LOOK_NPCGLANCE no NpcLife or off (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var root = new GameObject("NpcGlanceTestRoot");
            var vis = new GameObject("Visual");
            int glances = 0; float maxYaw = 0f, minBetween = 999f, maxRoll = 0f, nearYaw = 0f; bool dropped = false;
            try
            {
                life.NightForTest = 0f;   // by day: a dozing villager doesn't glance about (NpcLife.Doze)
                root.transform.position = new Vector3(0f, -500f, 0f);
                vis.transform.SetParent(root.transform, false);
                var n = new NpcLife.Npc { Root = root.transform, Visual = vis.transform, BasePos = Vector3.zero, BaseRot = Quaternion.identity, BaseScale = Vector3.one };
                int g0 = life.Glances;
                const float dt = 0.02f;
                for (int i = 0; i < 1500; i++)
                {
                    life.Step(n, L, dt, null);
                    bool glancing = n.GlanceLeft > 0f;
                    maxYaw = Mathf.Max(maxYaw, Mathf.Abs(n.Yaw));
                    maxRoll = Mathf.Max(maxRoll, Mathf.Abs(n.Roll));
                    if (!glancing && life.Glances > g0) minBetween = Mathf.Min(minBetween, Mathf.Abs(n.Yaw));
                }
                glances = life.Glances - g0;
                // force a glance, then bring her near in front: the glance is dropped and it faces her
                n.GlanceWait = 0.001f; n.GlanceLeft = 0f;
                life.Step(n, L, dt, null);
                Vector3 her = root.transform.position + root.transform.forward * 2f + root.transform.right * 1.2f;
                for (int i = 0; i < 100; i++) life.Step(n, L, dt, her);
                dropped = n.GlanceLeft <= 0f;
                nearYaw = n.Yaw;
            }
            finally { life.NightForTest = null; Object.Destroy(root); }
            float faceYaw = Mathf.Atan2(1.2f, 2f) * Mathf.Rad2Deg;
            bool live = glances >= 2 && maxYaw > L.NpcGlanceMinDeg * 0.8f && maxYaw <= Mathf.Min(L.NpcGlanceMaxDeg, L.NpcMaxTurn) + 0.5f
                && minBetween < 6f && maxRoll > L.NpcSwayDeg * 0.5f && dropped && Mathf.Abs(nearYaw - faceYaw) < 3f;
            bool ok = rule && live;
            results.Add($"LOOK_NPCGLANCE rule={rule} glances={glances} maxYaw={maxYaw:0.0} between={minBetween:0.0} roll={maxRoll:0.00} dropped={dropped} near={nearYaw:0.0}/{faceYaw:0.0} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
