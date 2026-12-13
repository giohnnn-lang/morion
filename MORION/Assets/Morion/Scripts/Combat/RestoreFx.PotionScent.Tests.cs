using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    // FX_POTIONSCENT self-test: rule (wisp directions are flat, unit length and evenly spaced round her). A red potion's
    // scent sends out every wisp in the red colour and is counted; a blue one in the blue colour; with the look off
    // nothing is sent. Runs on a stand-in far from play. No spark particles: the emission part is reported, not judged.
    public static class PotionScentTests
    {
        [AddonSelfTest]
        static IEnumerator PotionScentTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            bool rule = true;
            for (int i = 0; i < 8; i++)
            {
                var d = RestoreFx.PotionScentDir(i, 8, 0f);
                var e = RestoreFx.PotionScentDir((i + 1) % 8, 8, 0f);
                rule &= Mathf.Abs(d.y) < 1e-6f && Mathf.Abs(d.magnitude - 1f) < 1e-4f && Mathf.Abs(Vector3.Angle(d, e) - 45f) < 0.05f;
            }
            rule &= Vector3.Distance(RestoreFx.PotionScentDir(0, 4, 90f), Vector3.forward) < 1e-4f;

            if (RestoreFx.Instance == null) new GameObject("RestoreFx").AddComponent<RestoreFx>();
            yield return null;
            var fx = RestoreFx.Instance;
            if (fx == null) { results.Add($"FX_POTIONSCENT rule={rule} fx=(none) {(rule ? "PASS" : "FAIL")}"); yield break; }

            var stand = new GameObject("PotionScentStandIn");
            stand.transform.position = new Vector3(-930f, -480f, 930f);
            bool was = L.PotionScentEnabled;
            bool red = false, blue = false, off = false, counted = false;
            bool sparks = HitFeedback.Instance != null && HitFeedback.Instance.Sparks != null;
            int want = Mathf.Max(0, L.PotionScentWisps);
            try
            {
                L.PotionScentEnabled = true;
                int s0 = fx.Scents;
                fx.Scent(stand.transform, true);
                red = fx.LastScentColor == L.PotionScentRed && (!sparks || fx.LastScentWisps == want);
                fx.Scent(stand.transform, false);
                blue = fx.LastScentColor == L.PotionScentBlue && (!sparks || fx.LastScentWisps == want);
                counted = fx.Scents == s0 + 2;
                L.PotionScentEnabled = false;
                fx.Scent(stand.transform, true);
                off = fx.LastScentWisps == 0 && fx.Scents == s0 + 2;
            }
            finally
            {
                L.PotionScentEnabled = was;
                Object.Destroy(stand);
            }
            yield return null;
            bool ok = rule && red && blue && counted && off;
            results.Add($"FX_POTIONSCENT rule={rule} red={red} blue={blue} counted={counted} off={off} wisps={(sparks ? want.ToString() : "(no sparks, not judged)")} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
