using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // GROUND_DEBRIS self-test: rules (the chip count follows the reach between its floor and cap; a flight step falls,
    // bounces back up with less speed and comes to rest when too slow; a chip keeps its size until its last moments
    // and is gone at the end; the launch goes out and up; a rock mesh is flat shaded with 60 corners and fits its
    // size). Live: a throw makes the set number of chips that rise, never sink below the ground while flying, bounce
    // or settle, and are all gone by their longest life. Debris off / no material / time paused: that part is
    // reported, not judged.
    public static class GroundDebrisTests
    {
        [AddonSelfTest]
        static IEnumerator GroundDebrisTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = GroundDebris.DebrisCount(2f, 3f, 4, 12) == 6
                        && GroundDebris.DebrisCount(0.5f, 3f, 4, 12) == 4
                        && GroundDebris.DebrisCount(10f, 3f, 4, 12) == 12
                        && GroundDebris.DebrisCount(0f, 3f, 0, 12) == 0;
            Vector3 p = new Vector3(0f, 1f, 0f), v = new Vector3(1f, 0f, 0f);
            rule &= GroundDebris.DebrisStep(ref p, ref v, 0.1f, 18f, 0f, 0.35f, 0.5f, 0.7f) == 0 && v.y < 0f && p.y < 1f && p.y > 0f;
            p = new Vector3(0f, 0.01f, 0f); v = new Vector3(1f, -5f, 0f);
            rule &= GroundDebris.DebrisStep(ref p, ref v, 0.1f, 18f, 0f, 0.35f, 0.5f, 0.7f) == 1
                    && Mathf.Abs(p.y) < eps && Mathf.Abs(v.y - 6.8f * 0.35f) < 0.01f && Mathf.Abs(v.x - 0.5f) < eps;
            p = new Vector3(0f, 0.01f, 0f); v = new Vector3(0.3f, -1f, 0f);
            rule &= GroundDebris.DebrisStep(ref p, ref v, 0.01f, 18f, 0f, 0.35f, 0.5f, 0.7f) == 2 && v.sqrMagnitude < eps && Mathf.Abs(p.y) < eps;
            rule &= Mathf.Abs(GroundDebris.DebrisShrink(0f, 2.4f, 0.6f) - 1f) < eps
                    && Mathf.Abs(GroundDebris.DebrisShrink(1.7f, 2.4f, 0.6f) - 1f) < eps
                    && Mathf.Abs(GroundDebris.DebrisShrink(2.1f, 2.4f, 0.6f) - 0.75f) < 0.01f
                    && GroundDebris.DebrisShrink(2.5f, 2.4f, 0.6f) < eps;
            Vector3 l = GroundDebris.DebrisLaunch(new Vector3(1f, 0.5f, 0f), 2f, 4f);
            rule &= Mathf.Abs(l.x - 2f) < eps && Mathf.Abs(l.y - 4f) < eps && Mathf.Abs(l.z) < eps;
            rule &= GroundDebris.DebrisLaunch(Vector3.zero, 2f, 0f).sqrMagnitude > 3.9f;
            var rock = GroundDebris.RockMesh(77, 0.3f);
            bool mesh = rock != null && rock.vertexCount == 60 && rock.normals.Length == 60
                        && rock.bounds.extents.x <= 0.5f * 1.3f + eps && rock.bounds.extents.y <= 0.5f * 1.3f + eps && rock.bounds.extents.x > 0.2f;
            if (rock != null) Object.Destroy(rock);
            rule &= mesh;

            var L = Morion.UiSkin.Look;
            if (L == null || !L.DebrisEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"GROUND_DEBRIS rule={rule}(mesh={mesh}) live=(not judged: debris off or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            Vector3 spot = new Vector3(372f, 64f, -380f);
            int want = GroundDebris.DebrisCount(2f, L.DebrisPerMeter, L.DebrisMin, L.DebrisMax);
            want = Mathf.Min(want, Mathf.Max(1, L.DebrisCap));
            if (GroundDebris.Instance != null) GroundDebris.Instance.ClearForTest();
            int t0 = GroundDebris.Thrown, w0 = GroundDebris.Throws, b0 = GroundDebris.BouncesSeen, s0 = GroundDebris.Settled;
            int made = GroundDebris.Throw(spot, Vector3.up, 2f);
            var D = GroundDebris.Instance;
            if (made == 0 && D == null)
            {
                results.Add($"GROUND_DEBRIS rule={rule}(mesh={mesh}) live=(not judged: no material) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool count = made == want && GroundDebris.Thrown == t0 + made && GroundDebris.Throws == w0 + 1 && D != null && D.LiveCount >= made;
            bool shapes = D != null && D.ShapesForTest == Mathf.Clamp(L.DebrisShapes, 1, 6);

            float longest = Mathf.Max(0.3f, L.DebrisLife * 1.15f);
            float hi = 0f, lo = 0f; bool rose = false, others = false;
            float g = Time.time, r = Time.realtimeSinceStartup;
            while (D != null && Time.time - g < longest + 0.4f && Time.realtimeSinceStartup - r < longest + 6f)
            {
                yield return null;
                if (D == null) break;
                if (GroundDebris.Throws != w0 + 1) others = true;   // a real blow threw more: the end count is not ours alone
                if (D.LiveCount == 0) break;
                float low = D.LowestChipForTest(out float top);
                hi = Mathf.Max(hi, top); lo = Mathf.Min(lo, low);
                if (top > 0.2f) rose = true;
            }
            bool landed = GroundDebris.BouncesSeen > b0 || GroundDebris.Settled > s0;
            bool gone = D == null || others || D.LiveCount == 0;
            bool ground = lo >= -eps;
            bool ok = rule && count && shapes && rose && ground && landed && gone;
            results.Add($"GROUND_DEBRIS rule={rule}(mesh={mesh}) count={count}({made}/{want}) shapes={shapes} rose={rose}({hi:0.00}m) ground={ground}({lo:0.000}) "
                        + $"landed={landed}(b{GroundDebris.BouncesSeen - b0} s{GroundDebris.Settled - s0}) gone={gone}{(others ? "(other blows)" : "")} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
