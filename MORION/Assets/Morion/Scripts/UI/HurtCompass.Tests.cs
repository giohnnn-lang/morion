using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion
{
    public static class HurtCompassTests
    {
        // UI_HURTDIR: rules (screen angle 0 = up; the arc rises fast, holds and fades out by its life; it pops in
        // a little larger and settles; blows within the merge angle share an arc). Live, on a test centre: a blow
        // shows one arc pointing at the attacker's side of the screen; a blow from nearly the same side refreshes
        // it; one from the other side adds a second; switched off, nothing shows; all are gone after their life.
        [AddonSelfTest]
        static IEnumerator HurtCompassTest(List<string> results)
        {
            bool angle = Mathf.Abs(HurtCompass.ScreenAngle(Vector2.zero, Vector2.up)) < 1e-3f
                      && Mathf.Abs(HurtCompass.ScreenAngle(Vector2.zero, Vector2.left) - 90f) < 1e-3f;
            bool fade = HurtCompass.AlphaAt(0f, 1f, 0.1f) == 0f && Mathf.Abs(HurtCompass.AlphaAt(0.3f, 1f, 0.1f) - 1f) < 1e-4f
                     && HurtCompass.AlphaAt(0.8f, 1f, 0.1f) < 0.5f && HurtCompass.AlphaAt(1f, 1f, 0.1f) == 0f;
            bool pop = Mathf.Abs(HurtCompass.ScaleAt(0f, 0.1f, 1.3f) - 1.3f) < 1e-4f && Mathf.Abs(HurtCompass.ScaleAt(1f, 0.1f, 1.3f) - 1f) < 1e-4f;
            bool side = HurtCompass.SameSide(Vector3.forward, Quaternion.Euler(0f, 20f, 0f) * Vector3.forward, 30f)
                     && !HurtCompass.SameSide(Vector3.forward, Vector3.right, 30f);
            bool rules = angle && fade && pop && side;

            var cam = UnityEngine.Camera.main;
            if (cam == null || MenuState.AnyOpen)
            {
                results.Add($"UI_HURTDIR angle={angle} fade={fade} pop={pop} side={side} no camera (live not judged) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }

            var L = UiSkin.Look;
            var hc = HurtCompass.EnsureForTest();
            bool was = L.HurtDirEnabled; float life = L.HurtDirLife;
            bool shows = false, points = false, refresh = false, adds = false, off = false, gone = false;
            float want = 0f, got = 0f;
            try
            {
                L.HurtDirEnabled = true; L.HurtDirLife = 0.6f;
                hc.ClearForTest();
                // a point in front of the camera, and an attacker to its screen-right (camera's right on the ground)
                Vector3 center = cam.transform.position + cam.transform.forward * 8f;
                hc.CenterForTest(center);
                Vector3 right = cam.transform.right; right.y = 0f; right.Normalize();
                Vector2 s0 = cam.WorldToScreenPoint(center), s1 = cam.WorldToScreenPoint(center + right * 2f);
                want = HurtCompass.ScreenAngle(s0, s1);
                int shown0 = hc.Shown, merged0 = hc.Merged;
                hc.HitForTest(-right);                // the blow travels from the right toward her
                yield return null; yield return null;
                float t0 = Time.realtimeSinceStartup;
                while (hc.NewestAlpha < 0.5f && Time.realtimeSinceStartup - t0 < 0.3f) yield return null;
                got = hc.NewestAngle;
                shows = hc.Count == 1 && hc.Shown == shown0 + 1 && hc.NewestAlpha > 0.5f;
                points = Mathf.Abs(Mathf.DeltaAngle(got, want)) < 5f;

                hc.HitForTest(-(Quaternion.Euler(0f, 12f, 0f) * right));
                refresh = hc.Count == 1 && hc.Merged == merged0 + 1;
                hc.HitForTest(right);                 // now from the left
                adds = hc.Count == 2;

                hc.ClearForTest();
                L.HurtDirEnabled = false;
                hc.HitForTest(-right);
                off = hc.Count == 0;
                L.HurtDirEnabled = true;

                hc.HitForTest(-right);
                t0 = Time.realtimeSinceStartup;
                while (hc.Count > 0 && Time.realtimeSinceStartup - t0 < 2f) yield return null;
                gone = hc.Count == 0;
            }
            finally
            {
                L.HurtDirEnabled = was; L.HurtDirLife = life;
                hc.ClearForTest();
                hc.CenterForTest(null);
            }
            bool ok = rules && shows && points && refresh && adds && off && gone;
            results.Add($"UI_HURTDIR angle={angle} fade={fade} pop={pop} side={side} shows={shows} points={points}({got:0}/{want:0}deg) refresh={refresh} adds={adds} off={off} gone={gone} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
