using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;

namespace Morion.Systems
{
    public static class FootprintsTests
    {
        // LOOK_PRINTS: a step on dry ground lays a print on the ground under the foot (found under her, not on
        // her own collider), mirrored for the left foot; a near-standing step leaves none, nor does a step in
        // pond water; a step in rain gives a stronger print; prints fade away after PrintStay + PrintFade and the
        // whole trail draws as one mesh.
        [AddonSelfTest]
        static IEnumerator PrintsTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.PrintsEnabled) { results.Add("LOOK_PRINTS off in profile PASS"); yield break; }
            var fp = Footprints.Instance;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (fp == null || ctl == null) { results.Add("LOOK_PRINTS no prints/heroine (skipped) PASS"); yield break; }
            if (!fp.HasMaterial) { results.Add("LOOK_PRINTS no Morion/Print material FAIL"); yield break; }
            fp.ClearForTest();
            var root = ctl.transform;
            Vector3 at = root.position + root.right * 0.12f + Vector3.up * 0.05f;

            Footprints.Leave(0, at, root.forward, 2f, root, root.position.y);
            Footprints.Leave(1, at + root.forward * 0.4f, root.forward, 2f, root, root.position.y);
            bool laid = fp.Count == 2 && fp.LeftOf(0) && !fp.LeftOf(1);
            float groundGap = laid ? Mathf.Abs(fp.PointOf(0).y - root.position.y) : 99f;
            bool onGround = groundGap < 0.5f;

            Footprints.Leave(0, at, root.forward, 0.05f, root, root.position.y);
            bool slowSkipped = fp.Count == 2;

            bool waterSkipped = true;
            var D = Morion.UiSkin.Look;
            if (D.Ponds != null && D.Ponds.Count > 0)
            {
                var c = D.Ponds[0].Center;
                Footprints.Leave(1, new Vector3(c.x, root.position.y, c.y), root.forward, 2f, root, root.position.y);
                waterSkipped = fp.Count == 2;
            }

            yield return null;
            bool drawn = fp.Drawn == 2;
            float dry = fp.AlphaOf(0);

            bool wetter = true; float wetA = -1f;
            var ws = WeatherSystem.Instance;
            if (ws != null && L.PrintWetAlpha > 0f)
            {
                var keep = ws.State;
                ws.ForceState(WeatherSystem.WeatherState.Rain);
                Footprints.Leave(0, at + root.forward * 0.8f, root.forward, 2f, root, root.position.y);
                wetA = fp.AlphaOf(fp.Count - 1);
                wetter = wetA > dry + 0.01f;
                ws.ForceState(keep);
            }

            fp.AgeForTest(L.PrintStay + L.PrintWetStay + L.PrintFade + 0.5f);
            yield return null; yield return null;
            bool faded = fp.Count == 0;

            bool ok = laid && onGround && slowSkipped && waterSkipped && drawn && wetter && faded;
            results.Add($"LOOK_PRINTS laid={laid} gap={groundGap:0.00} slow={slowSkipped} water={waterSkipped} drawn={drawn} a={dry:0.00}/wet={wetA:0.00} faded={faded} {(ok ? "PASS" : "FAIL")}");
            fp.ClearForTest();
        }
    }
}
