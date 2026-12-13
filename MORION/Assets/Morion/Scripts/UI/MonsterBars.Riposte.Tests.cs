using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class RiposteBarTests
    {
        // UI_RIPOSTEBAR: rules (the window share runs from 1 to 0; the strip sits under the HP bar, lower when the break
        // gauge shows; the pulse quickens as the window shuts). Live, on a real creature with no bar up, opened as by a
        // parry: its bar comes up with the strip nearly full, the strip runs down with the window, and goes once the
        // window is shut. Everything is put back.
        [AddonSelfTest]
        static IEnumerator RiposteBarTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool share = Mathf.Abs(MonsterAI.RiposteLeftShare(11f, 10f, 2f) - 0.5f) < 1e-4f && MonsterAI.RiposteLeftShare(9f, 10f, 2f) == 0f
                         && MonsterAI.RiposteLeftShare(20f, 10f, 2f) == 1f;
            bool place = MonsterBars.RiposteStripY(false, 4f, 2f, 2f) == -2f && MonsterBars.RiposteStripY(true, 4f, 2f, 2f) == -8f;
            bool pulse = MonsterBars.RipostePulseHz(1f, 4f, 10f) == 4f && MonsterBars.RipostePulseHz(0f, 4f, 10f) == 10f
                         && MonsterBars.RipostePulseHz(0.5f, 4f, 10f) == 7f;
            bool rules = share && place && pulse;
            string ruleText = $"share={share} place={place} pulse={pulse}";

            string live = "(not judged)"; bool liveOk = true;
            var bars = MonsterBars.Instance;
            float wait0 = Time.realtimeSinceStartup;
            while ((Time.timeScale < 0.05f || PauseMenu.IsOpen) && Time.realtimeSinceStartup - wait0 < 3f) yield return null;
            if (!L.MonsterBarsEnabled || !L.RiposteBarEnabled || !L.RiposteBarShowsBar) live = "off in look (not judged)";
            else if (bars == null) live = "no bars (not judged)";
            else if (Time.timeScale < 0.05f || PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null; Combatant c = null;
                var cam = UnityEngine.Camera.main;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (ai.Data == null || ai.Data.XPReward >= 100 || ai.Motion == null || !ai.Motion.RiposteEnabled || ai.Motion.RiposteSeconds < 0.4f
                        || ai.ParryExposed || !ai.gameObject.activeInHierarchy) continue;
                    var cc = ai.GetComponent<Combatant>();
                    if (cc == null || cc.IsDead || bars.TryGet(cc, out _, out _, out _)) continue;
                    if (cam != null)
                    {
                        Vector3 v = cam.WorldToViewportPoint(ai.transform.position + Vector3.up);
                        if (v.z < 0.5f || v.x < 0.05f || v.x > 0.95f || v.y < 0.05f || v.y > 0.95f) continue;   // its bar must be on screen
                    }
                    pick = ai; c = cc; break;
                }
                if (pick == null) live = "no creature on screen (not judged)";
                else
                {
                    try
                    {
                        pick.OpenRiposteForTest();
                        yield return null; yield return null;
                        bool came = bars.BarShown(c);
                        bool shows = bars.RiposteStrip(c, out float f0);
                        float len = pick.Motion.RiposteSeconds;
                        float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                        while (pick.ParryExposed && Time.time - g0 < len * 0.5f && Time.realtimeSinceStartup - r0 < len + 3f) yield return null;
                        bars.RiposteStrip(c, out float f1);
                        bool ran = f0 > 0.75f && f1 < f0 - 0.2f;
                        pick.RiposteClearForTest();
                        yield return null; yield return null;
                        bool gone = !bars.RiposteStrip(c, out _);
                        liveOk = came && shows && ran && gone;
                        live = $"came={came} shows={shows} ran={ran}({f0:0.##}->{f1:0.##}) gone={gone}";
                    }
                    finally
                    {
                        pick.RiposteClearForTest();
                        bars.HideForTest(c);
                    }
                }
            }
            bool ok = rules && liveOk;
            results.Add($"UI_RIPOSTEBAR {ruleText} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
