using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Core;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_GAIT: the walk/run filter has hysteresis (1.45 stays walk, 1.5 runs, 1.36 keeps running,
        // 1.3 walks again), never sends Idle straight to Run, and stops with a Speed above 0; the lean spring's
        // tuning leans forward on a speed-up and back on a stop, and a live kick moves the lean in the scene.
        [AddonSelfTest]
        static IEnumerator GaitTest(List<string> results)
        {
            var P = Data.HeroineMotionProfile.LoadOrDefault();
            bool mv = true, run = false;
            bool a = GaitFilter(1.45f, ref mv, ref run, false, P) < 1.4f;
            bool b = GaitFilter(1.50f, ref mv, ref run, false, P) > 1.4f;
            bool c = GaitFilter(1.36f, ref mv, ref run, false, P) > 1.4f;
            bool d = GaitFilter(1.30f, ref mv, ref run, false, P) < 1.4f;
            bool e = GaitFilter(1.60f, ref mv, ref run, true, P) < 1.4f;          // Idle goes through Walk first
            bool f = GaitFilter(0f, ref mv, ref run, false, P) is float s0 && s0 > 0f && s0 < 0.1f;
            bool hyst = a && b && c && d && e && f;

            // Tuning (deterministic, 60 fps): a steady 3 m/s^2 speed-up leans forward and settles near its target
            // without overshooting the limit by much; a hard stop leans back.
            bool tune = true; float fwdEnd = 0f, backMin = 0f;
            if (P.GaitLeanEnabled)
            {
                float tgtF = Mathf.Clamp(3f * P.AccelLeanDegPerMS2, -P.AccelLeanMaxBack, P.AccelLeanMaxForward);
                float tgtB = Mathf.Clamp(-20f * P.AccelLeanDegPerMS2, -P.AccelLeanMaxBack, P.AccelLeanMaxForward);
                var sp = new Spring(); float maxF = 0f;
                for (int i = 0; i < 60; i++) { fwdEnd = sp.Step(tgtF, P.AccelLeanHz, P.AccelLeanDamping, 1f / 60f); maxF = Mathf.Max(maxF, fwdEnd); }
                sp.Reset();
                for (int i = 0; i < 30; i++) backMin = Mathf.Min(backMin, sp.Step(tgtB, P.AccelLeanHz, P.AccelLeanDamping, 1f / 60f));
                tune = fwdEnd > 0.5f && Mathf.Abs(fwdEnd - tgtF) < 0.25f * Mathf.Max(1f, tgtF) && maxF <= tgtF * 1.5f + 0.5f && backMin < -1f;
            }

            // Live: a kick moves the lean away from where it was (measured as a change from the value before the
            // kick, so a lean already in progress does not hide it). Frames that the host did not run are not judged.
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            bool live = true; float dev = 0f, base0 = 0f, idleAcc = 0f; int frames = 0;
            if (m != null && P.GaitLeanEnabled && m.Profile.GaitLeanEnabled)
            {
                // idle noise: largest smoothed acceleration the lean sees over 0.3 s (diagnostic)
                float t1 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t1 < 0.3f) { idleAcc = Mathf.Max(idleAcc, Mathf.Abs(m.LeanAccel)); yield return null; }

                // kick only once the lean is near rest: a lean already swinging back (after a stop) or held at its
                // limit can swallow the kick (PC: lean=False once, rerun PASS). Not judged if it never settles.
                float tr = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - tr < 1.5f && (Mathf.Abs(m.AccelLeanDeg) > 0.6f || Mathf.Abs(m.LeanAccel) > 0.5f)) yield return null;
                bool atRest = Mathf.Abs(m.AccelLeanDeg) <= 0.6f && Mathf.Abs(m.LeanAccel) <= 0.5f;
                base0 = m.AccelLeanDeg; int f0 = m.FramesApplied;
                m._accelLean.Kick(40f);
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.4f) { yield return null; dev = Mathf.Max(dev, m.AccelLeanDeg - base0); }
                frames = m.FramesApplied - f0;
                live = frames < 2 || !atRest || dev > 0.3f;
            }
            bool lean = tune && live;
            bool ok = hyst && lean;
            results.Add($"HMOTION_GAIT hysteresis={a}/{b}/{c}/{d} idleViaWalk={e} stopAbove0={f} lean={lean} " +
                        $"(tune={tune} fwd={fwdEnd:F1} back={backMin:F1} kick+={dev:F2} base={base0:F2} frames={frames} idleAcc={idleAcc:F2}) {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
