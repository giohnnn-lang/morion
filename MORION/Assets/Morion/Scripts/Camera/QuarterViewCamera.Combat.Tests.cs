using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Camera
{
    public static class QuarterViewCameraFightTests
    {
        // CAM_FIGHT: aim math (slides toward a close foe, capped, nothing out of range, nothing when off), extra
        // zoom only from the second foe on and capped; live: the eased distance stays between the old and the new
        // target while it moves (no jump) and reaches the target; the fight offset stays inside its cap.
        [AddonSelfTest]
        static IEnumerator FightTest(List<string> results)
        {
            bool ok = true; var why = new List<string>();
            var P = ScriptableObject.CreateInstance<Data.LookProfile>();
            P.CamFightEnabled = true; P.CamFightRange = 7f; P.CamFightShare = 0.3f; P.CamFightMaxShift = 1.4f;
            P.CamFightZoomPerFoe = 0.5f; P.CamFightZoomMax = 1.5f;
            var a = QuarterViewCamera.FightAim(P, new Vector3(3f, 0f, 0f));
            if (Mathf.Abs(a.x - 0.9f) > 1e-3f) { ok = false; why.Add("near " + a.x.ToString("0.00")); }
            var b = QuarterViewCamera.FightAim(P, new Vector3(0f, 0f, 6.9f));
            if (b.magnitude > 0.9f * 0.5f) { ok = false; why.Add("edge " + b.magnitude.ToString("0.00")); }
            if (QuarterViewCamera.FightAim(P, new Vector3(8f, 0f, 0f)) != Vector3.zero) { ok = false; why.Add("far"); }
            if (QuarterViewCamera.FightAim(P, new Vector3(4.5f, 0f, 0f)).magnitude > 1.4f + 1e-3f) { ok = false; why.Add("cap"); }
            if (QuarterViewCamera.FightZoom(P, 1) != 0f || Mathf.Abs(QuarterViewCamera.FightZoom(P, 3) - 1f) > 1e-4f || QuarterViewCamera.FightZoom(P, 9) > 1.5f + 1e-4f) { ok = false; why.Add("zoom"); }
            P.CamFightEnabled = false;
            if (QuarterViewCamera.FightAim(P, new Vector3(2f, 0f, 0f)) != Vector3.zero) { ok = false; why.Add("off"); }
            Object.Destroy(P);

            var q = Object.FindAnyObjectByType<QuarterViewCamera>();
            string live = "no camera";
            if (q != null && q.Target != null && !Morion.MenuState.AnyOpen)
            {
                var L = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : Data.LookProfile.LoadOrDefault();
                float d0 = q.Distance;
                yield return null;
                float from = q.DistanceNow, to = Mathf.Clamp(d0 + 2f, 5f, 15f);
                q.Distance = to;
                float lo = Mathf.Min(from, to + q.FightZoomOut) - 0.05f, hi = Mathf.Max(from, to + L.CamFightZoomMax) + 0.05f;
                bool inside = true; float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 1.2f)
                {
                    yield return null;
                    float n = q.DistanceNow;
                    if (n < lo || n > hi) inside = false;
                }
                float end = q.DistanceNow, want = to + q.FightZoomOut;
                bool reached = Mathf.Abs(end - want) < 0.25f;
                bool capped = q.FightOffset.magnitude <= L.CamFightMaxShift + 0.05f;
                q.Distance = d0;
                if (!inside) { ok = false; why.Add("zoom left range"); }
                if (L.CamZoomEase && !reached) { ok = false; why.Add("zoom end " + end.ToString("0.00") + " want " + want.ToString("0.00")); }
                if (!capped) { ok = false; why.Add("offset " + q.FightOffset.magnitude.ToString("0.00")); }
                live = $"dist {from:0.0}->{end:0.0} foes={q.FoesNear} shift={q.FightOffset.magnitude:0.00}m out={q.FightZoomOut:0.00}m";
            }
            results.Add($"CAM_FIGHT {live} " + (ok ? "PASS" : string.Join(",", why) + " FAIL"));
        }
    }
}
