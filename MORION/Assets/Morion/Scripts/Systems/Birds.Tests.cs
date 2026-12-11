using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class BirdsTests
    {
        // LOOK_BIRDS: a flock starts with a count in range, high above her, leader in front of the V; it moves
        // along its line at flight speed; wings beat (angle swings both ways) and glide in turns; it is drawn;
        // it ends once it has crossed and the sky is empty again.
        [AddonSelfTest]
        static IEnumerator BirdsTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.BirdsEnabled) { results.Add("LOOK_BIRDS off in profile PASS"); yield break; }
            if (Birds.Instance == null) new GameObject("Birds").AddComponent<Birds>();
            yield return null;
            var b = Birds.Instance;
            if (b == null) { results.Add("LOOK_BIRDS no birds system FAIL"); yield break; }
            b.ClearForTest();

            b.StartFlight();
            int n = b.Flock.Count;
            int lo = Mathf.Min(L.BirdsCount.x, L.BirdsCount.y), hi = Mathf.Max(L.BirdsCount.x, L.BirdsCount.y);
            bool count = n >= Mathf.Max(1, lo) && n <= Mathf.Max(1, hi);
            var pc = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            float baseY = pc != null ? pc.transform.position.y : 0f;
            bool high = true, leaderFront = true;
            Vector3 dir = b.Direction;
            for (int i = 0; i < n; i++)
            {
                high &= b.Flock[i].Pos.y - baseY >= Mathf.Min(L.BirdsHeight.x, L.BirdsHeight.y) - 1f;
                if (i > 0) leaderFront &= Vector3.Dot(b.Flock[i].Pos - b.Flock[0].Pos, dir) < L.BirdsJitter + 0.6f;
            }

            // fly 2 s in fixed steps: distance covered and the wing beat
            Vector3 p0 = b.Flock[0].Pos;
            float travel0 = b.Travel, minW = 999f, maxW = -999f;
            for (int k = 0; k < 120; k++)
            {
                b.Step(L, 1f / 60f);
                if (!b.Flying) break;
                foreach (var x in b.Flock) { minW = Mathf.Min(minW, x.WingAngle); maxW = Mathf.Max(maxW, x.WingAngle); }
            }
            float covered = b.Travel - travel0;
            bool moves = Mathf.Abs(covered - L.BirdsSpeed * 2f) < 0.2f && Vector3.Dot(b.Flock[0].Pos - p0, dir) > L.BirdsSpeed * 1.5f;
            bool beats = maxW > 15f && minW < -15f;

            yield return null;
            bool drawn = b.Drawn == b.Flock.Count && b.Drawn > 0;

            // finish the crossing
            int guard = 0;
            while (b.Flying && guard++ < 10000) b.Step(L, 0.05f);
            bool ends = !b.Flying;

            bool ok = count && high && leaderFront && moves && beats && drawn && ends;
            results.Add($"LOOK_BIRDS n={n} high={high} V={leaderFront} moved={covered:0.0}m beat={minW:0}..{maxW:0}deg drawn={drawn} instanced={b.Instanced}{(b.InstancingRefused ? "(refused->per-bird)" : "")} ends={ends} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
