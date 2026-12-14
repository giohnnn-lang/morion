using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class AngerMarkTests
    {
        // FX_ANGERMARK: the mark pops in with an overshoot, throbs, and shrinks as it fades; each stroke curls round
        // its corner facing the middle, thinner at the ends; only new whiffs/rages count; the same creature waits out
        // the cooldown; a shown mark sits beside the top of its body on the side away from a sweat drop, a rage mark
        // is bigger, and it goes away by itself; the list it watches holds the enabled creatures.
        [AddonSelfTest]
        static IEnumerator AngerMarkTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 1e-3f;
            float life = 1.3f, pop = 0.14f, fade = 0.25f, hz = 3.2f, throb = 0.16f;

            AngerMark.AngerPose(0f, life, pop, fade, hz, throb, out float s0, out float a0);
            AngerMark.AngerPose(pop, life, pop, fade, hz, throb, out float s1, out _);
            float peakPop = 0f, peakThrob = 0f;
            for (int i = 1; i < 20; i++) { AngerMark.AngerPose(pop * i / 20f, life, pop, fade, hz, throb, out float sp, out _); peakPop = Mathf.Max(peakPop, sp); }
            for (int i = 0; i < 40; i++) { AngerMark.AngerPose(pop + 0.6f * i / 40f, life, pop, fade, hz, throb, out float sp, out _); peakThrob = Mathf.Max(peakThrob, sp); }
            AngerMark.AngerPose(life - 0.02f, life, pop, fade, hz, throb, out float sEnd, out float aEnd);
            AngerMark.AngerPose(life + 0.1f, life, pop, fade, hz, throb, out float sGone, out float aGone);
            bool pose = s0 < eps && a0 > 0.999f && Mathf.Abs(s1 - 1f) < eps && peakPop > 1.05f
                && peakThrob > 1f + throb * 0.85f && sEnd < 0.7f && aEnd < 0.15f && sGone < eps && aGone < eps;

            AngerMark.AngerStrokeLine(new Vector2(0.3f, 0.3f), 0.26f, 80f, 11, out var mid, out var ws);
            bool stroke = mid.Length == 11 && ws.Length == 11;
            for (int i = 0; i < mid.Length && stroke; i++) stroke = Mathf.Abs((mid[i] - new Vector2(0.3f, 0.3f)).magnitude - 0.26f) < eps;
            stroke = stroke && mid[5].magnitude < new Vector2(0.3f, 0.3f).magnitude - 0.2f
                && Mathf.Abs(ws[0] - 0.55f) < eps && Mathf.Abs(ws[10] - 0.55f) < eps && Mathf.Abs(ws[5] - 1f) < eps;

            bool count = AngerMark.AngerNew(2, 3) && !AngerMark.AngerNew(3, 3) && !AngerMark.AngerNew(4, 3);
            bool ready = AngerMark.AngerReady(3f, -1f, 1.6f) && !AngerMark.AngerReady(3f, 2f, 1.6f) && AngerMark.AngerReady(3f, 1.2f, 1.6f);

            int enabled = 0;
            foreach (var m in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None)) if (m.isActiveAndEnabled) enabled++;
            bool watch = MonsterAI.LiveForFx.Count == enabled;

            bool rules = pose && stroke && count && ready && watch;
            string rtxt = $"pose={pose} stroke={stroke} count={count} ready={ready} watch={watch}({MonsterAI.LiveForFx.Count}/{enabled})";
            if (!L.AngerEnabled) { results.Add($"FX_ANGERMARK off in profile {rtxt} {(rules ? "PASS" : "FAIL")}"); yield break; }

            if (AngerMark.Instance == null) new GameObject("AngerMark").AddComponent<AngerMark>();
            yield return null;
            var fx = AngerMark.Instance;
            if (fx == null) { results.Add($"FX_ANGERMARK no effect {rtxt} FAIL"); yield break; }

            var a = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            a.name = "AngerTestA"; b.name = "AngerTestB";
            a.transform.position = new Vector3(520f, 0f, 500f);
            b.transform.position = new Vector3(526f, 0f, 500f);
            Object.Destroy(a.GetComponent<Collider>()); Object.Destroy(b.GetComponent<Collider>());
            bool show = false, place = false, big = false, gone = false;
            string ltxt = "";
            try
            {
                fx.ClearForTest();
                bool first = fx.Show(a.transform, 1f);
                bool again = fx.Show(a.transform, 1f);
                show = first && !again && fx.Out == 1;
                float small = fx.SizeForTest(0);
                fx.Show(b.transform, 1.8f);
                big = fx.Out == 2 && fx.SizeForTest(1) > small * 1.7f;
                yield return new WaitForSeconds(0.3f);
                var cam = UnityEngine.Camera.main;
                Vector3 right = cam != null ? cam.transform.right : Vector3.right;
                if (fx.ActiveMarkForTest(out var at, out float sc))
                {
                    var off = at - a.transform.position;
                    place = Vector3.Dot(off, right) < -0.1f && at.y > 0.2f && at.y < 0.8f && sc > 0.05f;
                    ltxt = $"side={Vector3.Dot(off, right):F2} y={at.y:F2} scale={sc:F2}";
                }
                yield return new WaitForSeconds(Mathf.Max(0.2f, L.AngerSeconds) + 0.2f);
                gone = fx.Out == 0;
            }
            finally
            {
                fx.ClearForTest();
                Object.Destroy(a); Object.Destroy(b);
            }

            bool ok = rules && show && place && big && gone;
            results.Add($"FX_ANGERMARK {rtxt} show={show} place={place} big={big} gone={gone} {ltxt} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
