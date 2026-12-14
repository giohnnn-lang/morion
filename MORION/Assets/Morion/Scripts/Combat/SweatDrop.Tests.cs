using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;
using Morion.Player;

namespace Morion.Combat
{
    public static class SweatDropTests
    {
        // FX_SWEATDROP: the drop pops in with a small overshoot, clings, then slides down with a gathering pace and
        // fades at the end; its outline is a round bottom with sides that meet the point cleanly; the same body waits
        // out the cooldown; a shown drop sits beside the top of its body and goes away by itself; a creature that runs
        // gets two drops; a potion refused for being full shows none, an empty one shows one, and so does a skill
        // short of mana.
        [AddonSelfTest]
        static IEnumerator SweatDropTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 1e-3f;
            float life = 1.15f, pop = 0.16f, hold = 0.3f, fade = 0.3f, slide = 0.14f;

            // pose
            SweatDrop.SweatPose(0f, life, pop, hold, fade, slide, out float s0, out float d0, out _, out float a0);
            SweatDrop.SweatPose(pop, life, pop, hold, fade, slide, out float s1, out float d1, out float st1, out _);
            float peak = 0f;
            for (int i = 1; i < 20; i++) { SweatDrop.SweatPose(pop * i / 20f, life, pop, hold, fade, slide, out float sp, out _, out _, out _); peak = Mathf.Max(peak, sp); }
            SweatDrop.SweatPose(0.6f, life, pop, hold, fade, slide, out _, out float dMid, out float stMid, out float aMid);
            SweatDrop.SweatPose(life - 0.01f, life, pop, hold, fade, slide, out _, out float dEnd, out _, out float aEnd);
            SweatDrop.SweatPose(life + 0.1f, life, pop, hold, fade, slide, out float sGone, out _, out _, out float aGone);
            bool pose = s0 < eps && Mathf.Abs(s1 - 1f) < eps && peak > 1.02f
                && d0 < eps && d1 < eps && st1 < eps
                && dMid > eps && dMid < dEnd && Mathf.Abs(dEnd - slide) < 0.01f && stMid > 0.05f
                && a0 > 0.999f && aMid > 0.999f && aEnd < 0.1f && sGone < eps && aGone < eps;

            // outline: tip first, the rest on the unit circle, the first side touching the circle (tangent)
            var o = SweatDrop.SweatOutline(2.1f, 20);
            bool outline = o.Length == 21 && Mathf.Abs(o[0].y - 2.1f) < eps && Mathf.Abs(o[0].x) < eps;
            for (int i = 1; i < o.Length && outline; i++) outline = Mathf.Abs(o[i].magnitude - 1f) < eps;
            outline = outline && Mathf.Abs(Vector2.Dot(o[1] - o[0], o[1])) < 0.01f && Mathf.Abs(Vector2.Dot(o[20] - o[0], o[20])) < 0.01f
                && o[10].y < -0.9f;

            bool ready = SweatDrop.SweatReady(5f, -1f, 0.9f) && !SweatDrop.SweatReady(5f, 4.5f, 0.9f) && SweatDrop.SweatReady(5f, 4f, 0.9f);

            bool rules = pose && outline && ready;
            string rtxt = $"pose={pose} outline={outline} ready={ready}";
            if (!L.SweatEnabled) { results.Add($"FX_SWEATDROP off in profile {rtxt} {(rules ? "PASS" : "FAIL")}"); yield break; }

            if (SweatDrop.Instance == null) new GameObject("SweatDrop").AddComponent<SweatDrop>();
            yield return null;
            var fx = SweatDrop.Instance;
            if (fx == null) { results.Add($"FX_SWEATDROP no effect {rtxt} FAIL"); yield break; }

            var a = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            a.name = "SweatTestA"; b.name = "SweatTestB";
            a.transform.position = new Vector3(500f, 0f, 500f); a.transform.localScale = new Vector3(0.6f, 1.4f, 0.6f);
            b.transform.position = new Vector3(504f, 0f, 500f);
            Object.Destroy(a.GetComponent<Collider>()); Object.Destroy(b.GetComponent<Collider>());
            bool show = false, place = false, gone = false, two = false, hooks = true;
            string ltxt = "", htxt = "hooks not judged";
            try
            {
                fx.ClearForTest();
                bool first = fx.Show(a.transform, false);
                bool again = fx.Show(a.transform, false);
                show = first && !again && fx.Out == 1;
                yield return new WaitForSeconds(0.25f);
                place = fx.ActiveDropForTest(out var at, out float alpha)
                    && at.y > a.transform.position.y + 0.2f && at.y < a.transform.position.y + 0.75f && alpha > 0.5f;
                ltxt = $"at=({at.x - 500f:F2},{at.y:F2}) alpha={alpha:F2}";
                int before = fx.Out;
                fx.Show(b.transform, true);
                two = fx.Out == before + 2;
                yield return new WaitForSeconds(Mathf.Max(0.2f, L.SweatSeconds) + Mathf.Max(0f, L.SweatSecondDelay) + 0.2f);
                gone = fx.Out == 0;

                // hooks on the live heroine / creature, when there are any
                fx.ClearForTest();
                var pc = Object.FindAnyObjectByType<PlayerController>();
                var sc = pc != null ? pc.GetComponent<SkillCaster>() : Object.FindAnyObjectByType<SkillCaster>();
                if (pc != null && L.SweatOnPotionEmpty)
                {
                    SweatDrop.PotionHookForTest(pc, false);
                    bool fullNone = fx.Out == 0;
                    SweatDrop.PotionHookForTest(pc, true);
                    bool emptyOne = fx.Out == 1 && fx.OwnerForTest(0) == pc.transform;
                    hooks &= fullNone && emptyOne;
                    htxt = $"potion full={fullNone} empty={emptyOne}";
                    fx.ClearForTest();
                }
                if (sc != null && L.SweatOnManaShort)
                {
                    SweatDrop.ManaHookForTest(sc);
                    bool mana = fx.Out == 1;
                    hooks &= mana;
                    htxt += $" mana={mana}";
                    fx.ClearForTest();
                }
                var ai = Object.FindAnyObjectByType<MonsterAI>();
                if (ai != null && L.SweatOnFlee)
                {
                    SweatDrop.FleeHookForTest(ai);
                    bool flee = fx.Out >= 1;
                    hooks &= flee;
                    htxt += $" flee={flee}";
                }
            }
            finally
            {
                fx.ClearForTest();
                Object.Destroy(a); Object.Destroy(b);
            }

            bool ok = rules && show && place && two && gone && hooks;
            results.Add($"FX_SWEATDROP {rtxt} show={show} place={place} two={two} gone={gone} {ltxt} {htxt} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
