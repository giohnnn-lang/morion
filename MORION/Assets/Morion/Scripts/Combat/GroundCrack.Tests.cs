using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class GroundCrackTests
    {
        // GROUND_CRACK: rules (the cracks run out over the open time; the dark lines stay full, then fade to nothing
        // by the end of the life; the seam starts glowing and cools first). Live, on a slab of ground far off the map:
        // a blow above it splits it with the set number of cracks, laid on the slab, with a glowing seam; at the
        // first moment only the centre shows; a blow with no ground below is refused; no more than the set number
        // of crack sets stay at once; a set past its life is gone.
        [AddonSelfTest]
        static IEnumerator GroundCrackTest(List<string> results)
        {
            var L = UiSkin.Look;
            float life = GroundCrack.LifeOf(L);
            bool open = GroundCrack.OpenAt(L, 0f) <= 1e-4f && GroundCrack.OpenAt(L, L.CrackOpen + 0.01f) >= 0.999f;
            bool dark = Mathf.Abs(GroundCrack.DarkAt(L, L.CrackStay * 0.5f) - 1f) < 1e-4f && GroundCrack.DarkAt(L, life) <= 1e-3f;
            bool seam = GroundCrack.SeamAt(L, 0f) >= 0.999f && GroundCrack.SeamAt(L, L.CrackSeamFade + 0.01f) <= 1e-3f;
            bool rules = open && dark && seam;
            if (!L.CrackEnabled) { results.Add($"GROUND_CRACK open={open} dark={dark} seam={seam} off (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            var spot = new Vector3(310f, 64f, -310f);
            GameObject slab = null;
            var made = new List<GroundCrack>();
            bool split = false, laid = false, glows = false, centreFirst = false, refused = false, capped = false, gone = false;
            int cracks = 0;
            try
            {
                slab = new GameObject("CrackSlab");
                slab.transform.position = spot;
                var box = slab.AddComponent<BoxCollider>(); box.size = new Vector3(30f, 0.2f, 30f);
                Physics.SyncTransforms();
                var g = GroundCrack.Spawn(spot + Vector3.up * 1f, 2.5f, L.CrackUltSeam);
                if (g != null)
                {
                    made.Add(g);
                    cracks = g.Cracks;
                    split = g.Cracks == Mathf.Clamp(L.CrackBranches, 1, 24) && g.DarkVerts > 0;
                    laid = Mathf.Abs(g.transform.position.y - (spot.y + 0.1f)) < 0.06f;
                    glows = g.SeamParts == 1;
                    g.TickForTest(0f);
                    centreFirst = g.DarkAlphaNow >= 0.999f && GroundCrack.OpenAt(L, 0f) <= 1e-4f;
                }
                int r0 = GroundCrack.Refused;
                refused = GroundCrack.Spawn(spot + Vector3.up * 40f, 2f, L.CrackSlamSeam) == null && GroundCrack.Refused == r0 + 1;
                int max = Mathf.Max(1, L.CrackMax);
                for (int i = 0; i < max + 1; i++) { var x = GroundCrack.Spawn(spot + new Vector3(i * 2f, 1f, 3f), 1.5f, L.CrackSlamSeam); if (x != null) made.Add(x); }
                capped = GroundCrack.LiveCount <= max;
                if (GroundCrack.Last != null) GroundCrack.Last.AgeForTest = life + 0.1f;
            }
            finally
            {
                if (slab != null) Object.Destroy(slab);
            }
            var last = GroundCrack.Last;
            yield return null;
            yield return null;
            gone = last == null;
            foreach (var m in made) if (m != null) Object.Destroy(m.gameObject);
            bool ok = rules && split && laid && glows && centreFirst && refused && capped && gone;
            results.Add($"GROUND_CRACK open={open} dark={dark} seam={seam} split={split}({cracks}) laid={laid} glows={glows} centreFirst={centreFirst} refused={refused} capped={capped} gone={gone} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
