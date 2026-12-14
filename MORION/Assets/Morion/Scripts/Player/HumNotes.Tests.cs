using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class HumNotesTests
    {
        // FX_HUMNOTES: rules (a note every set number of taps; every few notes a beamed pair; sides take turns; a note
        // pops in with an overshoot, rises and drifts outward, rocks and fades at the end). Look: a single note is
        // about one unit tall and narrower than a pair, with outline, fill and shine colours in it. Live on a stand-in
        // body: a shown note sits above it, two notes go out on opposite sides, and they go away by themselves. On the
        // heroine, made to tap her toe: notes come out while she taps (no heroine / tap off / time paused: reported,
        // not judged).
        [AddonSelfTest]
        static IEnumerator HumNotesTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 1e-3f;

            bool due = HumNotes.HumDue(4, 2, 2) && !HumNotes.HumDue(3, 2, 2) && !HumNotes.HumDue(9, 0, 0) && HumNotes.HumDue(5, 2, 2);
            bool beam = !HumNotes.HumBeamed(0, 3) && !HumNotes.HumBeamed(1, 3) && HumNotes.HumBeamed(2, 3) && HumNotes.HumBeamed(5, 3)
                        && !HumNotes.HumBeamed(2, 0);
            bool side = HumNotes.HumSideOf(0, true) > 0f && HumNotes.HumSideOf(1, true) < 0f && HumNotes.HumSideOf(1, false) > 0f;

            float life = 1.6f, pop = 0.18f, fade = 0.45f, rise = 0.42f, drift = 0.16f;
            HumNotes.HumPose(0f, life, pop, fade, rise, drift, 0.04f, 1.3f, 0f, out float s0, out float u0, out float x0, out _, out float a0);
            HumNotes.HumPose(pop, life, pop, fade, rise, drift, 0.04f, 1.3f, 0f, out float s1, out _, out _, out _, out _);
            float peak = 0f;
            for (int i = 1; i < 20; i++) { HumNotes.HumPose(pop * i / 20f, life, pop, fade, rise, drift, 0.04f, 1.3f, 0f, out float sp, out _, out _, out _, out _); peak = Mathf.Max(peak, sp); }
            HumNotes.HumPose(0.7f, life, pop, fade, rise, drift, 0f, 1.3f, 0f, out _, out float uMid, out float xMid, out _, out float aMid);
            HumNotes.HumPose(life - 0.01f, life, pop, fade, rise, drift, 0f, 1.3f, 0f, out _, out float uEnd, out float xEnd, out _, out float aEnd);
            HumNotes.HumPose(life + 0.1f, life, pop, fade, rise, drift, 0f, 1.3f, 0f, out float sGone, out _, out _, out _, out float aGone);
            bool pose = s0 < eps && Mathf.Abs(s1 - 1f) < eps && peak > 1.02f && u0 < eps && Mathf.Abs(x0) < eps && a0 > 0.999f
                        && uMid > eps && uMid < uEnd && Mathf.Abs(uEnd - rise) < 0.01f
                        && xMid > eps && xMid < xEnd && Mathf.Abs(xEnd - drift) < 0.01f
                        && aMid > 0.999f && aEnd < 0.1f && sGone < eps && aGone < eps;

            // look
            var fill = new Color(1f, 0.6f, 0.7f, 1f); var rim = new Color(0.3f, 0.2f, 0.25f, 1f); var shine = Color.white;
            var one = HumNotes.BuildNote(false, fill, rim, shine, 0.045f);
            var two = HumNotes.BuildNote(true, fill, rim, shine, 0.045f);
            bool look = false; string looktxt;
            try
            {
                var b1 = one.bounds; var b2 = two.bounds;
                bool hasFill = false, hasRim = false, hasShine = false;
                foreach (var col in one.colors)
                {
                    hasFill |= Mathf.Abs(col.g - fill.g) < eps && Mathf.Abs(col.r - fill.r) < eps;
                    hasRim |= Mathf.Abs(col.g - rim.g) < eps && Mathf.Abs(col.r - rim.r) < eps;
                    hasShine |= col.g > 0.99f && col.b > 0.99f;
                }
                look = b1.size.y > 0.9f && b1.size.y < 1.35f && b2.size.x > b1.size.x + 0.2f
                       && Mathf.Abs(b1.center.x) < 0.25f && Mathf.Abs(b1.center.y) < 0.25f
                       && one.triangles.Length % 6 == 0 && hasFill && hasRim && hasShine;
                looktxt = $"one={b1.size.x:F2}x{b1.size.y:F2} pair={b2.size.x:F2} fill={hasFill} rim={hasRim} shine={hasShine}";
            }
            finally { Object.Destroy(one); Object.Destroy(two); }

            bool rules = due && beam && side && pose && look;
            string rtxt = $"due={due} beam={beam} side={side} pose={pose} look={look}({looktxt})";
            if (!L.HumEnabled) { results.Add($"FX_HUMNOTES off in profile {rtxt} {(rules ? "PASS" : "FAIL")}"); yield break; }

            if (HumNotes.Instance == null) new GameObject("HumNotes").AddComponent<HumNotes>();
            yield return null;
            var fx = HumNotes.Instance;
            if (fx == null) { results.Add($"FX_HUMNOTES no effect {rtxt} FAIL"); yield break; }

            var a = GameObject.CreatePrimitive(PrimitiveType.Cube);
            a.name = "HumTestA";
            a.transform.position = new Vector3(520f, 0f, 500f); a.transform.localScale = new Vector3(0.6f, 1.4f, 0.6f);
            Object.Destroy(a.GetComponent<Collider>());
            bool show = false, place = false, sides = false, gone = false, live = true;
            string ltxt = "", htxt = "heroine not judged";
            HeroineMotion m = null;
            try
            {
                fx.WatchOffForTest = true;
                fx.ClearForTest(); fx.ResetCountForTest();
                show = fx.Show(a.transform) && fx.Out == 1;
                sides = !L.HumAlternate || (fx.Show(a.transform) && fx.DirForTest(0) * fx.DirForTest(1) < 0f);
                yield return new WaitForSeconds(Mathf.Max(0.25f, L.HumPopIn + 0.05f));
                place = fx.ActiveNoteForTest(out var at, out float alpha, out string mesh)
                        && at.y > a.transform.position.y + 0.3f && at.y < a.transform.position.y + 1.6f && alpha > 0.5f && mesh.StartsWith("HumNote");
                ltxt = $"at=({at.x - 520f:F2},{at.y:F2}) alpha={alpha:F2}";
                yield return new WaitForSeconds(Mathf.Max(0.2f, L.HumSeconds) + 0.2f);
                gone = fx.Out == 0;

                // on the heroine, made to tap her toe
                fx.WatchOffForTest = false;
                fx.ClearForTest();
                var ctl = Object.FindAnyObjectByType<PlayerController>();
                m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
                if (m != null && m.BonesFound && m.Profile != null && m.Profile.Enabled && m.Profile.FootTapEnabled
                    && m.Profile.FootTapCount > 0 && L.HumEveryTaps > 0 && Time.timeScale >= 0.05f)
                {
                    var P = m.Profile;
                    int s0n = fx.Spawned;
                    m.FootTapClearForTest();
                    m.FootTapForceForTest = true;
                    float round = P.FootTapCount / Mathf.Max(0.1f, P.FootTapHz) + Mathf.Max(0f, P.FootTapRest);
                    float wait = round * Mathf.Max(1, Mathf.CeilToInt(L.HumEveryTaps / (float)P.FootTapCount) + 1) + 1f;
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (fx.Spawned == s0n && Time.time - g < wait && Time.realtimeSinceStartup - r < wait + 5f) yield return null;
                    bool hummed = fx.Spawned > s0n;
                    live = hummed;
                    htxt = $"heroine hummed={hummed} taps={m.FootTaps}";
                }
            }
            finally
            {
                fx.WatchOffForTest = false;
                if (m != null) m.FootTapClearForTest();
                fx.ClearForTest();
                Object.Destroy(a);
            }

            bool ok = rules && show && place && sides && gone && live;
            results.Add($"FX_HUMNOTES {rtxt} show={show} place={place} sides={sides} gone={gone} {ltxt} {htxt} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
