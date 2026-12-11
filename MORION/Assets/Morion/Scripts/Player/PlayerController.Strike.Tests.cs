using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class PlayerStrikeTests
    {
        // HMOTION_STRIKE: the strike numbers come from the profile and keep the old values by default (reach 1.4,
        // radius 1.6 / finisher 1.9, knockback 7.5 / finisher 11); the finisher is wider and harder than swings
        // 1 and 2, and the hit area still covers the spot right in front of her.
        [AddonSelfTest]
        static IEnumerator StrikeTest(List<string> results)
        {
            yield return null;
            var why = new List<string>();
            var D = ScriptableObject.CreateInstance<Data.HeroineMotionProfile>();
            PlayerController.StrikeShape(D, 0, out float r0, out float rad0, out float k0);
            PlayerController.StrikeShape(D, 1, out float r1, out float rad1, out float k1);
            PlayerController.StrikeShape(D, 2, out float r2, out float rad2, out float k2);
            if (Mathf.Abs(r0 - 1.4f) > 1e-4f || Mathf.Abs(rad0 - 1.6f) > 1e-4f || Mathf.Abs(rad2 - 1.9f) > 1e-4f
                || Mathf.Abs(k0 - 7.5f) > 1e-4f || Mathf.Abs(k2 - 11f) > 1e-4f) why.Add("defaults moved");
            if (rad1 != rad0 || k1 != k0) why.Add("swing 2 differs from swing 1");
            Object.Destroy(D);

            var P = Data.HeroineMotionProfile.LoadOrDefault();
            PlayerController.StrikeShape(P, 0, out float reach, out float radius, out float knock);
            PlayerController.StrikeShape(P, 2, out _, out float finRadius, out float finKnock);
            if (finRadius < radius || finKnock < knock) why.Add("finisher weaker");
            if (reach - radius > 0.3f) why.Add("misses right in front");
            bool ok = why.Count == 0;
            results.Add($"HMOTION_STRIKE reach={reach:0.00} radius={radius:0.00}/{finRadius:0.00} knock={knock:0.0}/{finKnock:0.0} {(ok ? "PASS" : string.Join(",", why) + " FAIL")}");
        }
    }
}
