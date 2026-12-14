using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_GRAZE self-test: rules (a spot counts only on the grass ground, clear of the path and the water; the
    // envelope is 0 at both ends and full mid-bout; the bites fall one after another inside the bout, peak at 1 and
    // are 0 between them and outside). Live: a creature made to graze dips its face to about the set depth plus a
    // bite, takes each bite once (a short stall may skip one), throws grass bits when the sparks exist, and is done
    // by its length. No idle creature / time paused: the live part is reported, not judged.
    public static class GrazeTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterGrazeTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = MonsterBounce.GrazeSpot(true, 2f, 0.3f, false)
                && !MonsterBounce.GrazeSpot(false, 2f, 0.3f, false)
                && !MonsterBounce.GrazeSpot(true, 0.1f, 0.3f, false)
                && !MonsterBounce.GrazeSpot(true, 2f, 0.3f, true);
            rule &= Mathf.Abs(MonsterBounce.GrazeEnvelope(0f)) < eps && Mathf.Abs(MonsterBounce.GrazeEnvelope(1f)) < eps
                    && Mathf.Abs(MonsterBounce.GrazeEnvelope(0.5f) - 1f) < eps
                    && MonsterBounce.GrazeEnvelope(0.05f) > 0f && MonsterBounce.GrazeEnvelope(0.05f) < 1f;
            float len = 2.2f; int n = 3; float hz = 3.5f;
            int seen = 0, last = -1; float hi = 0f; bool order = true;
            for (int i = 0; i <= 2200; i++)
            {
                float t = i * 0.001f;
                float b = MonsterBounce.GrazeBite(t, len, n, hz, out int k);
                hi = Mathf.Max(hi, b);
                if (k >= 0 && k != last) { order &= k == last + 1; last = k; seen++; }
                if (k < 0) order &= b == 0f;
            }
            rule &= seen == n && order && hi > 0.99f && hi <= 1f + eps
                    && MonsterBounce.GrazeBite(0.05f, len, n, hz, out int k0) == 0f && k0 == -1
                    && MonsterBounce.GrazeBite(len - 0.05f, len, n, hz, out _) == 0f;

            MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var b = a.GetComponent<MonsterBounce>();
                    if (b == null || b.Profile == null || !b.Profile.GrazeEnabled || b.Profile.GrazeSeconds < 0.6f || b.Profile.GrazeDipDeg < 3f) continue;
                    if (b.ScratchBarredForTest) continue;
                    mb = b; break;
                }
            if (mb == null)
            {
                results.Add($"MMOTION_GRAZE rule={rule} live=(not judged: no idle creature or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            var P = mb.Profile;
            float dur = Mathf.Max(0.3f, P.GrazeSeconds);
            float peak = 0f; bool over = false, gone = false, ground = false; int bites = 0, bits = 0;
            bool sparks = HitFeedback.Instance != null && HitFeedback.Instance.Sparks != null;
            try
            {
                ground = mb.GrazeGroundForTest();
                mb.GrazeClearForTest();
                mb.GrazeStillForTest = true;
                int b0 = mb.GrazeBites, p0 = mb.GrazeBits;
                mb.GrazeForTest();
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (mb != null && mb.Grazing && Time.time - g < dur + 0.5f && Time.realtimeSinceStartup - r < dur + 5f)
                {
                    yield return null;
                    if (mb == null) break;
                    peak = Mathf.Max(peak, mb.GrazeDipNow);
                }
                if (mb != null)
                {
                    over = !mb.Grazing && Time.time - g <= dur + 0.2f;
                    bites = mb.GrazeBites - b0; bits = mb.GrazeBits - p0;
                }
                gone = mb == null;
            }
            finally { if (mb != null) mb.GrazeClearForTest(); }
            if (gone) { results.Add($"MMOTION_GRAZE rule={rule} live=(creature gone mid-test, not judged) {(rule ? "PASS" : "FAIL")}"); yield break; }

            float top = P.GrazeDipDeg + P.GrazeBiteDeg;
            bool dip = peak > P.GrazeDipDeg * 0.8f && peak <= top + eps;
            int want = Mathf.Max(1, P.GrazeBites);
            bool bit = bites >= want - 1 && bites <= want;
            bool thrown = !sparks || P.GrazeBitCount.y <= 0 || bits > 0;
            bool ok = rule && dip && bit && thrown && over;
            results.Add($"MMOTION_GRAZE rule={rule} dip={dip}({peak:0.0}/{top:0.0}) bites={bit}({bites}/{want}) bits={thrown}({bits}) over={over} meadowHere={ground} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
