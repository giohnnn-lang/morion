using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class PetalPuffsTests
    {
        // LOOK_PETALPUFF: the colour pick follows the weights; in flight a petal that pops up slows to the gentle
        // falling speed and takes up the wind; a landed petal stays whole while it rests, then shrinks to nothing;
        // lying flat keeps its heading; the petal mesh faces up. Live (a test stand-in for her feet): running
        // through a flower clump makes it shed petals that rise, flutter down away from the clump and land flat
        // on the ground, then fade out; a hit next to the clump bursts more petals along the hit (extra on a kill).
        [AddonSelfTest]
        static IEnumerator PetalPuffsTest(List<string> results)
        {
            Vector3 root = new Vector3(3.1f, 0f, -2.7f);
            bool colors = PetalPuffs.PetalColorIndex(root, new Vector3(1f, 0f, 0f)) == 0 && PetalPuffs.PetalColorIndex(root, new Vector3(0f, 0f, 1f)) == 2
                && PetalPuffs.PetalColorIndex(root, new Vector3(0f, 1f, 0f)) == 1;

            Vector3 wind = new Vector3(0.35f, 0f, 0f), v = new Vector3(0f, 1f, 0f);
            float y = 0f, peak = 0f;
            for (int i = 0; i < 200; i++) { v = PetalPuffs.FlightStep(v, wind, 0.02f, 2.2f, 2f, 0.42f); y += v.y * 0.02f; peak = Mathf.Max(peak, y); }
            float a0 = -PetalPuffs.FlightStep(Vector3.zero, Vector3.zero, 0.001f, 2.2f, 2f, 0.42f).y / 0.001f;
            bool flight = peak > 0.05f && Mathf.Abs(v.y + 0.42f) < 0.01f && Mathf.Abs(v.x - 0.35f) < 0.01f && Mathf.Abs(a0 - 2f) < 0.1f;
            bool fade = Mathf.Approximately(PetalPuffs.RestScale(0f, 5f, 1.5f), 1f) && Mathf.Abs(PetalPuffs.RestScale(5.75f, 5f, 1.5f) - 0.5f) < 1e-4f
                && PetalPuffs.RestScale(7f, 5f, 1.5f) <= 0f;
            var tumbled = Quaternion.Euler(50f, 120f, 30f);
            var flat = PetalPuffs.Flatten(tumbled, 1f);
            Vector3 fT = tumbled * Vector3.forward, fF = flat * Vector3.forward; fT.y = 0f;
            bool level = Vector3.Dot(flat * Vector3.up, Vector3.up) > 0.999f && Vector3.Angle(fT, fF) < 0.5f;
            var mesh = PetalPuffs.BuildPetal();
            Vector3 n = Vector3.zero; foreach (var nn in mesh.normals) n += nn;
            bool shape = n.normalized.y > 0.9f && Mathf.Abs(mesh.bounds.size.z - 1f) < 0.01f;
            Object.Destroy(mesh);
            bool rule = colors && flight && fade && level && shape;
            string ruleText = $"rule={rule} (colors={colors} flight={flight} peak={peak:F2} a0={a0:F2} fade={fade} level={level} shape={shape})";

            var pp = PetalPuffs.Instance;
            var g = GrassField.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (pp == null || g == null || !D.PetalPuffsEnabled || !D.FlowersEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"LOOK_PETALPUFF {ruleText} (live skipped: no petal system or grass, off or paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            // a grown flower clump, preferably near the camera
            Vector3 cam = UnityEngine.Camera.main != null ? UnityEngine.Camera.main.transform.position : Vector3.zero;
            Vector3 clump = default; bool found = false; float bestD = float.MaxValue;
            foreach (var f in g.AllFlowers())
            {
                float d = (f.x - cam.x) * (f.x - cam.x) + (f.z - cam.z) * (f.z - cam.z);
                if (d < bestD) { bestD = d; clump = f; found = true; }
            }
            if (!found)
            {
                results.Add($"LOOK_PETALPUFF {ruleText} (live not judged: no flowers grown here) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            string live; bool liveOk;
            pp.IgnorePlayerForTest = true; pp.RestForTest = 0.5f; pp.KickChanceForTest = 1f; pp.ForgetClumpsForTest();
            try
            {
                // run through it at 3 m/s along x
                int kicks0 = pp.Kicks;
                var first = new Dictionary<PetalPuffs.Petal, float>();
                var top = new Dictionary<PetalPuffs.Petal, float>();
                float r0 = Time.realtimeSinceStartup, run = -1.5f;
                while (run < 1.5f && Time.realtimeSinceStartup - r0 < 6f)
                {
                    run += 3f * Time.deltaTime;
                    pp.HerForTest = clump + Vector3.right * run;
                    yield return null;
                    foreach (var p in pp.Petals)
                    {
                        if (p.Base != clump) continue;
                        if (!first.ContainsKey(p)) { first[p] = p.Pos.y; top[p] = p.Pos.y; }
                        else top[p] = Mathf.Max(top[p], p.Pos.y);
                    }
                }
                pp.HerForTest = null;
                bool kicked = pp.Kicks > kicks0 && first.Count >= 1;
                bool rose = false; foreach (var p in first.Keys) if (top[p] > first[p] + 0.01f) rose = true;

                // land
                var mine = new List<PetalPuffs.Petal>(first.Keys);
                r0 = Time.realtimeSinceStartup; float g0 = Time.time;
                bool allDown = false;
                while (!allDown && Time.realtimeSinceStartup - r0 < 10f && Time.time - g0 < 8f)
                {
                    allDown = true;
                    foreach (var p in mine) if (!p.Landed && Contains(pp, p)) { allDown = false; break; }
                    if (!allDown) yield return null;
                }
                // let them settle, but not past the shortened rest
                float s0 = Time.time;
                while (Time.time - s0 < Mathf.Min(0.35f, D.PetalSettleSeconds + 0.05f) && Time.realtimeSinceStartup - r0 < 12f) yield return null;
                int landedFlat = 0, onGround = 0, alive = 0; float travel = 0f;
                foreach (var p in mine)
                {
                    if (!Contains(pp, p) || !p.Landed) continue;
                    alive++;
                    if (Vector3.Dot(p.Rot * Vector3.up, Vector3.up) > 0.95f) landedFlat++;
                    if (p.OnWater || Mathf.Abs(p.GroundY - clump.y) < 0.2f) onGround++;
                    travel += new Vector2(p.Pos.x - clump.x, p.Pos.z - clump.z).magnitude;
                }
                bool landed = allDown && alive > 0 && landedFlat == alive && onGround == alive;
                float meanTravel = alive > 0 ? travel / alive : 0f;
                bool drifted = meanTravel > 0.03f;

                // fade
                r0 = Time.realtimeSinceStartup; g0 = Time.time;
                bool gone = false;
                while (!gone && Time.realtimeSinceStartup - r0 < 8f && Time.time - g0 < 0.5f + D.PetalFadeSeconds + 2f)
                {
                    gone = true;
                    foreach (var p in mine) if (Contains(pp, p)) { gone = false; break; }
                    if (!gone) yield return null;
                }

                // a hit right by the clump (a kill)
                var before = new HashSet<PetalPuffs.Petal>(pp.Petals);
                int bursts0 = pp.HitBursts;
                int shed = pp.HitBurst(clump + new Vector3(0.05f, 0f, 0f), Vector3.right, true);
                int fromHit = 0, pushed = 0;
                foreach (var p in pp.Petals)
                {
                    if (before.Contains(p) || p.Base != clump) continue;
                    fromHit++;
                    if (p.Vel.x > 0f) pushed++;
                }
                int wantHit = Mathf.Max(1, Mathf.RoundToInt(D.PetalHitCount.x) + D.PetalKillExtra);
                bool hit = shed >= 1 && pp.HitBursts >= bursts0 + 1 && fromHit >= wantHit && pushed == fromHit;

                liveOk = kicked && rose && landed && drifted && gone && hit;
                live = $"kicked={kicked}({first.Count}) rose={rose} landed={landed}({landedFlat}/{alive} flat, {onGround} on ground) travel={meanTravel:F2} gone={gone} hit={hit}({fromHit}/{wantHit}, pushed {pushed})";
            }
            finally
            {
                pp.HerForTest = null; pp.IgnorePlayerForTest = false; pp.RestForTest = null; pp.KickChanceForTest = null;
            }
            bool ok = rule && liveOk;
            results.Add($"LOOK_PETALPUFF {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }

        static bool Contains(PetalPuffs pp, PetalPuffs.Petal p)
        {
            foreach (var x in pp.Petals) if (x == p) return true;
            return false;
        }
    }
}
