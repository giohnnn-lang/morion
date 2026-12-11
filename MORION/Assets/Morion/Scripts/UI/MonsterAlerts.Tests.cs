using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class MonsterAlertsTests
    {
        // LOOK_ALERT: the noticing rule (in sight -> aware; stays aware a little past sight; lost only after being
        // far for a while); a '!' pops over a real monster past full size, settles, plays the pip and fades out;
        // a '?' shows when it loses her.
        [AddonSelfTest]
        static IEnumerator MonsterAlertsTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.AlertEnabled) { results.Add("LOOK_ALERT off in profile PASS"); yield break; }
            if (MonsterAlerts.Instance == null) new GameObject("MonsterAlerts").AddComponent<MonsterAlerts>();
            yield return null;
            var ma = MonsterAlerts.Instance;
            if (ma == null) { results.Add("LOOK_ALERT no alert system FAIL"); yield break; }
            ma.ResetForTest();

            // the rule
            float away = 0f;
            bool notices = MonsterAlerts.Evaluate(false, 8f, 10f, 0.1f, ref away, L);
            bool ignoresFar = !MonsterAlerts.Evaluate(false, 11f, 10f, 0.1f, ref away, L);
            away = 0f;
            bool keeps = MonsterAlerts.Evaluate(true, 10f * Mathf.Max(1f, L.AlertLoseFactor) - 0.1f, 10f, 5f, ref away, L);
            away = 0f;
            bool lost = true;
            float far = 10f * Mathf.Max(1f, L.AlertLoseFactor) + 1f;
            int steps = Mathf.CeilToInt(Mathf.Max(0f, L.AlertLoseSeconds) / 0.1f) + 1;
            bool stillAware = true;
            for (int i = 0; i < steps; i++) stillAware = MonsterAlerts.Evaluate(true, far, 10f, 0.1f, ref away, L);
            lost = !stillAware;
            bool rule = notices && ignoresFar && keeps && lost;

            // the pop, on a live monster
            MonsterAI m = null;
            foreach (var x in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
            {
                var b = x.GetComponent<Combatant>();
                if (x.isActiveAndEnabled && (b == null || !b.IsDead)) { m = x; break; }
            }
            bool popOk = true, lostOk = true, pip = true; float peak = 0f, settled = 0f;
            if (m != null)
            {
                int a0 = ma.Alerts, s0 = Sfx.PlayCount("alert");
                ma.Show(m, true);
                pip = Sfx.PlayCount("alert") == s0 + 1 && ma.Alerts == a0 + 1;
                float t0 = Time.realtimeSinceStartup; bool seen = false; int frames = 0;
                // long enough for the bounce to settle whether frames are quick or slow (the pop steps at most 0.05 s a frame)
                while ((Time.realtimeSinceStartup - t0 < 0.4f || frames < 10) && Time.realtimeSinceStartup - t0 < 3f)
                {
                    frames++;
                    peak = Mathf.Max(peak, ma.ScaleOver(m));
                    seen |= ma.AlphaOver(m) > 0.5f;
                    yield return null;
                }
                settled = ma.ScaleOver(m);
                bool offscreen = UnityEngine.Camera.main == null || UnityEngine.Camera.main.WorldToScreenPoint(m.transform.position).z <= 0.1f || MenuState.AnyOpen;
                popOk = ma.GlyphOver(m) == L.AlertGlyph && (offscreen || (seen && peak > 1.1f && Mathf.Abs(settled - 1f) < 0.2f));
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < L.AlertSeconds + 0.5f && ma.GlyphOver(m).Length > 0) yield return null;
                popOk &= ma.GlyphOver(m).Length == 0;
                int l0 = ma.Losts;
                ma.Show(m, false);
                yield return null;
                lostOk = ma.GlyphOver(m) == L.LostGlyph && ma.Losts == l0 + 1;
                ma.ResetForTest();
            }

            bool ok = rule && popOk && lostOk && pip;
            results.Add($"LOOK_ALERT rule={rule} monster={(m != null)} pop={popOk} peak={peak:0.00} settled={settled:0.00} pip={pip} lost={lostOk} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
