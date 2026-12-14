using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class SkillCallTests
    {
        // UI_SKILLCALL: rules (the name is the display name, else the id, trimmed; the band is the skill's colour
        // darkened at the set alpha; the call wipes in with the text sliding in from the left, holds in place, then
        // slides off right and fades; the band outline has its points in order inside the reach of its rect, a half
        // wipe stops about half way, and the same seed gives the same ragged ends). Live on a stand-in: a call shows
        // the name, wipes in, holds visible and goes away by itself; a newer call takes its place. Hook: her own cast
        // calls the skill's name (no heroine: not judged).
        [AddonSelfTest]
        static IEnumerator SkillCallTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 1e-3f;

            bool nameOk = SkillCall.SkillCallName("  불꽃 화살 ", "fire") == "불꽃 화살" && SkillCall.SkillCallName("", "fire") == "fire"
                          && SkillCall.SkillCallName(null, " ") == "";
            var bc = SkillCall.SkillCallBandColor(new Color(1f, 0.5f, 0f, 1f), 0.5f, 0.8f);
            bool colour = Mathf.Abs(bc.r - 0.5f) < eps && Mathf.Abs(bc.g - 0.25f) < eps && bc.b < eps && Mathf.Abs(bc.a - 0.8f) < eps;
            SkillCall.SkillCallPose(0f, 0.14f, 0.7f, 0.3f, out float w0, out float s0, out float a0);
            SkillCall.SkillCallPose(0.07f, 0.14f, 0.7f, 0.3f, out float w1, out float s1, out float a1);
            SkillCall.SkillCallPose(0.5f, 0.14f, 0.7f, 0.3f, out float w2, out float s2, out float a2);
            SkillCall.SkillCallPose(0.99f, 0.14f, 0.7f, 0.3f, out float w3, out float s3, out float a3);
            SkillCall.SkillCallPose(1.2f, 0.14f, 0.7f, 0.3f, out float w4, out _, out float a4);
            bool pose = w0 < eps && Mathf.Abs(s0 + 1f) < eps && a0 < eps
                        && Mathf.Abs(w1 - 0.75f) < eps && Mathf.Abs(s1 + 0.25f) < eps && a1 > 0.7f
                        && Mathf.Abs(w2 - 1f) < eps && Mathf.Abs(s2) < eps && Mathf.Abs(a2 - 1f) < eps
                        && Mathf.Abs(w3 - 1f) < eps && Mathf.Abs(s3 - 0.25f) < eps && Mathf.Abs(a3 - 0.5f) < eps
                        && w4 < eps && a4 < eps;
            var full = SkillCall.SkillCallBand(300f, 60f, 18f, 7f, 1f, 5);
            var again = SkillCall.SkillCallBand(300f, 60f, 18f, 7f, 1f, 5);
            var half = SkillCall.SkillCallBand(300f, 60f, 18f, 7f, 0.5f, 5);
            bool band = full != null && full.Length == 10 && half != null && SkillCall.SkillCallBand(300f, 60f, 18f, 7f, 0f, 5) == null;
            float maxFull = 0f, maxHalf = 0f;
            for (int i = 0; band && i < full.Length; i++)
            {
                band = full[i].x >= -7f - eps && full[i].x <= 307f + eps && full[i].y >= -eps && full[i].y <= 60f + eps
                       && Mathf.Abs(full[i].x - again[i].x) < eps && Mathf.Abs(full[i].y - again[i].y) < eps;
                maxFull = Mathf.Max(maxFull, full[i].x); maxHalf = Mathf.Max(maxHalf, half[i].x);
            }
            band = band && full[0] == Vector2.zero && Mathf.Abs(full[5].y - 60f) < eps && Mathf.Abs(full[6].x - 18f) < eps
                   && maxFull > 290f && maxHalf > 140f && maxHalf < 160f;

            bool rules = nameOk && colour && pose && band;
            string rtxt = $"name={nameOk} colour={colour} pose={pose} band={band}";
            if (!L.SkillCallEnabled) { results.Add($"UI_SKILLCALL off in profile {rtxt} {(rules ? "PASS" : "FAIL")}"); yield break; }

            if (SkillCall.Instance == null) new GameObject("SkillCall").AddComponent<SkillCall>();
            yield return null;
            var fx = SkillCall.Instance;
            if (fx == null) { results.Add($"UI_SKILLCALL no overlay {rtxt} FAIL"); yield break; }

            var a = GameObject.CreatePrimitive(PrimitiveType.Cube);
            a.name = "SkillCallTestA";
            var cam = UnityEngine.Camera.main;   // in front of the camera, so the call is on screen
            a.transform.position = cam != null ? cam.transform.position + cam.transform.forward * 6f : new Vector3(540f, 0f, 500f);
            Object.Destroy(a.GetComponent<Collider>());
            bool shown = false, held = false, swap = false, gone = false, hook = true;
            string ltxt = "", htxt = "hook not judged";
            SkillData sd = null;
            try
            {
                fx.ResetForTest();
                int c0 = fx.Calls;
                fx.Show(a.transform, "시험 기술", Color.cyan, false);
                shown = fx.Calls == c0 + 1 && fx.TextNow == "시험 기술" && !fx.UltNow;
                yield return new WaitForSecondsRealtime(L.SkillCallIn + Mathf.Min(0.2f, L.SkillCallHold * 0.5f));
                yield return null;
                held = fx.WipeNow > 0.999f && (fx.AlphaNow > 0.99f || MenuState.AnyOpen || cam == null);
                ltxt = $"wipe={fx.WipeNow:F2} alpha={fx.AlphaNow:F2}";
                fx.Show(a.transform, "다음 기술", Color.red, false);
                yield return null;
                swap = fx.TextNow == "다음 기술" && fx.WipeNow < 0.999f;
                yield return new WaitForSecondsRealtime(L.SkillCallIn + L.SkillCallHold + L.SkillCallOut + 0.2f);
                yield return null;
                gone = fx.AlphaNow < eps;

                var pc = Object.FindAnyObjectByType<PlayerController>();
                var sc = pc != null ? pc.GetComponent<SkillCaster>() : null;
                if (sc != null)
                {
                    fx.ResetForTest();
                    sd = ScriptableObject.CreateInstance<SkillData>();
                    sd.Id = "test_call"; sd.DisplayName = "호출 시험"; sd.EffectColor = new Color(0.2f, 0.6f, 1f, 1f);
                    int c1 = fx.Calls;
                    SkillCall.CastHookForTest(sc, sd);
                    var want = SkillCall.SkillCallBandColor(sd.EffectColor, L.SkillCallDarken, L.SkillCallBandAlpha);
                    hook = fx.Calls == c1 + 1 && fx.TextNow == "호출 시험" && Mathf.Abs(fx.BandNow.b - want.b) < 0.01f;
                    htxt = $"hook={hook}";
                }
            }
            finally
            {
                fx.ResetForTest();
                Object.Destroy(a);
                if (sd != null) Object.Destroy(sd);
            }

            bool ok = rules && shown && held && swap && gone && hook;
            results.Add($"UI_SKILLCALL {rtxt} shown={shown} held={held} swap={swap} gone={gone} {ltxt} {htxt} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
