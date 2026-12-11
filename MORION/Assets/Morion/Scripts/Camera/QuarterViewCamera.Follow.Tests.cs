using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Camera
{
    public static class QuarterViewCameraFollowTests
    {
        // CAM_FOLLOW: lead grows with speed and stops at its cap; the view only widens past the speed threshold
        // and never beyond the max; the eased hit punch falls fast at first, is nearly gone in 0.4 s, and fades
        // the same at 30 and 144 fps. Live: a punch on the real camera narrows the view and settles back.
        [AddonSelfTest]
        static IEnumerator FollowTest(List<string> results)
        {
            bool ok = true; var why = new List<string>();
            var P = ScriptableObject.CreateInstance<Data.LookProfile>();
            if (Mathf.Abs(QuarterViewCamera.LeadFor(P, new Vector3(2f, 0f, 0f)).x - 2f * P.CamLeadPerSpeed) > 1e-4f) { ok = false; why.Add("lead"); }
            if (QuarterViewCamera.LeadFor(P, new Vector3(50f, 0f, 0f)).magnitude > P.CamLeadMax + 1e-4f) { ok = false; why.Add("lead cap"); }
            if (QuarterViewCamera.SpeedFovFor(P, P.CamSpeedFovFrom - 0.1f) != 0f) { ok = false; why.Add("fov early"); }
            if (Mathf.Abs(QuarterViewCamera.SpeedFovFor(P, 40f) - P.CamSpeedFovMax) > 1e-4f) { ok = false; why.Add("fov max"); }

            P.CamFovKickEase = true;
            float Fade(float fps, float secs) { float k = 3.5f; int n = Mathf.RoundToInt(fps * secs); for (int i = 0; i < n; i++) k = QuarterViewCamera.FovKickAfter(P, k, 1f / fps); return k; }
            float first = 3.5f - Fade(60f, 0.05f), last = Fade(60f, 0.2f) - Fade(60f, 0.25f);
            if (!(first > last)) { ok = false; why.Add("not eased"); }
            if (Fade(60f, 0.4f) > 0.35f) { ok = false; why.Add($"slow {Fade(60f, 0.4f):0.00}"); }
            if (Mathf.Abs(Fade(30f, 0.1f) - Fade(144f, 0.1f)) > 0.05f) { ok = false; why.Add("fps"); }
            Object.Destroy(P);

            var q = Object.FindAnyObjectByType<QuarterViewCamera>();
            var cam = q != null ? q.GetComponent<UnityEngine.Camera>() : null;
            string live = "no camera";
            if (q != null && cam != null && q.Target != null)
            {
                yield return null;
                float fov0 = cam.fieldOfView;
                q.Punch(3f);
                yield return null;
                float fov1 = cam.fieldOfView;
                float t0 = Time.realtimeSinceStartup;
                while (q.FovKick > 0f && Time.realtimeSinceStartup - t0 < 2f) yield return null;
                bool narrowed = fov1 < fov0 - 0.5f, settled = q.FovKick == 0f;
                if (!narrowed) { ok = false; why.Add($"punch fov {fov0:0.0}->{fov1:0.0}"); }
                if (!settled) { ok = false; why.Add("punch stuck"); }
                live = $"punch fov {fov0:0.0}->{fov1:0.0} settled={settled} in {Time.realtimeSinceStartup - t0:0.00}s";
            }
            results.Add($"CAM_FOLLOW {live} " + (ok ? "PASS" : string.Join(",", why) + " FAIL"));
        }
    }
}
