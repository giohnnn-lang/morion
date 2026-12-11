using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_SWING: a swing (60 fps, profile values) winds the upper body against the swing first, then
        // twists through past it with a forward lean after the strike moment, and settles within 1.2 s;
        // the finisher swings harder. Live: a swing on the heroine moves the twist.
        [AddonSelfTest]
        static IEnumerator SwingTest(List<string> results)
        {
            var P = Data.HeroineMotionProfile.LoadOrDefault();
            if (!P.SwingEnabled) { results.Add("HMOTION_SWING off in profile PASS"); yield break; }
            float strike = PlayerController.StrikeDelay;

            void Sim(int step, out float wind, out float windT, out float follow, out float followT, out float lean, out float end)
            {
                var s = new SwingState();
                StartSwing(ref s, P, step);
                wind = 0f; windT = 0f; follow = 0f; followT = 0f; lean = 0f; end = 0f;
                for (int i = 1; i <= 72; i++)
                {
                    TickSwing(ref s, P, strike, 1f / 60f);
                    float v = s.Twist.Value * s.Sign;
                    if (-v > wind) { wind = -v; windT = i / 60f; }
                    if (v > follow) { follow = v; followT = i / 60f; }
                    lean = Mathf.Max(lean, s.Lean.Value);
                    end = Mathf.Abs(s.Twist.Value) + Mathf.Abs(s.Lean.Value);
                }
            }
            Sim(0, out float w0, out float wt0, out float f0, out float ft0, out float l0, out float e0);
            Sim(2, out _, out _, out float f2, out _, out _, out float e2);
            bool order = w0 > 1.5f && wt0 <= strike + 1e-3f && f0 > P.SwingFollowDeg * 0.6f && ft0 > wt0;
            bool settle = e0 < 0.5f && e2 < 0.5f;
            bool finisher = f2 > f0 * 1.15f;
            bool leanOk = l0 > P.SwingLeanDeg * 0.6f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            bool live = true; float livePeak = 0f;
            if (m != null && m.BonesFound && !ctl.IsDodging)
            {
                int f = m.FramesApplied;
                m._swing = new SwingState();
                m.BeginSwing(0);
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.4f) { yield return null; livePeak = Mathf.Max(livePeak, Mathf.Abs(m.SwingTwistDeg)); }
                live = m.FramesApplied - f < 2 || livePeak > 1f;
            }
            bool ok = order && settle && finisher && leanOk && live;
            results.Add($"HMOTION_SWING wind={w0:F1}deg@{wt0 * 1000f:F0}ms follow={f0:F1}deg@{ft0 * 1000f:F0}ms lean={l0:F1}deg finisher={f2:F1}deg settle={e0:F2}/{e2:F2} live={livePeak:F1}deg {(ok ? "PASS" : "FAIL")}");
        }
    }
}
