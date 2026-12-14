using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class JoyHeartsTests
    {
        // FX_JOYHEARTS: the count follows the rarity (none below the least, more for rarer, capped); hearts start
        // spread over her head from the middle out, pop in, rise easing out and fade; the outline is a heart (notch
        // on top, point at the bottom); a burst floats up over its owner and goes away by itself, its last heart
        // tinted toward the rarity colour; a potion gives none and a rare item gives hearts on the heroine.
        [AddonSelfTest]
        static IEnumerator JoyHeartsTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 1e-3f;

            bool count = JoyHearts.JoyCount(1, 2, 2, 1, 6) == 0 && JoyHearts.JoyCount(2, 2, 2, 1, 6) == 2
                && JoyHearts.JoyCount(4, 2, 2, 1, 6) == 4 && JoyHearts.JoyCount(5, 2, 2, 3, 6) == 6 && JoyHearts.JoyCount(3, 2, 0, 1, 6) == 0;

            float x0 = JoyHearts.JoyStartX(0, 3, 0.36f), x1 = JoyHearts.JoyStartX(1, 3, 0.36f), x2 = JoyHearts.JoyStartX(2, 3, 0.36f);
            bool start = Mathf.Abs(JoyHearts.JoyStartX(0, 1, 0.36f)) < eps && Mathf.Abs(x0) < eps
                && Mathf.Abs(x1 + 0.18f) < eps && Mathf.Abs(x2 - 0.18f) < eps;
            var seen = new HashSet<int>();
            for (int i = 0; i < 4; i++) seen.Add(Mathf.RoundToInt(JoyHearts.JoyStartX(i, 4, 0.36f) * 1000f));
            start = start && seen.Count == 4;

            float life = 1.4f, pop = 0.18f, fade = 0.45f, rise = 0.75f;
            JoyHearts.JoyPose(0f, life, pop, fade, rise, 0.07f, 1.3f, 0f, out float s0, out float u0, out _, out float a0);
            JoyHearts.JoyPose(0.5f, life, pop, fade, rise, 0.07f, 1.3f, 0f, out float s1, out float u1, out _, out float a1);
            JoyHearts.JoyPose(life - 0.01f, life, pop, fade, rise, 0.07f, 1.3f, 0f, out _, out float u2, out _, out float a2);
            JoyHearts.JoyPose(life + 0.1f, life, pop, fade, rise, 0.07f, 1.3f, 0f, out float s3, out _, out _, out float a3);
            bool pose = s0 < eps && u0 < eps && a0 > 0.999f && Mathf.Abs(s1 - 1f) < eps && u1 > 0.2f && u1 < u2
                && Mathf.Abs(u2 - rise) < 0.01f && a1 > 0.999f && a2 < 0.05f && s3 < eps && a3 < eps;

            var o = JoyHearts.JoyOutline(28);
            float maxY = float.MinValue, minY = float.MaxValue; int lowest = 0;
            for (int i = 0; i < o.Length; i++) { maxY = Mathf.Max(maxY, o[i].y); if (o[i].y < minY) { minY = o[i].y; lowest = i; } }
            bool shape = o.Length == 28 && Mathf.Abs(o[0].x) < eps && o[0].y < maxY - 0.05f && lowest == 14 && Mathf.Abs(o[14].x) < eps;

            bool rules = count && start && pose && shape;
            string rtxt = $"count={count} start={start} pose={pose} shape={shape}";
            if (!L.JoyEnabled) { results.Add($"FX_JOYHEARTS off in profile {rtxt} {(rules ? "PASS" : "FAIL")}"); yield break; }

            if (JoyHearts.Instance == null) new GameObject("JoyHearts").AddComponent<JoyHearts>();
            yield return null;
            var fx = JoyHearts.Instance;
            if (fx == null) { results.Add($"FX_JOYHEARTS no effect {rtxt} FAIL"); yield break; }

            var a = GameObject.CreatePrimitive(PrimitiveType.Cube);
            a.name = "JoyTest"; a.transform.position = new Vector3(540f, 0f, 500f);
            Object.Destroy(a.GetComponent<Collider>());
            ItemData data = null;
            bool burst = false, rises = false, tint = false, gone = false, hook = true;
            string ltxt = "", htxt = "hook not judged";
            try
            {
                fx.ClearForTest();
                int made = fx.Burst(a.transform, 3, new Color(1f, 0.8f, 0.1f, 1f));
                burst = made == 3 && fx.Out == 3;
                var first = fx.FirstColourForTest(); var last = fx.LastColourForTest();
                tint = L.JoyRarityTint <= 0f || Mathf.Abs(first.g - last.g) + Mathf.Abs(first.b - last.b) > 0.05f;
                yield return new WaitForSeconds(0.6f);
                rises = fx.HighestForTest(out var at) && at.y > 0.5f + L.JoyStartAbove + 0.1f;
                ltxt = $"top={at.y:F2}";
                yield return new WaitForSeconds(Mathf.Max(0.2f, L.JoySeconds) + 3f * Mathf.Max(0f, L.JoyStagger) + 0.2f);
                gone = fx.Out == 0;

                var pc = Object.FindAnyObjectByType<PlayerController>();
                if (pc != null)
                {
                    fx.ClearForTest();
                    data = ScriptableObject.CreateInstance<ItemData>();
                    data.Rarity = (Rarity)Mathf.Clamp(L.JoyMinRarity, 0, 5);
                    JoyHearts.HookForTest(new ItemInstance(data, 50), "test", -1);
                    bool potionNone = fx.Out == 0;
                    JoyHearts.HookForTest(new ItemInstance(data, 50), "test", 0);
                    bool rare = fx.Out == JoyHearts.JoyCount((int)data.Rarity, L.JoyMinRarity, L.JoyFirstHearts, L.JoyHeartsPerStep, L.JoyMaxHearts);
                    hook = potionNone && rare;
                    htxt = $"potion={potionNone} rare={rare}";
                }
            }
            finally
            {
                fx.ClearForTest();
                Object.Destroy(a);
                if (data != null) Object.Destroy(data);
            }

            bool ok = rules && burst && rises && tint && gone && hook;
            results.Add($"FX_JOYHEARTS {rtxt} burst={burst} rises={rises} tint={tint} gone={gone} {ltxt} {htxt} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
