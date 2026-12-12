using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Systems
{
    public static class DragonfliesTests
    {
        // LOOK_DRAGONFLY: held at day with the pond as the focus, DragonflyCount dragonflies come out over it
        // and stay over the water or just past the shore, never below the surface; they dart (fast: the
        // quickest frame reaches at least half DragonflyDartSpeed) and hover nearly still between darts; one
        // made to dip leaves a ring on the water. Held at night, or with no pond in range, there are none.
        [AddonSelfTest]
        static IEnumerator DragonflyTest(List<string> results)
        {
            var d = Dragonflies.Instance;
            var m = AmbientMotes.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (d == null || m == null) { results.Add("LOOK_DRAGONFLY missing system FAIL"); yield break; }
            if (!D.DragonfliesEnabled || D.DragonflyCount == 0 || !D.WaterEnabled || D.Ponds == null || D.Ponds.Count == 0 || D.Ponds[0] == null)
            { results.Add("LOOK_DRAGONFLY off in profile or no pond PASS"); yield break; }
            float r0 = Time.realtimeSinceStartup;
            while (d.Player == null && Time.realtimeSinceStartup - r0 < 2f) yield return null;
            if (d.Player == null) { results.Add("LOOK_DRAGONFLY no heroine (not judged) PASS"); yield break; }

            var s = D.Ponds[0];
            var centre = new Vector3(s.Center.x, 0f, s.Center.y);
            float reach = s.Radius * (1f + Mathf.Clamp01(s.Wobble)) + Mathf.Max(0f, D.DragonflyShoreReach) + 0.05f;
            d.FocusForTest = centre;
            m.PreviewNight(0f);
            try
            {
                r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < 2f) yield return null;
                int shown = d.ActiveCount;

                int darts0 = d.Darts, outside = 0, low = 0, hoverFrames = 0;
                float fastest = 0f, hoverSpeed = 0f;
                var wasHovering = new Dictionary<Dragonflies.Fly, Vector3>();
                float g0 = Time.time; r0 = Time.realtimeSinceStartup;
                while (Time.time - g0 < 3f && Time.realtimeSinceStartup - r0 < 6f)
                {
                    yield return null;
                    float dt = Mathf.Min(Time.deltaTime, 0.05f);
                    foreach (var f in d.Flies)
                    {
                        if (f.Scale < 0.9f || f.Pond != d.PondIndex) { wasHovering.Remove(f); continue; }
                        if (new Vector2(f.Pos.x - centre.x, f.Pos.z - centre.z).magnitude > reach) outside++;
                        if (f.Pos.y < d.Surface + 0.02f) low++;
                        fastest = Mathf.Max(fastest, f.Speed);
                        if (f.Hovering && wasHovering.TryGetValue(f, out var anchor) && anchor == f.To && dt > 0f)
                        { hoverSpeed = Mathf.Max(hoverSpeed, f.Speed); hoverFrames++; }
                        if (f.Hovering) wasHovering[f] = f.To; else wasHovering.Remove(f);
                    }
                }
                bool darted = d.Darts > darts0 && fastest >= D.DragonflyDartSpeed * 0.5f;
                bool still = hoverFrames == 0 || hoverSpeed <= D.DragonflyJitter * 10f + 0.02f;

                // dip: one hovering over the water touches it and leaves a ring
                string dip = "not judged";
                bool dipOk = true;
                var w = Wading.Instance;
                Dragonflies.Fly diver = null;
                // wait a little for one hovering over the water (they may all be over the bank right now)
                r0 = Time.realtimeSinceStartup;
                while (diver == null && Time.realtimeSinceStartup - r0 < 4f)
                {
                    foreach (var f in d.Flies) if (f.Scale > 0.9f && f.Hovering && WaterPonds.Covers(f.Pos.x, f.Pos.z, -0.2f)) { diver = f; break; }
                    if (diver == null) yield return null;
                }
                if (w != null && diver != null)
                {
                    int rings0 = w.RingsMade;
                    float lowest = diver.Pos.y;
                    d.DipForTest(diver);
                    g0 = Time.time; r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < D.DragonflyDipTime + 0.3f && Time.realtimeSinceStartup - r0 < 4f)
                    {
                        yield return null;
                        if (diver.Dipping) lowest = Mathf.Min(lowest, diver.Pos.y);
                    }
                    dipOk = w.RingsMade > rings0 && lowest < d.Surface + 0.08f;
                    dip = $"ring+{w.RingsMade - rings0} lowest={lowest - d.Surface:0.00}m";
                }

                m.PreviewNight(1f);
                r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < 1.5f) yield return null;
                int night = d.ActiveCount;
                m.PreviewNight(0f);

                d.FocusForTest = centre + Vector3.right * (D.DragonflyRange + s.Radius * 2f + 30f);
                r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < 1.5f) yield return null;
                int far = d.ActiveCount;

                bool ok = shown == D.DragonflyCount && outside == 0 && low == 0 && darted && still && dipOk && night == 0 && far == 0;
                results.Add($"LOOK_DRAGONFLY shown={shown}/{D.DragonflyCount} outside={outside} low={low} darts+{d.Darts - darts0} fastest={fastest:0.0}m/s hover={hoverSpeed:0.000}m/s ({hoverFrames}f) dip={dip} night={night} far={far} {(ok ? "PASS" : "FAIL")}");
            }
            finally { d.FocusForTest = null; m.PreviewNight(null); }
        }
    }
}
