using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class PondFrogsTests
    {
        // LOOK_PONDFROG: the leap arc starts and ends where asked and peaks at its height mid-way; a croak puffs the
        // throat twice and ends at rest; a dive lands away from her on the water, or turns inward when that would
        // leave the pond; live (a test stand-in for her): a frog sits on a pad, croaks, dives away from her with a
        // ring and is gone, surfaces on a free pad, and hops to a nearby free pad when there is one.
        [AddonSelfTest]
        static IEnumerator PondFrogsTest(List<string> results)
        {
            Vector3 a = new Vector3(0f, 1f, 0f), b = new Vector3(2f, 1f, 0f);
            bool arc = (PondFrogs.ArcAt(a, b, 0.3f, 0f) - a).magnitude < 1e-5f && (PondFrogs.ArcAt(a, b, 0.3f, 1f) - b).magnitude < 1e-5f
                && Mathf.Abs(PondFrogs.ArcAt(a, b, 0.3f, 0.5f).y - 1.3f) < 1e-4f;
            float peak = 0f; int puffs = 0; bool wasUp = false;
            for (int i = 0; i <= 200; i++)
            {
                float th = PondFrogs.ThroatAt(i / 200f, 1.3f);
                peak = Mathf.Max(peak, th);
                bool up = th > 1.5f; if (up && !wasUp) puffs++; wasUp = up;
            }
            bool croak = puffs == 2 && Mathf.Abs(peak - 2.3f) < 0.01f && Mathf.Approximately(PondFrogs.ThroatAt(0f, 1.3f), 1f) && Mathf.Approximately(PondFrogs.ThroatAt(1f, 1.3f), 1f);
            Vector3 frog = new Vector3(1f, 0f, 0f), her = new Vector3(0f, 0f, 0f);
            Vector3 open = PondFrogs.DiveSpot(frog, her, 0.9f, Vector2.zero, p => true);
            Vector3 edge = PondFrogs.DiveSpot(frog, her, 0.9f, Vector2.zero, p => false);
            bool dive = Mathf.Abs(open.x - 1.9f) < 1e-4f && edge.x < frog.x && Mathf.Abs(edge.z) < 1e-4f;
            bool rule = arc && croak && dive;

            var fr = PondFrogs.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (fr == null || !D.PondFrogsEnabled || !D.PondPlantsEnabled || !D.WaterEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"LOOK_PONDFROG rule={rule} (live skipped: no frogs system, off or paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            string live; bool liveOk;
            fr.ThreatForTest = new Vector3(9999f, -600f, 9999f);   // nobody near while it settles
            try
            {
                PondFrogs.Frog f = null;
                float r0 = Time.realtimeSinceStartup;
                while (f == null && Time.realtimeSinceStartup - r0 < 12f)
                {
                    foreach (var x in fr.Frogs) if (x.State == PondFrogs.State.Sit) { f = x; break; }
                    if (f == null) yield return null;
                }
                if (f == null) { live = $"no frog sitting (frogs={fr.Frogs.Count})"; liveOk = false; }
                else
                {
                    HoldFrogs(fr);   // no frog croaks or hops by itself while the test drives one
                    yield return null;
                    var pp = PondPlants.Instance;
                    var padPos = PondPlants.PadPose(pp.Pads[f.Pad], D, Time.time, out _);
                    bool onPad = Vector3.Distance(f.Pos, padPos) < 0.05f;

                    // croak
                    int c0 = fr.Croaks; float throat = 1f;
                    fr.CroakForTest(f);
                    float g0 = Time.time; r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < D.FrogCroakSeconds + 0.1f && Time.realtimeSinceStartup - r0 < 4f) { yield return null; throat = Mathf.Max(throat, f.Throat); }
                    bool croaked = fr.Croaks >= c0 + 1 && throat > 1f + D.FrogCroakPuff * 0.7f && Mathf.Approximately(f.Throat, 1f);

                    // she comes close from one side: it dives away from her
                    int d0 = fr.Dives;
                    var w = Wading.Instance; int rings0 = w != null ? w.RingsMade : 0;
                    Vector3 start = f.Pos;
                    Vector3 side = new Vector3(0.6f, 0f, 0.2f);
                    fr.ThreatForTest = start + side;
                    g0 = Time.time; r0 = Time.realtimeSinceStartup;
                    while (f.State != PondFrogs.State.Hidden && Time.time - g0 < D.FrogDiveSeconds + 1f && Time.realtimeSinceStartup - r0 < 5f) yield return null;
                    fr.ThreatForTest = new Vector3(9999f, -600f, 9999f);
                    Vector3 land = f.To; Vector3 moved = land - start; moved.y = 0f;
                    bool away = Vector3.Dot(moved, -side) > 0f || !WaterPonds.Covers(start.x - side.normalized.x * D.FrogDiveLeap, start.z - side.normalized.z * D.FrogDiveLeap, -0.15f);
                    bool dived = fr.Dives >= d0 + 1 && f.State == PondFrogs.State.Hidden && WaterPonds.Covers(land.x, land.z, 0f) && away
                        && (w == null || w.RingsMade > rings0);

                    // it surfaces on a free pad
                    int s0 = fr.Surfaced;
                    bool up = fr.SurfaceForTest(f);
                    HoldFrogs(fr);
                    yield return null;
                    bool surfaced = up && fr.Surfaced >= s0 + 1 && f.State == PondFrogs.State.Sit && f.Pad >= 0;

                    // a hop to a nearby free pad, when there is one
                    string hop = "no free pad in reach (not judged)"; bool hopOk = true;
                    int pad0 = f.Pad, h0 = fr.Hops;
                    if (surfaced && fr.HopForTest(f))
                    {
                        int to = f.ToPad;
                        g0 = Time.time; r0 = Time.realtimeSinceStartup;
                        while (f.State != PondFrogs.State.Sit && Time.time - g0 < D.FrogHopSeconds + 1f && Time.realtimeSinceStartup - r0 < 4f) yield return null;
                        hopOk = fr.Hops >= h0 + 1 && f.State == PondFrogs.State.Sit && f.Pad == to && to != pad0;
                        hop = $"hop={hopOk}";
                    }
                    liveOk = onPad && croaked && dived && surfaced && hopOk;
                    live = $"frogs={fr.Frogs.Count} onPad={onPad} croak={croaked}({throat:0.00}) dive={dived} away={away} surfaced={surfaced} {hop}";
                }
            }
            finally
            {
                fr.ThreatForTest = null;
                int i = 0;
                foreach (var x in fr.Frogs) { x.NextCroak = Time.time + 1f + i; x.NextHop = Time.time + 2f + i; i++; }
            }
            bool ok = rule && liveOk;
            results.Add($"LOOK_PONDFROG rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }

        static void HoldFrogs(PondFrogs fr)
        {
            foreach (var x in fr.Frogs) { x.NextCroak = Time.time + 999f; x.NextHop = Time.time + 999f; }
        }
    }
}
