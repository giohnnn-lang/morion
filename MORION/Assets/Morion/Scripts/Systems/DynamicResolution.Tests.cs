using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Morion.Systems
{
    public static class DynamicResolutionTests
    {
        // LOOK_DYNRES: with made-up frame times, slow frames (30 fps) step the render scale down, never below the
        // minimum; fast frames (120 fps) step it back up to the maximum; a single loading hitch changes nothing;
        // frames right at the target leave it alone. Live: the system exists and, when it is not active
        // (editor by default), the pipeline asset keeps its own scale.
        [AddonSelfTest]
        static IEnumerator DynResTest(List<string> results)
        {
            bool ok = true; var why = new List<string>();
            var P = ScriptableObject.CreateInstance<Data.LookProfile>();
            P.DynResTargetFps = 60f; P.DynResMinScale = 0.75f; P.DynResMaxScale = 1f; P.DynResStep = 0.05f;
            P.DynResDownAfter = 1f; P.DynResUpAfter = 4f; P.DynResOverBy = 1.08f; P.DynResHeadroom = 0.8f;

            var g = new DynamicResolution.Governor(); g.Reset(1f);
            for (int i = 0; i < 36; i++) g.Step(P, 1f / 30f);   // 1.2 s of 30 fps
            float after1 = g.Scale;
            if (!(after1 < 1f)) { ok = false; why.Add("no step down " + after1.ToString("0.00")); }
            for (int i = 0; i < 30 * 20; i++) g.Step(P, 1f / 30f);   // long slow stretch
            if (g.Scale < 0.75f - 1e-4f || g.Scale > 0.75f + 1e-4f) { ok = false; why.Add("floor " + g.Scale.ToString("0.00")); }
            for (int i = 0; i < 120 * 30; i++) g.Step(P, 1f / 120f);   // 30 s of 120 fps
            if (!Mathf.Approximately(g.Scale, 1f)) { ok = false; why.Add("no step up " + g.Scale.ToString("0.00")); }

            var h = new DynamicResolution.Governor(); h.Reset(1f);
            for (int i = 0; i < 60; i++) h.Step(P, 1f / 60f);
            h.Step(P, 0.6f);   // loading hitch: ignored
            for (int i = 0; i < 60 * 5; i++) h.Step(P, 1f / 60f);
            if (!Mathf.Approximately(h.Scale, 1f)) { ok = false; why.Add("moved at target " + h.Scale.ToString("0.00")); }
            Object.Destroy(P);

            yield return null;
            var d = DynamicResolution.Instance;
            string live = "no system";
            if (d == null) { ok = false; why.Add("not booted"); }
            else
            {
                var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                var L = Morion.UiSkin.Look;
                float lo = Mathf.Min(L.DynResMinScale, L.DynResMaxScale) - 1e-3f, hi = Mathf.Max(L.DynResMinScale, L.DynResMaxScale) + 1e-3f;
                if (d.Active && asset != null && (asset.renderScale < lo || asset.renderScale > hi)) { ok = false; why.Add("scale out of range " + asset.renderScale.ToString("0.00")); }
                live = $"active={d.Active} scale={(asset != null ? asset.renderScale.ToString("0.00") : "?")} avg={d.State.AvgFrame * 1000f:0.0}ms changes={d.Changes}";
            }
            results.Add($"LOOK_DYNRES {live} " + (ok ? "PASS" : string.Join(",", why) + " FAIL"));
        }
    }
}
