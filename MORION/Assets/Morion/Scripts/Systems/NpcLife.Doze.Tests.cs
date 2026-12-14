using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class NpcDozeTests
    {
        // NPC_DOZE: rule: no dozing by day, with her near, or before the delay; full at deep night once left alone;
        // the startled shake is 0 at both ends and never past 1. Live (a throwaway villager under the map, stepped
        // directly, night forced): by day it stays upright; at night left alone it droops forward and sags; when she
        // comes near it startles (count +1, a jump and a side shake) and wakes up; a light doze is not startled.
        [AddonSelfTest]
        static IEnumerator NpcDozeTest(List<string> results)
        {
            bool rule = NpcLife.DozeTarget(true, 1f, false, 10f, 6f) > 0.999f
                && NpcLife.DozeTarget(true, 0f, false, 10f, 6f) < 1e-4f
                && NpcLife.DozeTarget(true, 1f, true, 10f, 6f) < 1e-4f
                && NpcLife.DozeTarget(true, 1f, false, 3f, 6f) < 1e-4f
                && NpcLife.DozeTarget(false, 1f, false, 10f, 6f) < 1e-4f;
            float maxShake = 0f;
            for (int i = 0; i <= 200; i++) maxShake = Mathf.Max(maxShake, Mathf.Abs(NpcLife.DozeShake(i * 0.0025f, 0.5f)));
            rule &= Mathf.Abs(NpcLife.DozeShake(0f, 0.5f)) < 1e-4f && Mathf.Abs(NpcLife.DozeShake(0.5f, 0.5f)) < 1e-4f
                && maxShake <= 1f + 1e-4f && maxShake > 0.3f;

            var life = NpcLife.Instance;
            var L = Morion.UiSkin.Look;
            if (life == null || L == null || !L.NpcLifeEnabled || !L.NpcDozeEnabled)
            {
                results.Add($"NPC_DOZE no NpcLife or off (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var root = new GameObject("NpcDozeTestRoot");
            var vis = new GameObject("Visual");
            float dayPitch = 0f, nightPitch = 0f, nightSag = 0f, shakeMax = 0f, wakeW = 1f, lightW = 0f;
            int startles = 0, lightStartles = 0;
            try
            {
                root.transform.position = new Vector3(0f, -520f, 0f);
                vis.transform.SetParent(root.transform, false);
                var n = new NpcLife.Npc { Root = root.transform, Visual = vis.transform, BasePos = Vector3.zero, BaseRot = Quaternion.identity, BaseScale = Vector3.one };
                const float dt = 0.02f;
                float run = L.NpcDozeAfter + 2f / Mathf.Max(0.01f, L.NpcDozeRate) + 2f;
                int steps = Mathf.CeilToInt(run / dt);
                // by day: upright
                life.NightForTest = 0f;
                for (int i = 0; i < steps; i++) { life.Step(n, L, dt, null); dayPitch = Mathf.Max(dayPitch, Mathf.Abs(n.DozePitch)); }
                // at night: nods off
                life.NightForTest = 1f;
                for (int i = 0; i < steps; i++) life.Step(n, L, dt, null);
                nightPitch = n.DozePitch; nightSag = n.DozeSag;
                // she comes near: startled awake
                Vector3 her = root.transform.position + root.transform.forward * Mathf.Min(1.5f, L.NpcFaceRange * 0.5f);
                int s0 = life.DozeStartles;
                for (int i = 0; i < Mathf.CeilToInt(Mathf.Max(0.05f, L.NpcDozeShakeSeconds) / dt) + 2; i++)
                {
                    life.Step(n, L, dt, her);
                    shakeMax = Mathf.Max(shakeMax, Mathf.Abs(n.DozeRoll));
                }
                for (int i = 0; i < 100; i++) life.Step(n, L, dt, her);
                startles = life.DozeStartles - s0;
                wakeW = n.DozeW;
                // a light doze (below the startle mark) wakes quietly
                n.DozeW = Mathf.Max(0f, L.NpcDozeStartleFrom * 0.5f); n.Near = false;
                int s1 = life.DozeStartles;
                life.Step(n, L, dt, her);
                lightStartles = life.DozeStartles - s1; lightW = n.DozeW;
            }
            finally { life.NightForTest = null; Object.Destroy(root); }
            bool live = dayPitch < 1e-3f
                && nightPitch > (L.NpcDozeDroopDeg - L.NpcDozeNodDeg) * 0.6f && nightSag > L.NpcDozeSag * 0.6f
                && startles == 1 && shakeMax > L.NpcDozeShakeDeg * 0.3f && wakeW < 0.05f
                && lightStartles == 0 && lightW <= L.NpcDozeStartleFrom * 0.5f + 1e-4f;
            bool ok = rule && live;
            results.Add($"NPC_DOZE rule={rule} day={dayPitch:F2} night={nightPitch:F1}deg sag={nightSag:F3} startles={startles} shake={shakeMax:F1} wake={wakeW:F2} light={lightStartles} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
