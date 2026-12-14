using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class DawnSproutsTests
    {
        // FX_DAWNSPROUTS: rules (the count in a ring is density x its area, leaving out the disc round her; spots fill
        // the ring evenly by area from its inner to its outer edge; a flower waits, grows with an overshoot, stands,
        // then droops, shrinks and fades to nothing). Look: the stem and the head are built, the head about as wide as
        // set. Live on a stand-in ground far from the play area: a pretend bloom wave out to 6 m leaves about the
        // right number of flowers, all in the ring, drawn as one mesh once grown; a gather phase in between starts the
        // next wave afresh; aged past their life they are all gone and the mesh is hidden.
        [AddonSelfTest]
        static IEnumerator DawnSproutsTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 1e-3f;

            bool count = Mathf.Abs(DawnSprouts.SproutCount(0f, 6f, 1.2f, 0.3f) - 0.3f * Mathf.PI * (36f - 1.44f)) < 0.01f
                         && DawnSprouts.SproutCount(0f, 1f, 1.2f, 0.3f) < eps
                         && Mathf.Abs(DawnSprouts.SproutCount(2f, 3f, 1.2f, 1f) - Mathf.PI * 5f) < 0.01f
                         && DawnSprouts.SproutCount(3f, 2f, 1.2f, 1f) < eps;
            bool radius = Mathf.Abs(DawnSprouts.SproutRadius(0f, 0f, 6f, 1.2f) - 1.2f) < eps
                          && Mathf.Abs(DawnSprouts.SproutRadius(1f, 0f, 6f, 1.2f) - 6f) < eps
                          && Mathf.Abs(DawnSprouts.SproutRadius(0.5f, 0f, 6f, 1.2f) - Mathf.Sqrt((1.44f + 36f) * 0.5f)) < eps;
            float d = 0.2f, g = 0.35f, life = 6f, w = 1.4f;
            DawnSprouts.SproutPose(0.1f, d, g, life, w, out float s0, out _, out float a0);
            float peak = 0f;
            for (int i = 1; i < 30; i++) { DawnSprouts.SproutPose(d + g * i / 30f, d, g, life, w, out float sp, out _, out _); peak = Mathf.Max(peak, sp); }
            DawnSprouts.SproutPose(d + 3f, d, g, life, w, out float s2, out float dr2, out float a2);
            DawnSprouts.SproutPose(d + life + w * 0.5f, d, g, life, w, out float s3, out float dr3, out float a3);
            DawnSprouts.SproutPose(d + life + w + 0.01f, d, g, life, w, out float s4, out _, out float a4);
            bool pose = s0 < eps && a0 < eps && peak > 1.02f
                        && Mathf.Abs(s2 - 1f) < eps && dr2 < eps && Mathf.Abs(a2 - 1f) < eps
                        && dr3 > 0.5f && s3 < 1f && s3 > 0.5f && Mathf.Abs(a3 - 0.75f) < eps
                        && s4 < eps && a4 < eps;
            float reach = DawnSprouts.HeadReachForTest;
            float wantReach = Mathf.Clamp(L.SproutHeadShare, 0.3f, 1.5f) * 0.5f;
            bool look = DawnSprouts.StemVertsForTest > 8 && DawnSprouts.HeadVertsForTest > 50
                        && reach > wantReach * 0.75f && reach < wantReach * 1.1f;

            bool rules = count && radius && pose && look;
            string rtxt = $"count={count} radius={radius} pose={pose} look={look}(reach={reach:F2}/{wantReach:F2})";
            if (!L.SproutsEnabled) { results.Add($"FX_DAWNSPROUTS off in profile {rtxt} {(rules ? "PASS" : "FAIL")}"); yield break; }

            if (DawnSprouts.Instance == null) new GameObject("DawnSprouts").AddComponent<DawnSprouts>();
            yield return null;
            var fx = DawnSprouts.Instance;
            if (fx == null) { results.Add($"FX_DAWNSPROUTS no effect {rtxt} FAIL"); yield break; }

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "SproutTestGround";
            var c = new Vector3(600f, -40f, 600f);
            ground.transform.position = c; ground.transform.localScale = new Vector3(3f, 1f, 3f);   // 30 m square
            Physics.SyncTransforms();
            bool wave = false, inRing = false, drawn = false, afresh = false, gone = false;
            string ltxt = "";
            try
            {
                fx.ClearForTest();
                int n0 = fx.Sprouted;
                fx.StepForTest(UltimateStrike.Phase.Bloom, c, 0f);
                fx.StepForTest(UltimateStrike.Phase.Bloom, c, 3f);
                fx.StepForTest(UltimateStrike.Phase.Bloom, c, 6f);
                int made = fx.Sprouted - n0;
                float want = Mathf.Min(DawnSprouts.SproutCount(0f, 6f, L.SproutMinRadius, L.SproutDensity), Mathf.Max(0, L.SproutMax));
                wave = made >= Mathf.FloorToInt(want) - 1 && made <= Mathf.CeilToInt(want) && fx.Out == made && made > 0;
                inRing = fx.AllWithinForTest(c, Mathf.Max(0f, L.SproutMinRadius), 6f);
                fx.AgeForTest(Mathf.Max(0f, L.SproutDelayMax) + Mathf.Max(0.01f, L.SproutGrow) + 0.05f);
                drawn = fx.VertsNow > 0;
                ltxt = $"made={made}/{want:F1} verts={fx.VertsNow}";
                // a gather in between: the next wave starts from the middle again
                int n1 = fx.Sprouted;
                fx.StepForTest(UltimateStrike.Phase.Gather, c, 0f);
                fx.StepForTest(UltimateStrike.Phase.Bloom, c, 0f);
                fx.StepForTest(UltimateStrike.Phase.Bloom, c, 3f);
                afresh = fx.Sprouted > n1 || fx.Out >= Mathf.Max(0, L.SproutMax);
                fx.AgeForTest(Mathf.Max(0f, L.SproutDelayMax) + Mathf.Max(0.1f, L.SproutLife) * (1f + Mathf.Clamp01(L.SproutLifeSpread)) + Mathf.Max(0.01f, L.SproutWilt) + 0.1f);
                fx.AgeForTest(0.01f);
                gone = fx.Out == 0 && fx.VertsNow == 0;
                yield return null;
            }
            finally
            {
                fx.ClearForTest();
                Object.Destroy(ground);
            }

            bool ok = rules && wave && inRing && drawn && afresh && gone;
            results.Add($"FX_DAWNSPROUTS {rtxt} wave={wave} inRing={inRing} drawn={drawn} afresh={afresh} gone={gone} {ltxt} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
