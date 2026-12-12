using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_CASTPOSE: an attack skill (60 fps, profile values, 0.18 s wind-up) draws the upper body back before
        // the release, leans forward past it after, and settles within 1.5 s; a heal/shield lifts the chest instead
        // and leans forward less than an attack. Live: a cast on the heroine moves her pitch.
        [AddonSelfTest]
        static IEnumerator CastPoseTest(List<string> results)
        {
            var P = Data.HeroineMotionProfile.LoadOrDefault();
            if (!P.CastPoseEnabled) { results.Add("HMOTION_CASTPOSE off in profile PASS"); yield break; }
            const float delay = 0.18f;

            void Sim(bool upward, out float back, out float backT, out float fwd, out float fwdT, out float lift, out float end)
            {
                var s = new CastState();
                StartCast(ref s, P, delay, upward);
                back = 0f; backT = 0f; fwd = 0f; fwdT = 0f; lift = 0f; end = 0f;
                for (int i = 1; i <= 90; i++)
                {
                    TickCast(ref s, P, 1f / 60f);
                    float v = s.Pitch.Value;
                    if (-v > back) { back = -v; backT = i / 60f; }
                    if (v > fwd) { fwd = v; fwdT = i / 60f; }
                    lift = Mathf.Max(lift, s.Lift.Value);
                    end = Mathf.Abs(s.Pitch.Value) + Mathf.Abs(s.Lift.Value);
                }
            }
            Sim(false, out float b0, out float bt0, out float f0, out float ft0, out float l0, out float e0);
            Sim(true, out float b1, out _, out float f1, out _, out float l1, out float e1);
            bool order = b0 > P.CastGatherDeg * 0.5f && bt0 <= delay + 1e-3f && f0 > P.CastReleaseDeg * 0.6f && ft0 > delay;
            bool upwardOk = l1 > P.CastLiftDeg * 0.6f && f1 < f0 * 0.5f && l0 < 1e-3f && b1 > P.CastGatherDeg * 0.5f;
            bool settle = e0 < 0.5f && e1 < 0.5f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            bool live = true; float livePeak = 0f;
            if (m != null && m.BonesFound && !ctl.IsDodging)
            {
                int f = m.FramesApplied;
                m._cast = new CastState();
                m.BeginCast(0.1f, false);
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.5f) { yield return null; livePeak = Mathf.Max(livePeak, Mathf.Abs(m.CastPitchDeg)); }
                live = m.FramesApplied - f < 2 || livePeak > 1f;
            }
            bool ok = order && upwardOk && settle && live;
            results.Add($"HMOTION_CASTPOSE back={b0:F1}deg@{bt0 * 1000f:F0}ms fwd={f0:F1}deg@{ft0 * 1000f:F0}ms heal lift={l1:F1}deg fwd={f1:F1}deg settle={e0:F2}/{e1:F2} live={livePeak:F1}deg {(ok ? "PASS" : "FAIL")}");
        }
    }
}
