using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_CHESTCURIOUS self-test: rules (only a chest inside the radius counts; nearer creatures react sooner; the
    // look eases in and out and is 0 at both ends; the hops only in the first part). Live on a free creature: a chest
    // pretended open far off is ignored; one pretended open 2 m away makes it, after its short delay, rise on tiptoe
    // near the set lift, lean toward the chest and settle back by itself. No creature / time paused: reported, not judged.
    public static class ChestCuriousTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterChestCuriousTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = MonsterBounce.ChestCuriousIn(5f, 9f) && !MonsterBounce.ChestCuriousIn(12f, 9f)
                        && MonsterBounce.ChestCuriousDelay(2f, 14f, 0f) < MonsterBounce.ChestCuriousDelay(8f, 14f, 0f)
                        && Mathf.Abs(MonsterBounce.ChestCuriousDelay(7f, 14f, 1f) - 0.75f) < eps
                        && Mathf.Abs(MonsterBounce.ChestCuriousEnvelope(0f)) < eps && Mathf.Abs(MonsterBounce.ChestCuriousEnvelope(1f)) < eps
                        && Mathf.Abs(MonsterBounce.ChestCuriousEnvelope(0.5f) - 1f) < eps
                        && Mathf.Abs(MonsterBounce.ChestCuriousHops(0.9f, 1.6f, 3.2f, 0.5f)) < eps
                        && Mathf.Abs(MonsterBounce.ChestCuriousHops(0.5f / 3.2f, 1.6f, 3.2f, 0.5f) - 1f) < eps;

            MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var b = a.GetComponent<MonsterBounce>();
                    if (b == null || !b.isActiveAndEnabled || b.Profile == null || !b.Profile.ChestCuriousEnabled) continue;
                    if (b.Profile.ChestCuriousRadius < 3f || b.Profile.ChestCuriousSeconds < 0.4f) continue;
                    mb = b; break;
                }
            if (mb == null)
            {
                results.Add($"MMOTION_CHESTCURIOUS rule={rule} live=(not judged: no free creature or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = mb.Profile;
            bool farNo = false, reacted = false, over = false;
            float lift = 0f, toward = 0f;
            try
            {
                mb.ChestCuriousClearForTest();
                mb.ChestCuriousFreeForTest = true;
                int n0 = mb.ChestCuriosities;
                MonsterBounce.ChestCuriousRaiseForTest(mb.transform.position + Vector3.right * (P.ChestCuriousRadius + 5f));
                float r = Time.realtimeSinceStartup, g = Time.time;
                while (mb != null && Time.time - g < 0.6f && Time.realtimeSinceStartup - r < 5f) yield return null;
                if (mb == null) { results.Add($"MMOTION_CHESTCURIOUS rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                farNo = mb.ChestCuriosities == n0 && !mb.ChestCurious && !mb.ChestCuriousWaiting;

                Vector3 chest = mb.transform.position + Vector3.right * 2f;
                MonsterBounce.ChestCuriousRaiseForTest(chest);
                float dur = Mathf.Max(0.2f, P.ChestCuriousSeconds), wait = MonsterBounce.ChestCuriousDelay(2f, P.ChestCuriousRippleSpeed, 1f);
                r = Time.realtimeSinceStartup; g = Time.time;
                while (mb != null && Time.time - g < wait + dur + 0.6f && Time.realtimeSinceStartup - r < wait + dur + 6f)
                {
                    yield return null;
                    if (mb == null) break;
                    if (mb.ChestCurious) reacted = true;
                    lift = Mathf.Max(lift, mb.ChestCuriousLiftNow);
                    var lw = mb.ChestCuriousLeanWorld;
                    if (lw.magnitude > 0.5f)
                    {
                        Vector3 d = chest - mb.transform.position; d.y = 0f;
                        if (d.sqrMagnitude > 1e-6f) toward = Mathf.Max(toward, Vector3.Dot(lw.normalized, d.normalized));
                    }
                    if (reacted && !mb.ChestCurious) break;
                }
                if (mb == null) { results.Add($"MMOTION_CHESTCURIOUS rule={rule} live=(not judged: creature gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                reacted = reacted && mb.ChestCuriosities == n0 + 1;
                yield return null;
                if (mb != null) over = !mb.ChestCurious && Mathf.Abs(mb.ChestCuriousLiftNow) < eps;
            }
            finally { if (mb != null) mb.ChestCuriousClearForTest(); }
            bool live = farNo && reacted && over && (P.ChestCuriousLift <= 0.005f || lift > P.ChestCuriousLift * 0.9f)
                        && (P.ChestCuriousLeanDeg <= 1f || toward > 0.7f);
            bool ok = rule && live;
            results.Add($"MMOTION_CHESTCURIOUS rule={rule} farNo={farNo} reacted={reacted} lift={lift:F3} toward={toward:F2} over={over} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
