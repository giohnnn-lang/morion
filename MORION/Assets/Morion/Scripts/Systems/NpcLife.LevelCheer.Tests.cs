using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class NpcLevelCheerTests
    {
        // NPC_LEVELCHEER: rule: each villager's delay stays within the spread. Live (a throwaway villager under the
        // map, stepped directly, a level-up cheer queued straight in with her off to its side and out of greeting
        // range): it cheers once (a double hop, through the usual cheer), and turns to face her.
        [AddonSelfTest]
        static IEnumerator NpcLevelCheerTest(List<string> results)
        {
            bool rule = true;
            for (int i = 0; i < 60; i++) { float d = NpcLife.LevelCheerDelay(i * 0.91f, 0.6f); rule &= d >= 0f && d <= 0.6f + 1e-4f; }
            rule &= NpcLife.LevelCheerDelay(3f, 0f) < 1e-4f;

            var life = NpcLife.Instance;
            var L = Morion.UiSkin.Look;
            if (life == null || L == null || !L.NpcLifeEnabled || !L.NpcLevelCheerEnabled || !L.NpcWatchEnabled)
            {
                results.Add($"NPC_LEVELCHEER no NpcLife or off (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var root = new GameObject("NpcLevelCheerTestRoot");
            var vis = new GameObject("Visual");
            float peak = 0f, yaw = 0f, want = 0f;
            int levelCheers = 0, cheers = 0;
            try
            {
                root.transform.position = new Vector3(0f, -600f, 0f);
                root.transform.rotation = Quaternion.identity;
                vis.transform.SetParent(root.transform, false);
                var n = new NpcLife.Npc { Root = root.transform, Visual = vis.transform, BasePos = Vector3.zero, BaseRot = Quaternion.identity, BaseScale = Vector3.one };
                const float dt = 0.02f;
                Vector3 her = root.transform.position + new Vector3(-(L.NpcFaceRange + 4f), 0f, 3f);
                want = NpcLife.FaceYaw(root.transform, her, L.NpcMaxTurn);
                int lc0 = life.LevelCheers, c0 = life.Cheers;
                life.LevelCheerForTest(n, her);
                float run = Mathf.Max(0f, L.NpcLevelCheerSpread) + 1.2f;
                for (int i = 0; i < Mathf.CeilToInt(run / dt); i++) { life.Step(n, L, dt, null); peak = Mathf.Max(peak, Mathf.Abs(n.Bounce)); }
                yaw = n.Yaw;
                levelCheers = life.LevelCheers - lc0; cheers = life.Cheers - c0;
            }
            finally { Object.Destroy(root); }
            bool live = levelCheers == 1 && cheers == 1 && peak > L.NpcCheerBounce * 0.4f
                && Mathf.Abs(want) > 20f && Mathf.Abs(yaw - want) < 8f;
            bool ok = rule && live;
            results.Add($"NPC_LEVELCHEER rule={rule} cheers={levelCheers}/{cheers} hop={peak:F3} yaw={yaw:F0}~{want:F0} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
