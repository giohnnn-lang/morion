using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class CombatFxTests
    {
        // LOOK_SLASH: the sword arc sweeps in from its leading edge (little of it lit on the first frame, all of it
        // once the reveal is over), the tail then eats it from behind, and it is gone after its life.
        // Uses a throw-away owner so no real swing is involved.
        [AddonSelfTest]
        static IEnumerator SlashTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.SlashSweepEnabled) { results.Add("LOOK_SLASH sweep off in profile PASS"); yield break; }
            var owner = new GameObject("SlashTestOwner").transform;
            owner.position = new Vector3(0f, -50f, 0f);
            var fx = CombatFx.Slash(owner, 0);
            int total = 33 * 2;   // two lit rows (colour + edge) of 33 vertices each
            bool sweeping = fx != null && fx.Sweeping;
            float life = fx != null ? fx.Life : 0f;
            float reveal = Mathf.Clamp(L.SlashReveal, 0.01f, life * 0.8f);
            // deterministic samples along its life (frame times in a headless run vary a lot)
            int litFirst = sweeping ? fx.SampleForTest(reveal * 0.15f) : -1;
            float headFirst = sweeping ? fx.Head : -1f;
            int litFull = sweeping ? fx.SampleForTest(reveal + 0.005f) : -1;
            float headFull = sweeping ? fx.Head : -1f;
            int litLate = sweeping ? fx.SampleForTest(life * 0.92f) : -1;
            float tailLate = sweeping ? fx.TailCut : -1f;

            float t0 = Time.realtimeSinceStartup;
            bool gone = false;
            while (Time.realtimeSinceStartup - t0 < life + 0.6f)
            {
                yield return null;
                if (fx == null) { gone = true; break; }
            }
            if (fx != null) Object.Destroy(fx.gameObject);
            Object.Destroy(owner.gameObject);

            bool startsSmall = litFirst >= 0 && litFirst < total / 3 && headFirst < 0.5f;
            bool fills = headFull > 0.99f && litFull > total / 2;
            bool eaten = tailLate > 0.5f && litLate < litFull;
            bool ok = sweeping && startsSmall && fills && eaten && gone;
            results.Add($"LOOK_SLASH sweeping={sweeping} first={litFirst}/{total}(head {headFirst:0.00}) full={litFull}(head {headFull:0.00}) late={litLate}(tail {tailLate:0.00}) gone={gone} life={life:0.00}s {(ok ? "PASS" : "FAIL")}");
        }
    }
}
