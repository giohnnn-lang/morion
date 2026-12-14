using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_HICCUPPERK self-test: rules (the delay grows with distance and stops at its cap; the hop rises and falls
    // inside its share and is 0 after; the tilt is 0 at both ends and full mid-way; the side leans the top toward
    // her). Heard: a hiccup next to a free creature starts a perk, one beyond its radius does not. Live: a hiccup on
    // its right tilts it right (negative roll) near the set amount with a hop near the set height, one on its left
    // tilts it the other way, and each is over by its delay plus length. No free creature / time paused: that part
    // is reported, not judged.
    public static class HiccupPerkTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterHiccupPerkTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = Mathf.Abs(MonsterBounce.HiccupPerkDelay(0f, 8f, 0.6f)) < eps
                        && Mathf.Abs(MonsterBounce.HiccupPerkDelay(4f, 8f, 0.6f) - 0.5f) < eps
                        && Mathf.Abs(MonsterBounce.HiccupPerkDelay(20f, 8f, 0.6f) - 0.6f) < eps
                        && MonsterBounce.HiccupPerkHop(0f, 0.35f) < eps
                        && MonsterBounce.HiccupPerkHop(0.4f, 0.35f) < eps
                        && Mathf.Abs(MonsterBounce.HiccupPerkHop(0.175f, 0.35f) - 1f) < eps
                        && MonsterBounce.HiccupPerkTilt(0f) < eps && MonsterBounce.HiccupPerkTilt(1f) < eps
                        && Mathf.Abs(MonsterBounce.HiccupPerkTilt(0.45f) - 1f) < eps
                        && MonsterBounce.HiccupPerkTilt(0.1f) > 0f && MonsterBounce.HiccupPerkTilt(0.1f) < 1f
                        && MonsterBounce.HiccupPerkTilt(0.9f) > 0f && MonsterBounce.HiccupPerkTilt(0.9f) < 1f
                        && MonsterBounce.HiccupPerkSide(1f) < 0f && MonsterBounce.HiccupPerkSide(-1f) > 0f;

            MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var b = a.GetComponent<MonsterBounce>();
                    if (b == null || !b.isActiveAndEnabled || b.Profile == null || !b.Profile.HiccupPerkEnabled) continue;
                    if (b.Profile.HiccupPerkRadius < 2.5f || b.Profile.HiccupPerkSeconds < 0.3f) continue;
                    if (b.HiccupPerkBarredForTest) continue;
                    mb = b; break;
                }
            if (mb == null)
            {
                results.Add($"MMOTION_HICCUPPERK rule={rule} heard/live=(not judged: no free creature or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            var P = mb.Profile;
            bool heard = false, far = false, gone = false;
            float[] hopMax = new float[2], tiltHi = new float[2], tiltLo = new float[2];
            bool[] over = new bool[2];
            try
            {
                mb.HiccupPerkClearForTest();
                mb.HiccupPerkFreeForTest = true;
                Vector3 c = mb.transform.position, r = mb.transform.right; r.y = 0f;
                if (r.sqrMagnitude < 0.01f) r = Vector3.right;
                r.Normalize();
                int p0 = mb.HiccupPerks;
                MonsterBounce.HiccupHeardForTest(c + Vector3.up * 1.4f + r * 1.5f);
                heard = mb.HiccupPerks == p0 + 1 && mb.HiccupPerking;
                mb.HiccupPerkClearForTest();
                mb.HiccupPerkFreeForTest = true;
                far = !mb.HiccupPerk(c + r * (P.HiccupPerkRadius + 3f)) && !mb.HiccupPerking;

                for (int k = 0; k < 2 && mb != null; k++)
                {
                    mb.HiccupPerkClearForTest();
                    mb.HiccupPerkFreeForTest = true;
                    float side = k == 0 ? 1f : -1f;
                    mb.HiccupPerk(mb.transform.position + r * (2f * side));
                    float wait = MonsterBounce.HiccupPerkDelay(2f, P.HiccupPerkPace, P.HiccupPerkMaxWait);
                    float len = Mathf.Max(0.1f, P.HiccupPerkSeconds) + wait;
                    float g = Time.time, rt = Time.realtimeSinceStartup;
                    while (mb != null && mb.HiccupPerking && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - rt < len + 5f)
                    {
                        yield return null;
                        if (mb == null) break;
                        hopMax[k] = Mathf.Max(hopMax[k], mb.HiccupPerkHopNow);
                        tiltHi[k] = Mathf.Max(tiltHi[k], mb.HiccupPerkTiltNow); tiltLo[k] = Mathf.Min(tiltLo[k], mb.HiccupPerkTiltNow);
                    }
                    over[k] = mb != null && !mb.HiccupPerking && Time.time - g <= len + 0.2f;
                }
                gone = mb == null;
            }
            finally { if (mb != null) mb.HiccupPerkClearForTest(); }
            if (gone) { results.Add($"MMOTION_HICCUPPERK rule={rule} heard={heard} far={far} live=(creature gone mid-test, not judged) {(rule && heard && far ? "PASS" : "FAIL")}"); yield break; }

            float td = P.HiccupPerkTiltDeg, hh = P.HiccupPerkHop;
            // on its right: leans one way only (negative roll); on its left: the other way only
            bool lean = td <= 0.5f || (tiltLo[0] < -td * 0.8f && tiltLo[0] >= -td - eps && tiltHi[0] < eps
                                      && tiltHi[1] > td * 0.8f && tiltHi[1] <= td + eps && tiltLo[1] > -eps);
            // the hop's top can fall between frames: judge it loosely
            bool hop = hh <= 0.01f || (hopMax[0] > hh * 0.6f && hopMax[0] <= hh + eps && hopMax[1] > hh * 0.6f && hopMax[1] <= hh + eps);
            bool ok = rule && heard && far && lean && hop && over[0] && over[1];
            results.Add($"MMOTION_HICCUPPERK rule={rule} heard={heard} far={far} lean={lean}({tiltLo[0]:0.0},{tiltHi[1]:0.0}) "
                        + $"hop={hop}({hopMax[0]:0.00},{hopMax[1]:0.00}) over={over[0]}/{over[1]} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
