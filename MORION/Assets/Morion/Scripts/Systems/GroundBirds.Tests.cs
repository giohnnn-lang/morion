using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class GroundBirdsTests
    {
        // LOOK_GROUNDBIRDS: a hop starts and ends where asked and peaks at its height mid-way; a peck dips twice
        // and is up at both ends; flying off goes straight away from the trouble; she startles them close by, or a
        // little farther when running; coming down, the height drops sooner than the ground is covered and never
        // goes below the landing point. Live (a test flock under the map, a test stand-in for her): the flock comes
        // down from above and lands spread around its spot, pecks and hops about on the ground, bursts up and away
        // when she comes close and is gone; a hit far off leaves another flock alone, a hit by it sends it off.
        [AddonSelfTest]
        static IEnumerator GroundBirdsTest(List<string> results)
        {
            Vector3 a = new Vector3(0f, 1f, 0f), b = new Vector3(0.3f, 1f, 0f);
            bool hop = (GroundBirds.HopArc(a, b, 0.06f, 0f) - a).magnitude < 1e-5f && (GroundBirds.HopArc(a, b, 0.06f, 1f) - b).magnitude < 1e-5f
                && Mathf.Abs(GroundBirds.HopArc(a, b, 0.06f, 0.5f).y - 1.06f) < 1e-4f;
            int dips = 0; bool down = false;
            for (int i = 0; i <= 200; i++) { bool d = GroundBirds.PeckDip(i / 200f) > 0.9f; if (d && !down) dips++; down = d; }
            bool peck = dips == 2 && GroundBirds.PeckDip(0f) < 1e-4f && GroundBirds.PeckDip(1f) < 1e-4f && GroundBirds.PeckDip(0.5f) < 1e-4f;
            bool flee = (GroundBirds.FleeDirection(new Vector3(1f, 0f, 0f), Vector3.zero) - Vector3.right).magnitude < 1e-5f
                && (GroundBirds.FleeDirection(new Vector3(0f, 0f, -2f), new Vector3(0f, 3f, 0f)) - Vector3.back).magnitude < 1e-5f
                && GroundBirds.FleeDirection(Vector3.one, Vector3.one) == Vector3.right;
            var P = ScriptableObject.CreateInstance<LookProfile>();
            bool startle = GroundBirds.Startled(P.GroundBirdStartle - 0.5f, 0f, P) && !GroundBirds.Startled(P.GroundBirdStartle + 0.5f, 0f, P)
                && GroundBirds.Startled(P.GroundBirdStartle + 0.5f, P.GroundBirdRunSpeed + 1f, P) && !GroundBirds.Startled(P.GroundBirdRunStartle + 0.5f, P.GroundBirdRunSpeed + 1f, P);
            Object.Destroy(P);
            Vector3 from = new Vector3(-8f, 6f, 0f), to = Vector3.zero;
            bool path = (GroundBirds.ArrivePath(from, to, 0f) - from).magnitude < 1e-5f && (GroundBirds.ArrivePath(from, to, 1f) - to).magnitude < 1e-5f;
            float lastY = from.y;
            for (int i = 1; i <= 100; i++)
            {
                Vector3 p = GroundBirds.ArrivePath(from, to, i / 100f);
                if (p.y > lastY + 1e-5f || p.y < to.y - 1e-5f) path = false;
                float hShare = (p.x - from.x) / (to.x - from.x), vShare = (from.y - p.y) / (from.y - to.y);
                if (i < 100 && vShare + 1e-5f < hShare) path = false;
                lastY = p.y;
            }
            bool rule = hop && peck && flee && startle && path;
            string ruleText = $"rule={rule} (hop={hop} peck={peck} flee={flee} startle={startle} path={path})";

            var gb = GroundBirds.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (gb == null || !D.GroundBirdsEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"LOOK_GROUNDBIRDS {ruleText} (live skipped: no bird system, off or paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            string live; bool liveOk;
            Vector3 spot = new Vector3(620f, -450f, 640f);
            gb.ThreatForTest = spot + new Vector3(60f, 0f, 0f);   // nobody near
            gb.IgnoreNightForTest = true;
            try
            {
                // arrival
                int arrivals0 = gb.Arrivals;
                var f = gb.SpawnFlockForTest(spot, true);
                float high = float.MinValue, r0 = Time.realtimeSinceStartup, g0 = Time.time;
                while (!f.Landed && Time.realtimeSinceStartup - r0 < 10f && Time.time - g0 < D.GroundBirdArriveSeconds + 3f)
                {
                    foreach (var x in f.Birds) high = Mathf.Max(high, x.Pos.y);
                    yield return null;
                }
                int spread = 0;
                foreach (var x in f.Birds)
                    if (x.State == GroundBirds.State.Ground && new Vector2(x.Land.x - spot.x, x.Land.z - spot.z).magnitude <= D.GroundBirdSpread + 0.01f
                        && Mathf.Abs(x.Land.y - spot.y) < 1e-3f && x.Pos.y >= spot.y - 1e-3f && x.Pos.y <= spot.y + D.GroundBirdHopHeight * D.GroundBirdSize + 0.01f) spread++;
                bool arrived = f.Landed && gb.Arrivals >= arrivals0 + 1 && high > spot.y + 2f && spread == f.Birds.Count;

                // on the ground
                bool sawPeck = false, sawHop = false, stayed = true;
                r0 = Time.realtimeSinceStartup; g0 = Time.time;
                while ((!sawPeck || !sawHop || Time.time - g0 < 2f) && Time.realtimeSinceStartup - r0 < 12f && Time.time - g0 < 8f)
                {
                    yield return null;
                    foreach (var x in f.Birds)
                    {
                        if (x.Act == GroundBirds.Act.Peck) sawPeck = true;
                        if (x.Act == GroundBirds.Act.Hop) sawHop = true;
                        if (x.State != GroundBirds.State.Ground || x.Pos.y < spot.y - 1e-3f || x.Pos.y > spot.y + D.GroundBirdHopHeight * D.GroundBirdSize + 0.01f
                            || new Vector2(x.Pos.x - spot.x, x.Pos.z - spot.z).magnitude > D.GroundBirdSpread + D.GroundBirdHop.y * D.GroundBirdSize + 0.3f) stayed = false;
                    }
                }
                bool ground = sawPeck && sawHop && stayed && !f.Fled;

                // she comes close
                int scat0 = gb.Scatters;
                Vector3 threat = spot + new Vector3(2f, 0f, 0f);
                var dist0 = new Dictionary<GroundBirds.Bird, float>();
                foreach (var x in f.Birds) dist0[x] = new Vector2(x.Pos.x - threat.x, x.Pos.z - threat.z).magnitude;
                gb.ThreatForTest = threat;
                yield return null; yield return null;
                bool fled = f.Fled && gb.Scatters >= scat0 + 1;
                foreach (var x in f.Birds) if (x.State != GroundBirds.State.Flee) fled = false;
                g0 = Time.time; r0 = Time.realtimeSinceStartup;
                while (Time.time - g0 < 1.2f && Time.realtimeSinceStartup - r0 < 6f) yield return null;
                int away = 0;
                foreach (var x in f.Birds)
                    if (x.Gone || (new Vector2(x.Pos.x - threat.x, x.Pos.z - threat.z).magnitude > dist0[x] + 1f && x.Pos.y > spot.y + 0.5f)) away++;
                bool flewOff = fled && away == f.Birds.Count;
                gb.ThreatForTest = spot + new Vector3(60f, 0f, 0f);
                g0 = Time.time; r0 = Time.realtimeSinceStartup;
                bool gone = false;
                while (!gone && Time.time - g0 < D.GroundBirdFleeSeconds + D.GroundBirdFleeDelay + 2f && Time.realtimeSinceStartup - r0 < 12f)
                {
                    gone = true; foreach (var x in gb.Flocks) if (x == f) gone = false;
                    if (!gone) yield return null;
                }

                // a hit far off, then one by it
                var f2 = gb.SpawnFlockForTest(spot, false);
                yield return null;
                int farN = gb.Alarm(spot + new Vector3(50f, 0f, 0f), D.GroundBirdHitAlarm);
                bool calm = farN == 0 && !f2.Fled;
                int nearN = gb.Alarm(spot + new Vector3(1f, 0f, 1f), D.GroundBirdHitAlarm);
                bool alarmed = nearN >= 1 && f2.Fled;
                foreach (var x in f2.Birds) if (x.State != GroundBirds.State.Flee) alarmed = false;
                bool alarm = calm && alarmed;

                liveOk = arrived && ground && flewOff && gone && alarm;
                live = $"arrived={arrived}(high {high - spot.y:F1}, {spread}/{f.Birds.Count} spread) ground={ground}(peck {sawPeck} hop {sawHop} stayed {stayed}) flewOff={flewOff}({away}/{f.Birds.Count}) gone={gone} alarm={alarm}(far {farN} near {nearN})";
            }
            finally
            {
                gb.ThreatForTest = null; gb.IgnoreNightForTest = false; gb.DropTestFlocksForTest();
            }
            bool ok = rule && liveOk;
            results.Add($"LOOK_GROUNDBIRDS {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
