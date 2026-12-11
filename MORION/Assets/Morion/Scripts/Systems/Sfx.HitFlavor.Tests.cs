using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    public static class SfxHitFlavorTests
    {
        // SFX_HITFLAVOR: the squish clip synthesizes short and non-silent; a hit on a species on the profile's
        // squish list (slime) plays the usual hit plus a squish layer, a fox hit plays no squish, the heroine's
        // own hurt (no species) plays none, and the list match is exact (no "slime" inside "slimey_bat").
        [AddonSelfTest]
        static IEnumerator HitFlavorTest(List<string> results)
        {
            Sfx.EnsureClips();
            var why = new List<string>();
            if (!(Sfx.Peak("squish") > 0.05f && Sfx.Length("squish") > 0.02f && Sfx.Length("squish") <= 0.16f)) why.Add("clip");
            var P = Sfx.Profile;
            bool listed = Sfx.IsSquishy("slime");
            if (P.HitSquishMix > 0f && P.HitSquishSpecies.Contains("slime"))
            {
                if (!listed) why.Add("slime not squishy");
                int h0 = Sfx.PlayCount("hit"), q0 = Sfx.PlayCount("squish");
                Sfx.PlayHit(false, false, "slime");
                if (Sfx.PlayCount("hit") != h0 + 1 || Sfx.PlayCount("squish") != q0 + 1) why.Add("slime hit");
                q0 = Sfx.PlayCount("squish");
                Sfx.PlayHit(false, false, "fox");
                Sfx.PlayHit(false, false, null);
                if (Sfx.PlayCount("squish") != q0) why.Add("fox/hurt squished");
            }
            if (Sfx.IsSquishy("slimey_bat")) why.Add("partial match");
            yield return null;
            bool ok = why.Count == 0;
            results.Add($"SFX_HITFLAVOR {(ok ? "squish on " + P.HitSquishSpecies : string.Join(",", why))} mix={P.HitSquishMix:0.00} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
