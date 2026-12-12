using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class LeafSwirlsTests
    {
        // LOOK_LEAFSWIRL: the whirl's strength is 0 at both ends and full in the middle; a gust starts one only as it
        // rises through the threshold; a leaf lies where it was until the whirl picks it up, then circles on the
        // spiral. Live (a test whirl under the map): the leaves are lifted and circle, the whirl wanders with the
        // wind, then dies down, every leaf flies out, lands flat on the ground and shrinks away, and it is gone.
        [AddonSelfTest]
        static IEnumerator LeafSwirlsTest(List<string> results)
        {
            bool env = LeafSwirls.Envelope(0f, 3.5f, 0.5f, 0.8f) == 0f && LeafSwirls.Envelope(3.5f, 3.5f, 0.5f, 0.8f) == 0f
                && Mathf.Abs(LeafSwirls.Envelope(1.75f, 3.5f, 0.5f, 0.8f) - 1f) < 1e-4f && Mathf.Abs(LeafSwirls.Envelope(0.25f, 3.5f, 0.5f, 0.8f) - 0.5f) < 1e-4f;
            bool gust = LeafSwirls.GustRose(0.6f, 0.75f, 0.72f) && !LeafSwirls.GustRose(0.75f, 0.8f, 0.72f) && !LeafSwirls.GustRose(0.8f, 0.6f, 0.72f);
            Vector3 start = new Vector3(1f, 0f, 2f), c = new Vector3(0f, 0f, 0f);
            bool orbit = (LeafSwirls.OrbitPoint(start, c, 0f, 0.5f, 1f, 0f) - start).magnitude < 1e-5f
                && (LeafSwirls.OrbitPoint(start, c, 0f, 0.5f, 1f, 1f) - new Vector3(0.5f, 1f, 0f)).magnitude < 1e-4f
                && (LeafSwirls.OrbitPoint(start, c, 90f, 0.5f, 1f, 1f) - new Vector3(0f, 1f, 0.5f)).magnitude < 1e-4f;
            bool rule = env && gust && orbit;
            string ruleText = $"rule={rule} (env={env} gust={gust} orbit={orbit})";

            var ls = LeafSwirls.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (ls == null || !D.LeafSwirlsEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"LOOK_LEAFSWIRL {ruleText} (live skipped: no swirl system, off or paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            string live; bool liveOk;
            Vector3 spot = new Vector3(-640f, -520f, 610f);
            ls.HerForTest = spot + new Vector3(80f, 0f, 0f);
            ls.RestForTest = 0.4f;
            try
            {
                var s = ls.SpawnForTest(spot);
                var l0 = s.Leaves[0];
                float angle0 = l0.Angle, maxH = 0f;
                float r0 = Time.realtimeSinceStartup, g0 = Time.time;
                while (!s.Done && Time.realtimeSinceStartup - r0 < 12f && Time.time - g0 < s.Life + 2f)
                {
                    yield return null;
                    foreach (var l in s.Leaves) if (!l.Released) maxH = Mathf.Max(maxH, l.Pos.y - spot.y);
                }
                float turned = l0.Angle - angle0;
                bool lifted = maxH > 0.25f && turned > 180f;
                Vector3 wind = PetalPuffs.WindVelocity(D, WindDirector.Current);
                float drift = wind.sqrMagnitude > 1e-6f ? Vector3.Dot(s.Center - s.Start, wind.normalized) : 0f;
                bool windy = WindDirector.Current > 0.2f && D.SwirlDrift > 0f;
                bool wandered = !windy || drift > 0.05f;
                bool released = s.Done;
                foreach (var l in s.Leaves) if (!l.Released) released = false;

                // down, flat, then gone
                int checkedFlat = 0, flat = 0, onGround = 0;
                r0 = Time.realtimeSinceStartup; g0 = Time.time;
                bool allDown = false;
                while (!allDown && Time.realtimeSinceStartup - r0 < 10f && Time.time - g0 < 8f)
                {
                    yield return null;
                    allDown = true;
                    foreach (var l in s.Leaves)
                    {
                        if (!l.Landed && !l.Gone) allDown = false;
                        if (l.Landed && !l.Gone && l.LandT > 0.25f && l.LandT < 0.4f)
                        {
                            checkedFlat++;
                            if (Vector3.Dot(l.Rot * Vector3.up, Vector3.up) > 0.95f || Vector3.Dot(l.Rot * Vector3.up, Vector3.up) < -0.95f) flat++;
                            if (Mathf.Abs(l.Pos.y - (spot.y + 0.004f)) < 0.01f) onGround++;
                        }
                    }
                }
                bool landed = allDown && checkedFlat > 0 && flat == checkedFlat && onGround == checkedFlat;
                bool gone = false;
                r0 = Time.realtimeSinceStartup; g0 = Time.time;
                while (!gone && Time.realtimeSinceStartup - r0 < 8f && Time.time - g0 < 0.4f + D.SwirlLeafFadeSeconds + 2f)
                {
                    gone = true; foreach (var x in ls.Swirls) if (x == s) gone = false;
                    if (!gone) yield return null;
                }
                liveOk = lifted && wandered && released && landed && gone;
                live = $"lifted={lifted}(high {maxH:F2}, turned {turned:F0}) wandered={wandered}({(windy ? drift.ToString("F2") : "calm, not judged")}) released={released} landed={landed}({flat}/{checkedFlat} flat, {onGround} on ground) gone={gone}";
            }
            finally
            {
                ls.HerForTest = null; ls.RestForTest = null; ls.DropTestSwirlsForTest();
            }
            bool ok = rule && liveOk;
            results.Add($"LOOK_LEAFSWIRL {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
