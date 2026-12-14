using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class NpcThunderTests
    {
        // NPC_THUNDERDUCK: rule: a faint rumble below the threshold brings nothing, a near one scales with nearness;
        // the duck and the peek are 0 at both ends and never past 1, and the peek comes after the duck's deepest
        // point. Live (a throwaway villager under the map, stepped directly, a rumble fed straight in): a near rumble
        // makes it duck once (bent forward, squashed, trembling), then tip back to peek up, then settle upright;
        // a faint rumble does nothing.
        [AddonSelfTest]
        static IEnumerator NpcThunderTest(List<string> results)
        {
            bool rule = NpcLife.ThunderAmpFor(true, 0.1f, 0.2f) < 1e-4f && Mathf.Abs(NpcLife.ThunderAmpFor(true, 0.7f, 0.2f) - 0.7f) < 1e-4f
                && NpcLife.ThunderAmpFor(false, 1f, 0.2f) < 1e-4f;
            float maxDuck = 0f, maxPeek = 0f, duckAt = 0f, peekAt = 0f;
            for (int i = 0; i <= 400; i++)
            {
                float u = i / 400f, d = NpcLife.DuckCurve(u), p = NpcLife.PeekCurve(u);
                if (d > maxDuck) { maxDuck = d; duckAt = u; }
                if (p > maxPeek) { maxPeek = p; peekAt = u; }
            }
            rule &= NpcLife.DuckCurve(0f) < 1e-4f && NpcLife.DuckCurve(1f) < 1e-4f && NpcLife.PeekCurve(0f) < 1e-4f && NpcLife.PeekCurve(1f) < 1e-4f
                && maxDuck <= 1f + 1e-4f && maxDuck > 0.99f && maxPeek <= 1f + 1e-4f && maxPeek > 0.99f && peekAt > duckAt;

            var life = NpcLife.Instance;
            var L = Morion.UiSkin.Look;
            if (life == null || L == null || !L.NpcLifeEnabled || !L.NpcThunderEnabled)
            {
                results.Add($"NPC_THUNDERDUCK no NpcLife or off (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var root = new GameObject("NpcThunderTestRoot");
            var vis = new GameObject("Visual");
            float duck = 0f, sag = 0f, peek = 0f, tremble = 0f, endPitch = 999f;
            int ducks = 0, faint = 0;
            try
            {
                root.transform.position = new Vector3(0f, -580f, 0f);
                vis.transform.SetParent(root.transform, false);
                var n = new NpcLife.Npc { Root = root.transform, Visual = vis.transform, BasePos = Vector3.zero, BaseRot = Quaternion.identity, BaseScale = Vector3.one };
                const float dt = 0.02f;
                int d0 = life.ThunderDucks;
                life.ThunderHitForTest(n, 1f);
                float span = Mathf.Max(0f, L.NpcThunderSpread) + Mathf.Max(0.2f, L.NpcThunderSeconds) + 0.2f;
                for (int i = 0; i < Mathf.CeilToInt(span / dt); i++)
                {
                    life.Step(n, L, dt, null);
                    duck = Mathf.Max(duck, n.ThunderPitch); peek = Mathf.Min(peek, n.ThunderPitch);
                    sag = Mathf.Max(sag, n.ThunderSag); tremble = Mathf.Max(tremble, Mathf.Abs(n.ThunderRoll));
                }
                endPitch = n.ThunderPitch;
                ducks = life.ThunderDucks - d0;
                int f0 = life.ThunderDucks;
                life.ThunderHitForTest(n, Mathf.Clamp01(L.NpcThunderFrom) * 0.5f);
                for (int i = 0; i < Mathf.CeilToInt(span / dt); i++) life.Step(n, L, dt, null);
                faint = life.ThunderDucks - f0;
            }
            finally { Object.Destroy(root); }
            bool live = ducks == 1 && duck > L.NpcThunderDuckDeg * 0.9f && sag > L.NpcThunderSquash * 0.9f
                && peek < -L.NpcThunderPeekDeg * 0.9f && tremble > L.NpcThunderTrembleDeg * 0.3f
                && Mathf.Abs(endPitch) < 1e-3f && faint == 0;
            bool ok = rule && live;
            results.Add($"NPC_THUNDERDUCK rule={rule} ducks={ducks} duck={duck:F1} sag={sag:F3} peek={peek:F1} tremble={tremble:F1} end={endPitch:F2} faint={faint} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
