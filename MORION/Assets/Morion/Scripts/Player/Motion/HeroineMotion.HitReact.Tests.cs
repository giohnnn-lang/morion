using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_HITREACT: offline (60 fps, profile values) a hit pushing to her right tips the chest to the
        // right and turns the head left toward the attacker, a hit from behind tips her forward, both settle
        // within 1.5 s. Live: a react on the heroine moves her head along the push (only judged while she
        // is alive, grounded and not dodging).
        [AddonSelfTest]
        static IEnumerator HitReactTest(List<string> results)
        {
            var P = Data.HeroineMotionProfile.LoadOrDefault();
            if (!P.HitReactEnabled) { results.Add("HMOTION_HITREACT off in profile PASS"); yield break; }

            Vector3 fwd = Vector3.forward, right = Vector3.right;
            void Sim(Vector3 push, out float tipAlong, out float headYawMin, out float headYawMax, out float end)
            {
                var s = new HitReactState();
                KickReact(ref s, P, push, fwd, false);
                tipAlong = 0f; headYawMin = 0f; headYawMax = 0f; end = 0f;
                for (int i = 1; i <= 90; i++)
                {
                    TickReact(ref s, P, 1f / 60f);
                    tipAlong = Mathf.Max(tipAlong, Vector3.Dot(ReactChestRotation(s, P) * Vector3.up, push.normalized));
                    headYawMin = Mathf.Min(headYawMin, s.HeadYaw.Value);
                    headYawMax = Mathf.Max(headYawMax, s.HeadYaw.Value);
                    end = new Vector3(s.TipX.Value, s.HeadYaw.Value, s.TipZ.Value).magnitude;
                }
            }
            float Deg(float sn) => Mathf.Asin(Mathf.Clamp01(sn)) * Mathf.Rad2Deg;
            Sim(right, out float sideTip, out float sideYawMin, out _, out float sideEnd);
            Sim(fwd, out float backHitTip, out _, out _, out float backEnd);    // pushed forward = hit from behind
            bool side = Deg(sideTip) > P.HitReactTipDeg * 0.6f;
            bool head = P.HitReactHeadFollow <= 0f || sideYawMin < -2f;          // attacker on her left: head turns left (negative yaw)
            bool behind = Deg(backHitTip) > P.HitReactTipDeg * 0.6f;
            bool settle = sideEnd < 0.5f && backEnd < 0.5f;

            // Live
            string live = "none";
            HeroineMotion m = null;
            foreach (var h in Object.FindObjectsByType<HeroineMotion>(FindObjectsSortMode.None))
                if (h.isActiveAndEnabled && h.BonesFound) { m = h; break; }
            if (m != null && m._head != null)
            {
                bool Judgeable() => (m._body == null || !m._body.IsDead) && m._grounded && (m._ctl == null || !m._ctl.IsDodging);
                if (!Judgeable()) live = "not judged";
                else
                {
                    Vector3 push = m.Right;
                    float Along() => Vector3.Dot(m._head.position - m._root.position, push);
                    float base0 = 0f; int n = 0;
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 0.15f) { yield return null; base0 += Along(); n++; }
                    base0 /= Mathf.Max(1, n);
                    int r0 = m.HitReactsStarted;
                    m.ReactFrom(push, false);
                    float peak = 0f; t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 0.4f) { yield return null; peak = Mathf.Max(peak, Along() - base0); }
                    if (!Judgeable()) live = "not judged";
                    else live = m.HitReactsStarted > r0 && peak > 0.02f ? $"head+{peak * 100f:F1}cm" : $"NO-MOVE({peak * 100f:F1}cm)";
                }
            }

            bool ok = side && head && behind && settle && !live.StartsWith("NO-MOVE");
            results.Add($"HMOTION_HITREACT side={Deg(sideTip):F1}deg headYaw={sideYawMin:F1}deg behind={Deg(backHitTip):F1}deg settled={settle} live={live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
