using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class NpcRainTests
    {
        // NPC_RAIN: rule: the hunch follows wetness (0 when off); a stop counts only after a soaking and once it isn't
        // raining; the shake is 0 at both ends and never past 1; each villager's delay stays within the spread.
        // Live (a throwaway villager under the map, stepped directly, wetness forced): dry, it stands upright; soaked,
        // it hunches forward and squashes; a queued shake wiggles it side to side and counts once; the world check
        // keeps the soaking's peak while raining and lets go of it once the rain stops.
        [AddonSelfTest]
        static IEnumerator NpcRainTest(List<string> results)
        {
            bool rule = Mathf.Abs(NpcLife.RainHunchFor(true, 0.6f) - 0.6f) < 1e-4f && NpcLife.RainHunchFor(false, 1f) < 1e-4f
                && NpcLife.RainStopped(0.8f, false, 0.5f) && !NpcLife.RainStopped(0.8f, true, 0.5f) && !NpcLife.RainStopped(0.3f, false, 0.5f);
            float maxShake = 0f;
            for (int i = 0; i <= 400; i++) maxShake = Mathf.Max(maxShake, Mathf.Abs(NpcLife.RainShake(i * 0.002f, 0.8f, 5f)));
            rule &= Mathf.Abs(NpcLife.RainShake(0f, 0.8f, 5f)) < 1e-4f && Mathf.Abs(NpcLife.RainShake(0.8f, 0.8f, 5f)) < 1e-4f
                && maxShake <= 1f + 1e-4f && maxShake > 0.2f;
            for (int i = 0; i < 50; i++) { float d = NpcLife.RainShakeDelay(i * 1.37f, 1.2f); rule &= d >= 0f && d <= 1.2f + 1e-4f; }

            var life = NpcLife.Instance;
            var L = Morion.UiSkin.Look;
            if (life == null || L == null || !L.NpcLifeEnabled || !L.NpcRainEnabled)
            {
                results.Add($"NPC_RAIN no NpcLife or off (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var root = new GameObject("NpcRainTestRoot");
            var vis = new GameObject("Visual");
            float dryPitch = 0f, wetPitch = 0f, wetSag = 0f, shakeMax = 0f, peakRaining = 0f, peakAfter = 1f;
            int shakes = 0;
            try
            {
                root.transform.position = new Vector3(0f, -540f, 0f);
                vis.transform.SetParent(root.transform, false);
                var n = new NpcLife.Npc { Root = root.transform, Visual = vis.transform, BasePos = Vector3.zero, BaseRot = Quaternion.identity, BaseScale = Vector3.one };
                const float dt = 0.02f;
                int fill = Mathf.CeilToInt((1.2f / Mathf.Max(0.05f, L.NpcRainRate)) / dt) + 10;
                life.RainWetForTest = 0f;
                for (int i = 0; i < fill; i++) { life.Step(n, L, dt, null); dryPitch = Mathf.Max(dryPitch, Mathf.Abs(n.RainPitch)); }
                life.RainWetForTest = 1f;
                for (int i = 0; i < fill; i++) life.Step(n, L, dt, null);
                wetPitch = n.RainPitch; wetSag = n.RainSag;
                // the world check: keeps the peak while raining, lets go once it stops
                life.RainWorldForTest(L);
                peakRaining = life.RainPeakForTest;
                life.RainWetForTest = 0f;
                life.RainWorldForTest(L);
                peakAfter = life.RainPeakForTest;
                // a queued shake on our villager
                int s0 = life.RainShakes;
                life.RainShakeForTest(n);
                float span = L.NpcRainShakeSpread + L.NpcRainShakeSeconds + 0.3f;
                for (int i = 0; i < Mathf.CeilToInt(span / dt); i++)
                {
                    life.Step(n, L, dt, null);
                    if (n.RainShakeT >= 0f) shakeMax = Mathf.Max(shakeMax, Mathf.Abs(n.RainRoll) - L.NpcRainShiverDeg);
                }
                shakes = life.RainShakes - s0;
            }
            finally { life.RainClearForTest(); Object.Destroy(root); }
            bool live = dryPitch < 1e-3f
                && wetPitch > L.NpcRainHunchDeg * 0.9f && wetSag > L.NpcRainSquash * 0.9f
                && peakRaining > 0.99f && peakAfter < 1e-4f
                && shakes == 1 && shakeMax > L.NpcRainShakeDeg * 0.15f;
            bool ok = rule && live;
            results.Add($"NPC_RAIN rule={rule} dry={dryPitch:F2} wet={wetPitch:F1}deg sag={wetSag:F3} peak={peakRaining:F2}->{peakAfter:F2} shakes={shakes} shake={shakeMax:F1} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
