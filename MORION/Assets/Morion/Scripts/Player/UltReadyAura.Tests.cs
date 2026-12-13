using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class UltReadyAuraTests
    {
        // ULT_READYAURA: rules (ready only with a full gauge, nothing under way, her up and the switch on; it fades
        // in and out at its rates; the light breathes between 0.5 and 1). Live, far above the map: made ready, it
        // bursts once, fades in, sends up motes, pulses a ring and lights up; made not ready, it fades out and the
        // light goes off. With the real gauge filled it reads as ready on its own. Everything is put back.
        [AddonSelfTest]
        static IEnumerator UltReadyAuraTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool ready = UltReadyAura.IsReady(L, true, true, true) && !UltReadyAura.IsReady(L, false, true, true)
                      && !UltReadyAura.IsReady(L, true, false, true) && !UltReadyAura.IsReady(L, true, true, false);
            bool step = Mathf.Abs(UltReadyAura.Step(0f, true, 0.1f, 0.4f, 0.15f) - 0.25f) < 1e-4f && UltReadyAura.Step(0.5f, false, 1f, 0.4f, 0.15f) == 0f;
            bool breath = UltReadyAura.Breath(0f, 1.6f) > 0.74f && UltReadyAura.Breath(0.4f, 1.6f) > 0.99f && UltReadyAura.Breath(1.2f, 1.6f) < 0.51f;
            bool rules = ready && step && breath;

            var aura = UltReadyAura.EnsureForTest();
            var at = new Vector3(-80f, 66f, -80f);
            bool burst = false, glow = false, motes = false, pulse = false, lit = false, dims = false, own = true;
            string ownNote = "";
            var u = UltimateStrike.Instance;
            float g0 = u != null ? u.Gauge : 0f;
            try
            {
                int b0 = aura.Bursts, m0 = aura.MotesEmitted, p0 = aura.Pulses;
                aura.ForceForTest(false, at);
                yield return null;
                aura.ForceForTest(true, at);
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < Mathf.Max(0.6f, L.UltReadyFadeIn + 0.3f)) yield return null;
                burst = aura.Bursts == b0 + 1;
                glow = aura.K > 0.99f && aura.Ready;
                motes = L.UltReadyMotes <= 0f || aura.MotesEmitted > m0;
                pulse = L.UltReadyPulseEvery <= 0f || aura.Pulses > p0;
                lit = L.UltReadyLight <= 0f || aura.LightIntensity > 0.1f;

                aura.ForceForTest(false, at);
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < Mathf.Max(0.3f, L.UltReadyFadeOut + 0.15f)) yield return null;
                dims = aura.K < 0.001f && aura.LightIntensity == 0f && !aura.Ready;

                var pc = Object.FindAnyObjectByType<PlayerController>();
                var pb = pc != null ? pc.GetComponent<Morion.Combat.Combatant>() : null;
                if (u != null && pc != null && (pb == null || !pb.IsDead) && u.Now == UltimateStrike.Phase.Ready && !Morion.MenuState.AnyOpen)
                {
                    aura.ForceForTest(null, at);
                    u.SetGaugeForTest(1f);
                    yield return null; yield return null;
                    own = aura.Ready;
                    u.SetGaugeForTest(0f);
                    yield return null; yield return null;
                    own &= !aura.Ready;
                }
                else ownNote = " (gauge not judged)";
            }
            finally
            {
                if (u != null) u.SetGaugeForTest(g0);
                aura.ForceForTest(null, null);
            }
            bool ok = rules && burst && glow && motes && pulse && lit && dims && own;
            results.Add($"ULT_READYAURA ready={ready} step={step} breath={breath} burst={burst} glow={glow} motes={motes} pulse={pulse} lit={lit} dims={dims} own={own}{ownNote} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
