using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class PondPlantsTests
    {
        // LOOK_PONDPLANTS: the layout is the same every time, pads float inside the shoreline without overlapping
        // and reed clumps stand in the band across it; the wind lean is zero without wind, stays within its
        // limits and runs along the wind; a push points away from the pusher and fades to nothing at its reach;
        // live: the plants of the listed ponds are drawn, a pad nudged from close by moves away and a reed clump
        // bends away, and both settle back once the pusher leaves.
        [AddonSelfTest]
        static IEnumerator PondPlantsTest(List<string> results)
        {
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            var spec = new PondSpec { Center = new Vector2(10f, -3f), Radius = 2.3f, Wobble = 0.2f, Seed = 3 };
            var padsA = PondPlants.LayoutPads(spec, 0, D);
            var padsB = PondPlants.LayoutPads(spec, 0, D);
            var reedsA = PondPlants.LayoutReeds(spec, 0, D);
            var reedsB = PondPlants.LayoutReeds(spec, 0, D);
            int wantPads = Mathf.Clamp(Mathf.RoundToInt(spec.Radius * D.LilyPadsPerRadius), 0, 40);
            bool same = padsA.Count == padsB.Count && reedsA.Count == reedsB.Count;
            for (int i = 0; same && i < padsA.Count; i++) same = (padsA[i].Home - padsB[i].Home).sqrMagnitude < 1e-8f && padsA[i].Flower == padsB[i].Flower;
            for (int i = 0; same && i < reedsA.Count; i++) same = (reedsA[i].Base - reedsB[i].Base).sqrMagnitude < 1e-8f && reedsA[i].Variant == reedsB[i].Variant;
            bool inside = true, apart = true, band = true;
            for (int i = 0; i < padsA.Count; i++)
            {
                var p = padsA[i];
                Vector2 d = p.Home - spec.Center;
                inside &= d.magnitude + p.Size <= WaterPonds.ShoreRadius(spec, Mathf.Atan2(d.y, d.x)) + 1e-3f;
                for (int j = i + 1; j < padsA.Count; j++) apart &= (padsA[j].Home - p.Home).magnitude >= padsA[j].Size + p.Size;
            }
            float bLo = Mathf.Min(D.ReedShoreBand.x, D.ReedShoreBand.y), bHi = Mathf.Max(D.ReedShoreBand.x, D.ReedShoreBand.y);
            foreach (var c in reedsA)
            {
                Vector2 d = new Vector2(c.Base.x, c.Base.z) - spec.Center;
                float off = d.magnitude - WaterPonds.ShoreRadius(spec, Mathf.Atan2(d.y, d.x));
                band &= off >= bLo - 1e-3f && off <= bHi + 1e-3f;
            }
            bool layout = same && padsA.Count >= Mathf.Max(0, wantPads - 2) && inside && apart && band
                && reedsA.Count == Mathf.Clamp(Mathf.RoundToInt(spec.Radius * D.ReedClumpsPerRadius), 0, 40);

            bool still = PondPlants.WindLean(4f, 0.5f, 5f, 1f, 0f, 3.3f, 1f).sqrMagnitude < 1e-8f;
            float most = 0f; bool along = true;
            for (int i = 0; i < 300; i++)
            {
                var l = PondPlants.WindLean(4f, 0.5f, 5f, i / 299f, 1f, i * 0.13f, 0.7f);
                most = Mathf.Max(most, l.magnitude);
                if (l.sqrMagnitude > 1e-6f) along &= Mathf.Abs(Mathf.Abs(Vector2.Dot(l.normalized, PondPlants.WindDir)) - 1f) < 1e-3f;
            }
            Vector2 p0 = PondPlants.PushAway(new Vector2(1f, 0f), Vector2.zero, 2f, 10f);
            bool push = Mathf.Abs(p0.x - 5f) < 1e-3f && Mathf.Abs(p0.y) < 1e-4f
                && PondPlants.PushAway(new Vector2(3f, 0f), Vector2.zero, 2f, 10f) == Vector2.zero;
            bool rule = still && most <= 9f + 1e-3f && most > 4f && along && push;

            var pp = PondPlants.Instance;
            if (pp == null || !D.PondPlantsEnabled || !D.WaterEnabled || D.Ponds == null || D.Ponds.Count == 0 || Time.timeScale < 0.05f)
            {
                bool okSkip = layout && rule;
                results.Add($"LOOK_PONDPLANTS layout={layout} rule={rule} (live skipped: no plants system, no ponds or paused) {(okSkip ? "PASS" : "FAIL")}");
                yield break;
            }
            float r0 = Time.realtimeSinceStartup;
            while ((pp.Pads.Count == 0 || pp.Drawn == 0) && Time.realtimeSinceStartup - r0 < 3f) yield return null;
            int pads = pp.Pads.Count, clumps = pp.Clumps.Count, drawn = pp.Drawn;
            bool onWater = pads > 0;
            foreach (var p in pp.Pads) onWater &= WaterPonds.Covers(p.Home.x, p.Home.y, 0f);

            string live; bool liveOk;
            if (pads == 0 || clumps == 0) { live = $"pads={pads} clumps={clumps}"; liveOk = false; }
            else
            {
                var pad = pp.Pads[0];
                var clump = pp.Clumps[0];
                float padMoved = 0f, padDot = 0f, bent = 0f, bendDot = 0f, padBack = 9f, bendBack = 99f;
                try
                {
                    // nudge the pad from just east of its centre: it should drift west
                    pp.PusherForTest = new Vector3(pad.Home.x + 0.05f, pad.Y, pad.Home.y);
                    float g0 = Time.time; r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < 0.8f && Time.realtimeSinceStartup - r0 < 4f) yield return null;
                    padMoved = pad.Push.magnitude;
                    padDot = pad.Push.sqrMagnitude > 1e-8f ? Vector2.Dot(pad.Push.normalized, Vector2.left) : 0f;
                    // walk into the reed clump from its east side: it should bend west
                    pp.PusherForTest = clump.Base + new Vector3(0.15f, 0f, 0f);
                    g0 = Time.time; r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < 0.6f && Time.realtimeSinceStartup - r0 < 4f) yield return null;
                    bent = clump.Lean.magnitude;
                    bendDot = clump.Lean.sqrMagnitude > 1e-8f ? Vector2.Dot(clump.Lean.normalized, Vector2.left) : 0f;
                    // the pusher goes far away: both settle back
                    pp.PusherForTest = new Vector3(0f, -600f, 0f) + new Vector3(9999f, 0f, 9999f);
                    g0 = Time.time; r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < 2f && Time.realtimeSinceStartup - r0 < 6f) yield return null;
                    padBack = pad.Push.magnitude; bendBack = clump.Lean.magnitude;
                }
                finally { pp.PusherForTest = null; }
                liveOk = onWater && drawn >= pads + clumps
                    && padMoved > D.LilyPushMax * 0.4f && padMoved <= D.LilyPushMax + 1e-3f && padDot > 0.95f
                    && bent > D.ReedPushDeg * 0.4f && bendDot > 0.95f && padBack < 0.03f && bendBack < 2f;
                live = $"pads={pads} clumps={clumps} drawn={drawn} onWater={onWater} nudge={padMoved:0.000}({padDot:0.00}) bend={bent:0.0}({bendDot:0.00}) back={padBack:0.000}/{bendBack:0.0}";
            }
            bool ok = layout && rule && liveOk;
            results.Add($"LOOK_PONDPLANTS layout={layout} rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
