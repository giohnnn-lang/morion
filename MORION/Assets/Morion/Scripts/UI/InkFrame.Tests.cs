using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class InkFrameTests
    {
        // UI_INKFRAME: rules (full for the hold, then fading to 0; never two inside the least gap; spikes go round the
        // circle with lengths between 45% and 100% of the set length; the burst sits on the hit, held inside the
        // screen, the middle for a point behind the camera). Live: a panel fired in front of the camera shows the
        // wash and every spike, a second one right after is refused, and it is gone by itself after hold + fade. Hooks
        // on a stand-in creature: a plain kill or a critical blow that doesn't kill shows nothing; a critical kill
        // shows one only when switched on. Tiny or missing screen: drawing reported, not judged.
        [AddonSelfTest]
        static IEnumerator InkFrameTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 1e-3f;
            InkFrame.InkSpike(0, 20, 3, 90f, 500f, 30f, out float a0, out float r00, out float r10, out float h0);
            InkFrame.InkSpike(10, 20, 3, 90f, 500f, 30f, out float a1, out float r01, out float r11, out float h1);
            float len0 = r10 - r00, len1 = r11 - r01;
            bool rules = Mathf.Abs(InkFrame.InkAlpha(0.03f, 0.07f, 0.12f) - 1f) < eps
                         && Mathf.Abs(InkFrame.InkAlpha(0.13f, 0.07f, 0.12f) - 0.25f) < eps
                         && Mathf.Abs(InkFrame.InkAlpha(0.3f, 0.07f, 0.12f)) < eps && Mathf.Abs(InkFrame.InkAlpha(-1f, 0.07f, 0.12f)) < eps
                         && InkFrame.InkAllowed(5f, 3.5f, 1f) && !InkFrame.InkAllowed(5f, 4.5f, 1f)
                         && Mathf.Abs(Mathf.DeltaAngle(a0 * Mathf.Rad2Deg, a1 * Mathf.Rad2Deg)) > 120f
                         && len0 >= 500f * 0.45f - eps && len0 <= 500f + eps && len1 >= 500f * 0.45f - eps && len1 <= 500f + eps
                         && r00 >= 90f * 0.8f - eps && r00 <= 90f * 1.2f + eps && h0 <= 15f + eps && h0 >= 7.5f - eps
                         && (InkFrame.InkCenter(new Vector3(960f, 540f, 5f), 1920f, 1080f) - Vector2.zero).sqrMagnitude < eps
                         && (InkFrame.InkCenter(new Vector3(3000f, -50f, 5f), 1920f, 1080f) - new Vector2(960f, -540f)).sqrMagnitude < eps
                         && (InkFrame.InkCenter(new Vector3(100f, 100f, -2f), 1920f, 1080f) - Vector2.zero).sqrMagnitude < eps;
            string rtxt = $"rules={rules}";

            var fx = InkFrame.Instance;
            var cam = UnityEngine.Camera.main;
            if (fx == null || !L.InkFrameEnabled || cam == null)
            {
                results.Add($"UI_INKFRAME {rtxt} live=(not judged: no panel, off or no camera) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            bool tiny = Screen.width < 16 || Screen.height < 16;
            bool fired = false, refused = false, drawn = false, gone = false, hooks = true;
            float peak = 0f; string htxt = "";
            GameObject stand = null;
            try
            {
                fx.ResetForTest();
                int f0 = fx.Frames;
                fired = fx.Fire(cam.transform.position + cam.transform.forward * 6f, 1f) && fx.Frames == f0 + 1;
                refused = !fx.Fire(cam.transform.position + cam.transform.forward * 6f, 1f) && fx.Frames == f0 + 1;
                float r = Time.realtimeSinceStartup, life = L.InkHold + L.InkOut;
                while (Time.realtimeSinceStartup - r < life + 0.25f)
                {
                    yield return null;
                    if (fx == null) break;
                    Canvas.ForceUpdateCanvases();
                    if (fx.StrengthNow > peak) peak = fx.StrengthNow;
                    if (fx.StrengthNow > 0f && (tiny || (fx.SpikesNow == Mathf.Clamp(L.InkSpikes, 0, 128) && (L.InkWash.a <= 0f || fx.WashNow)))) drawn = true;
                }
                if (fx == null) { results.Add($"UI_INKFRAME {rtxt} live=(not judged: panel gone mid-test) {(rules ? "PASS" : "FAIL")}"); yield break; }
                yield return null;
                Canvas.ForceUpdateCanvases();
                gone = fx.StrengthNow <= 0f && (tiny || fx.SpikesNow == 0);

                stand = new GameObject("InkTestFoe");
                stand.SetActive(false);
                var c = stand.AddComponent<Combatant>();
                c.IsPlayer = false;
                fx.ResetForTest();
                int h0c = fx.Frames;
                InkFrame.DamageHookForTest(c, false, true);
                bool plain = fx.Frames == h0c;
                InkFrame.DamageHookForTest(c, true, false);
                bool noKill = fx.Frames == h0c;
                InkFrame.DamageHookForTest(c, true, true);
                bool critKill = fx.Frames == h0c + (L.InkOnCritKill ? 1 : 0);
                hooks = plain && noKill && critKill;
                htxt = $"plain={plain} critNoKill={noKill} critKill={critKill}";
            }
            finally
            {
                if (fx != null) fx.ResetForTest();
                if (stand != null) Object.Destroy(stand);
            }
            bool ok = rules && fired && refused && peak > 0.3f && drawn && gone && hooks;
            results.Add($"UI_INKFRAME {rtxt} fired={fired} refused={refused} peak={peak:F2} drawn={drawn}{(tiny ? "(tiny screen)" : "")} gone={gone} {htxt} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
