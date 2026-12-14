using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class NpcWatchTests
    {
        // NPC_FIGHTWATCH: rule: range is flat distance; the watch weight is 0 at both ends and 1 in the middle; the
        // wince is 0 at both ends and never past 1. Live (a throwaway villager under the map, stepped directly, hits
        // fed straight in): a hit off to its side turns it toward the fight and leans it forward, without idle
        // glances; a kill there brings one cheer hop; once the hold runs out it turns back home; her getting hurt
        // makes it wince (lean back) once.
        [AddonSelfTest]
        static IEnumerator NpcWatchTest(List<string> results)
        {
            bool rule = NpcLife.WatchInRange(Vector3.zero, new Vector3(10f, 30f, 0f), 12f) && !NpcLife.WatchInRange(Vector3.zero, new Vector3(13f, 0f, 0f), 12f)
                && NpcLife.WatchWeight(0f, 3f) < 1e-4f && NpcLife.WatchWeight(3f, 3f) < 1e-4f && Mathf.Abs(NpcLife.WatchWeight(1.5f, 3f) - 1f) < 1e-4f;
            float maxWince = 0f;
            for (int i = 0; i <= 200; i++) maxWince = Mathf.Max(maxWince, NpcLife.WinceCurve(i * 0.0025f, 0.5f));
            rule &= NpcLife.WinceCurve(0f, 0.5f) < 1e-4f && NpcLife.WinceCurve(0.5f, 0.5f) < 1e-4f && maxWince <= 1f + 1e-4f && maxWince > 0.9f;

            var life = NpcLife.Instance;
            var L = Morion.UiSkin.Look;
            if (life == null || L == null || !L.NpcLifeEnabled || !L.NpcWatchEnabled)
            {
                results.Add($"NPC_FIGHTWATCH no NpcLife or off (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var root = new GameObject("NpcWatchTestRoot");
            var vis = new GameObject("Visual");
            float watchYaw = 0f, wantYaw = 0f, lean = 0f, homeYaw = 999f, winceMin = 0f;
            int cheers = 0, winces = 0, glances = 0;
            try
            {
                root.transform.position = new Vector3(0f, -560f, 0f);
                root.transform.rotation = Quaternion.identity;
                vis.transform.SetParent(root.transform, false);
                var n = new NpcLife.Npc { Root = root.transform, Visual = vis.transform, BasePos = Vector3.zero, BaseRot = Quaternion.identity, BaseScale = Vector3.one };
                const float dt = 0.02f;
                for (int i = 0; i < 50; i++) life.Step(n, L, dt, null);
                Vector3 fight = root.transform.position + new Vector3(6f, 0f, 3f);
                wantYaw = NpcLife.FaceYaw(root.transform, fight, L.NpcMaxTurn);
                int c0 = life.WatchCheers, g0 = life.Glances;
                life.WatchHitForTest(n, fight, 10f, true, false);
                float hold = Mathf.Max(0.1f, L.NpcWatchHold);
                for (int i = 0; i < Mathf.CeilToInt(hold * 0.6f / dt); i++) { life.Step(n, L, dt, null); lean = Mathf.Max(lean, n.WatchPitch); }
                watchYaw = n.Yaw;
                glances = life.Glances - g0;
                cheers = life.WatchCheers - c0;
                // hold runs out: back home (glances off for this part by starting the glance wait far off)
                n.GlanceWait = 999f;
                for (int i = 0; i < Mathf.CeilToInt((hold + 3f) / dt); i++) life.Step(n, L, dt, null);
                homeYaw = n.Yaw;
                // she is hurt in sight: a wince
                int w0 = life.WatchWinces;
                life.WatchHitForTest(n, fight, 5f, false, true);
                for (int i = 0; i < Mathf.CeilToInt(Mathf.Max(0.05f, L.NpcWatchWinceSeconds) / dt) + 2; i++) { life.Step(n, L, dt, null); winceMin = Mathf.Min(winceMin, n.WatchPitch); }
                winces = life.WatchWinces - w0;
            }
            finally { Object.Destroy(root); }
            bool live = Mathf.Abs(wantYaw) > 20f && Mathf.Abs(watchYaw - wantYaw) < 6f && lean > L.NpcWatchLeanDeg * 0.8f
                && glances == 0 && cheers == 1 && Mathf.Abs(homeYaw) < 3f
                && winces == 1 && winceMin < -L.NpcWatchWinceDeg * 0.8f;
            bool ok = rule && live;
            results.Add($"NPC_FIGHTWATCH rule={rule} yaw={watchYaw:F0}~{wantYaw:F0} lean={lean:F1} glances={glances} cheers={cheers} home={homeYaw:F1} winces={winces} wince={winceMin:F1} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
