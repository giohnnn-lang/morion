using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // FX_BUTTERFLYDART self-test: rule (the dart heads flat away from the creature; right on top of it, a flat fallback;
    // no fallback, forward). Live on a butterfly away from the heroine: a creature springing at it from one side makes
    // it dart (counted, flying fast and off its flower) and carries it away from that side, and the dart ends after its
    // time. No butterflies: reported, not judged.
    public static class ButterflyDartTests
    {
        [AddonSelfTest]
        static IEnumerator ButterflyDartTest(List<string> results)
        {
            bool rule = (Butterflies.DartAwayFrom(Vector3.zero, new Vector3(2f, 5f, 0f), Vector3.forward) - Vector3.right).magnitude < 1e-5f
                        && (Butterflies.DartAwayFrom(Vector3.one, Vector3.one, new Vector3(0f, 3f, -2f)) - Vector3.back).magnitude < 1e-5f
                        && (Butterflies.DartAwayFrom(Vector3.one, Vector3.one, Vector3.zero) - Vector3.forward).magnitude < 1e-5f;

            string live = "no butterfly (not judged)"; bool liveOk = true;
            var bf = Butterflies.Instance;
            var L = Morion.UiSkin.Look;
            Butterflies.Fly pick = null;
            if (bf != null && bf.Flies != null && L.ButterflyDartEnabled && Time.timeScale >= 0.05f)
            {
                Vector3 hp = bf.Player != null ? bf.Player.position : new Vector3(9999f, 0f, 9999f);
                float best = -1f;
                foreach (var f in bf.Flies)
                {
                    if (f == null || f.Darting) continue;
                    Vector3 d = f.Pos - hp; d.y = 0f;
                    // clear of her startle and well inside the ring where it would be brought back near her; a shown one first
                    if (d.magnitude < L.ButterflyFleeRadius + 1f || d.magnitude > L.ButterflyRadius * 0.8f) continue;
                    float m = (f.Scale > 0.5f ? 100f : 0f) - d.magnitude;
                    if (m > best || pick == null) { best = m; pick = f; }
                }
            }
            if (pick != null)
            {
                bool darted = false, fled = false, away = false, ended = false;
                int n0 = bf.Darts;
                Vector3 p0 = pick.Pos;
                Vector3 toHer = (bf.Player != null ? bf.Player.position : p0 + Vector3.forward) - p0; toHer.y = 0f;
                Vector3 side = toHer.sqrMagnitude > 1e-4f ? Vector3.Cross(Vector3.up, toHer.normalized) : Vector3.right;   // across, not toward or away from her
                bf.Dart(pick, p0 - side * 0.3f);
                darted = bf.Darts == n0 + 1 && pick.Darting && !pick.Resting && (pick.DartAway - side).magnitude < 1e-3f;
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (Time.time - g < 1f && Time.realtimeSinceStartup - r < 5f)
                {
                    yield return null;
                    fled |= pick.Fleeing;
                }
                away = Vector3.Dot(pick.Pos - p0, side) > 0.3f;
                float len = Mathf.Max(0.05f, L.ButterflyDartSeconds);
                g = Time.time; r = Time.realtimeSinceStartup;
                while (pick.Darting && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f) yield return null;
                ended = !pick.Darting;
                bool moved = true;
                for (int k = 0; k < bf.Flies.Count; k++) if (bf.Flies[k] == pick) { moved = false; break; }
                liveOk = moved || (darted && fled && away && ended);
                live = moved ? "butterfly gone mid-test (not judged)" : $"darted={darted} fled={fled} away={away}({Vector3.Dot(pick.Pos - p0, side):0.00}m) ended={ended}";
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"FX_BUTTERFLYDART rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
