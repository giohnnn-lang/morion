using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class FlowerBeesTests
    {
        // LOOK_BEES: a flight starts and ends where asked and bows up mid-way; the hover buzz stays small but moves;
        // she scares a bee close by, or a little farther when running; a flee goes away from her and up, fast at
        // first; the next flower is within reach, never the one it is on or one near her. Live (test flowers and a
        // test stand-in for her under the map): a bee flies in and hovers over a flower buzzing with its wings
        // beating, hops to another flower tipped nose-down, darts away and up when she comes close, settles on a
        // flower out of her way, and flies off and is gone when sent home.
        [AddonSelfTest]
        static IEnumerator FlowerBeesTest(List<string> results)
        {
            Vector3 a = new Vector3(0f, 1f, 0f), b = new Vector3(2f, 1f, 0f);
            bool path = (FlowerBees.FlightPath(a, b, 0f, 0.25f, 0.12f, 3.3f) - a).magnitude < 1e-5f
                && (FlowerBees.FlightPath(a, b, 1f, 0.25f, 0.12f, 3.3f) - b).magnitude < 1e-4f
                && Mathf.Abs(FlowerBees.FlightPath(a, b, 0.5f, 0.25f, 0.12f, 3.3f).y - 1.25f) < 1e-4f;
            float maxAxis = 0f; Vector3 lo = Vector3.one * 9f, hi = -Vector3.one * 9f;
            for (int i = 0; i <= 400; i++)
            {
                Vector3 z = FlowerBees.Buzz(i * 0.01f, 3.1f, 0.03f, 2.6f);
                maxAxis = Mathf.Max(maxAxis, Mathf.Abs(z.x), Mathf.Abs(z.y), Mathf.Abs(z.z));
                lo = Vector3.Min(lo, z); hi = Vector3.Max(hi, z);
            }
            bool buzz = maxAxis <= 0.03f + 1e-5f && (hi.x - lo.x) > 0.02f && (hi.z - lo.z) > 0.02f && (hi.y - lo.y) > 0.005f;
            var P = ScriptableObject.CreateInstance<LookProfile>();
            bool scared = FlowerBees.Scared(P.BeeFleeRadius - 0.2f, 0f, P) && !FlowerBees.Scared(P.BeeFleeRadius + 0.2f, 0f, P)
                && FlowerBees.Scared(P.BeeFleeRadius + 0.2f, P.BeeRunSpeed + 1f, P) && !FlowerBees.Scared(P.BeeFleeRadius * P.BeeRunMul + 0.2f, P.BeeRunSpeed + 1f, P);
            Object.Destroy(P);
            bool flee = FlowerBees.FleeOffset(Vector3.right, 2f, 1f, 0.5f, 0f).magnitude < 1e-5f;
            Vector3 f1 = FlowerBees.FleeOffset(Vector3.right * 3f, 2f, 1f, 0.5f, 0.5f), f2 = FlowerBees.FleeOffset(Vector3.right * 3f, 2f, 1f, 0.5f, 1f);
            flee &= f1.x > 0f && f2.x > f1.x && f2.y > f1.y && Mathf.Abs(f2.z) < 1e-5f && f1.x > f2.x * 0.5f && Mathf.Abs(f2.y - 0.5f) < 1e-4f;
            var row = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f), new Vector3(6f, 0f, 0f) };
            var rng = new System.Random(3);
            bool pick = true;
            for (int i = 0; i < 40; i++)
            {
                int k = FlowerBees.PickFlower(row, row[0], 3f, row[0], null, 0f, null, rng);
                if (k != 1 && k != 2) pick = false;
                k = FlowerBees.PickFlower(row, row[0], 3f, row[0], new Vector3(1f, 0f, 0f), 0.5f, null, rng);
                if (k != 2) pick = false;
            }
            pick &= FlowerBees.PickFlower(row, row[3], 3f, row[3], null, 0f, null, rng) == -1
                && FlowerBees.PickFlower(row, row[0], 3f, row[0], null, 0f, f => f.x < 2.5f, rng) == -1;
            bool rule = path && buzz && scared && flee && pick;
            string ruleText = $"rule={rule} (path={path} buzz={buzz} scared={scared} flee={flee} pick={pick})";

            var fb = FlowerBees.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (fb == null || D == null || !D.BeesEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"LOOK_BEES {ruleText} (live skipped: no bee system, off or paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            string live; bool liveOk;
            Vector3 o = new Vector3(700f, -460f, 700f);   // a throwaway spot under the map
            var flowers = new List<Vector3>();
            for (int i = 0; i < 5; i++) flowers.Add(o + new Vector3(i * 1.2f, 0f, 0f));
            fb.FlowersForTest = flowers;
            fb.HerForTest = o + new Vector3(0f, 0f, 60f);   // nobody near
            fb.DwellMulForTest = 0.25f;
            float hover = Mathf.Max(0f, D.BeeHover);
            bool arrived = false, hovered = true, buzzed = false, flapped = false, hopped = false, tipped = false;
            bool fled = false, fledAway = false, settled = false, gone = false;
            float wingLo = 0f, wingHi = 0f, maxPitch = 0f, maxOff = 0f;
            Vector3 vLo = Vector3.one * 1e6f, vHi = -Vector3.one * 1e6f;
            try
            {
                var bee = fb.SpawnForTest(flowers[0]);
                Vector3 home = flowers[0] + Vector3.up * hover;
                float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                // arrival, then hovering over the first flower
                while (Time.time - g0 < 8f && Time.realtimeSinceStartup - r0 < 20f && bee.Visits < 1) yield return null;
                arrived = bee.Visits >= 1;
                while (arrived && bee.State == FlowerBees.State.Visit && bee.Hops == 0 && Time.time - g0 < 12f && Time.realtimeSinceStartup - r0 < 25f)
                {
                    maxOff = Mathf.Max(maxOff, (bee.Pos - home).magnitude);
                    vLo = Vector3.Min(vLo, bee.Pos); vHi = Vector3.Max(vHi, bee.Pos);
                    wingLo = Mathf.Min(wingLo, bee.Wing); wingHi = Mathf.Max(wingHi, bee.Wing);
                    yield return null;
                }
                hovered = maxOff <= D.BeeBuzz * 1.6f + 1e-3f;
                buzzed = (vHi - vLo).magnitude > D.BeeBuzz * 0.3f;
                flapped = wingLo < -D.BeeWingDeg * 0.5f && wingHi > D.BeeWingDeg * 0.5f;
                // the hop to the next flower
                while (Time.time - g0 < 16f && Time.realtimeSinceStartup - r0 < 30f && !(bee.Hops >= 1 && bee.State == FlowerBees.State.Visit))
                {
                    if (bee.State == FlowerBees.State.Fly) maxPitch = Mathf.Max(maxPitch, bee.Pitch);
                    yield return null;
                }
                hopped = bee.Hops >= 1 && bee.Visits >= 2;
                tipped = maxPitch > D.BeeFlyPitch * 0.5f;

                // she comes close: it darts away and up
                Vector3 at = bee.Pos;
                Vector3 herAt = at + new Vector3(-0.4f, 0f, 0.1f); herAt.y = at.y;
                fb.HerForTest = herAt;
                float g1 = Time.time, r1 = Time.realtimeSinceStartup;
                while (Time.time - g1 < 1f && Time.realtimeSinceStartup - r1 < 5f && bee.Flees == 0) yield return null;
                fled = bee.Flees >= 1;
                float startDist = new Vector2(at.x - herAt.x, at.z - herAt.z).magnitude;
                while (fled && bee.State == FlowerBees.State.Flee && Time.time - g1 < 3f && Time.realtimeSinceStartup - r1 < 10f) yield return null;
                Vector3 end = bee.Pos;
                fledAway = fled && new Vector2(end.x - herAt.x, end.z - herAt.z).magnitude > startDist + 0.5f && end.y > at.y + 0.1f;
                // then a flower out of her way (chosen as the dart ended; she steps off so the flight back is left alone)
                Vector3 chosen = bee.To;
                fb.HerForTest = o + new Vector3(0f, 0f, 60f);
                int visits = bee.Visits;
                while (Time.time - g1 < 10f && Time.realtimeSinceStartup - r1 < 25f && bee.Visits == visits && !bee.Gone) yield return null;
                settled = bee.Visits > visits && bee.State != FlowerBees.State.Leave && new Vector2(chosen.x - herAt.x, chosen.z - herAt.z).magnitude >= D.BeeFleeRadius * 1.5f - 1e-3f;

                // sent home: it flies off and is gone
                fb.SendHomeForTest(bee);
                float g2 = Time.time, r2 = Time.realtimeSinceStartup;
                while (Time.time - g2 < 8f && Time.realtimeSinceStartup - r2 < 20f && !bee.Gone) yield return null;
                gone = bee.Gone;
                foreach (var x in fb.Bees) if (x == bee) gone = false;
            }
            finally
            {
                fb.DropTestBeesForTest();
                fb.FlowersForTest = null;
                fb.HerForTest = null;
                fb.DwellMulForTest = 1f;
            }
            liveOk = arrived && hovered && buzzed && flapped && hopped && tipped && fled && fledAway && settled && gone;
            live = $"arrived={arrived} hovered={hovered}({maxOff:0.000}) buzzed={buzzed} flapped={flapped} hopped={hopped} tipped={tipped}({maxPitch:0.0}) fled={fled} away={fledAway} settled={settled} gone={gone} natural={fb.Bees.Count} flowers={fb.FlowersSeen}";
            bool ok = rule && liveOk;
            results.Add($"LOOK_BEES {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
