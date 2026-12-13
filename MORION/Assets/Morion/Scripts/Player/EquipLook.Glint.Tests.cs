using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class EquipGlintTests
    {
        // GEAR_EQUIPGLINT: rules (the shine starts at the hilt, ends at the tip and eases toward it; the sparkle
        // bursts come due evenly along the way; a blade's hilt is the end of its long side nearer the hand). Live on
        // her: a shine run up the blade in her hand reaches the tip and flashes there once. Without a blade in hand it
        // is not judged.
        [AddonSelfTest]
        static IEnumerator EquipGlintTest(List<string> results)
        {
            Vector3 h = new Vector3(0f, 0f, 0f), t = new Vector3(0f, 1f, 0f);
            bool point = (EquipLook.GlintPoint(0f, h, t) - h).magnitude < 1e-5f && (EquipLook.GlintPoint(1f, h, t) - t).magnitude < 1e-5f
                         && EquipLook.GlintPoint(0.5f, h, t).y > 0.6f && (EquipLook.GlintPoint(2f, h, t) - t).magnitude < 1e-5f;
            bool steps = EquipLook.GlintStepsBy(0f, 7) == 0 && EquipLook.GlintStepsBy(1f, 7) == 7 && EquipLook.GlintStepsBy(0.5f, 7) == 3
                         && EquipLook.GlintStepsBy(0.5f, 0) == 0;
            bool ends;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                cube.name = "GlintBladeTest";
                cube.transform.position = new Vector3(-372f, 64.5f, 372f);
                cube.transform.localScale = new Vector3(0.08f, 1f, 0.03f);
                var r = cube.GetComponent<Renderer>();
                Vector3 hand = cube.transform.position + Vector3.down * 0.6f;
                bool got = EquipLook.BladeEnds(r, hand, out var hilt, out var tip);
                ends = got && hilt.y < tip.y && Mathf.Abs((tip - hilt).magnitude - 1f) < 0.02f && !EquipLook.BladeEnds(null, hand, out _, out _);
            }
            finally { Object.Destroy(cube); }
            bool rules = point && steps && ends;
            string ruleText = $"point={point} steps={steps} ends={ends}";

            string live = "no blade in hand (not judged)"; bool liveOk = true;
            var look = Object.FindFirstObjectByType<EquipLook>();
            var L = Morion.UiSkin.Look;
            if (look != null && look.isActiveAndEnabled && look.HasBladeForTest && L.EquipGlintEnabled && Time.timeScale >= 0.05f)
            {
                int r0 = look.GlintRuns, t0 = look.GlintTips;
                look.GlintNowForTest(Color.white);
                bool ran = false;
                float g0 = Time.time, w0 = Time.realtimeSinceStartup;
                while (look.GlintTips == t0 && Time.time - g0 < L.EquipGlintSeconds + 0.6f && Time.realtimeSinceStartup - w0 < 3f)
                {
                    if (look.GlintProgress > 0f && look.GlintProgress < 1f) ran = true;
                    yield return null;
                }
                bool lostBlade = !look.HasBladeForTest;
                bool tipped = look.GlintTips == t0 + 1 && look.GlintRuns == r0 + 1 && look.GlintProgress < 0f;
                liveOk = lostBlade || (ran && tipped);
                live = lostBlade ? "blade put away (not judged)" : $"ran={ran} tip={tipped}";
            }
            bool ok = rules && liveOk;
            results.Add($"GEAR_EQUIPGLINT {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
