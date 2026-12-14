using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion
{
    public static class CodexNewTests
    {
        // UI_CODEXNEW: the first kill of a kind raises GameState.FirstKill once (a second kill and an empty id do
        // not), the card's rules fade in/hold/fade out, slide in from the right and back, the gleam sweeps once,
        // a card for another state is ignored, and a shown card plays with its name and goes away by itself.
        [AddonSelfTest]
        static IEnumerator CodexNewTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 1e-3f;

            // event: once per new kind on a fresh state
            var st = new GameState();
            int raised = 0; string seen = null;
            System.Action<GameState, string> h = (s, id) => { if (s == st) { raised++; seen = id; } };
            GameState.FirstKill += h;
            try
            {
                st.RecordKill("codex_test_kind");
                st.RecordKill("codex_test_kind");
                st.RecordKill("");
            }
            finally { GameState.FirstKill -= h; }
            bool once = raised == 1 && seen == "codex_test_kind" && st.GetKills("codex_test_kind") == 2;

            // rules
            float life = 3.6f, fin = 0.3f, fout = 0.5f, sin = 0.45f, dist = 90f;
            bool alpha = CodexNew.CodexNewAlpha(-0.1f, life, fin, fout) == 0f
                && CodexNew.CodexNewAlpha(life + 0.1f, life, fin, fout) == 0f
                && Mathf.Abs(CodexNew.CodexNewAlpha(life * 0.5f, life, fin, fout) - 1f) < eps
                && CodexNew.CodexNewAlpha(fin * 0.5f, life, fin, fout) > 0.05f && CodexNew.CodexNewAlpha(fin * 0.5f, life, fin, fout) < 0.95f
                && CodexNew.CodexNewAlpha(life - fout * 0.5f, life, fin, fout) < 0.95f;
            float s0 = CodexNew.CodexNewSlide(0.01f, life, sin, fout, dist);
            float sMid = CodexNew.CodexNewSlide(life * 0.5f, life, sin, fout, dist);
            float sLate = CodexNew.CodexNewSlide(life - 0.05f, life, sin, fout, dist);
            bool slide = s0 > dist * 0.8f && sMid < 0.5f && sLate > dist * 0.5f
                && CodexNew.CodexNewSlide(sin * 0.25f, life, sin, fout, dist) > CodexNew.CodexNewSlide(sin * 0.75f, life, sin, fout, dist);
            bool gleam = CodexNew.CodexNewGleam(0.1f, 0.35f, 0.55f) < 0f
                && Mathf.Abs(CodexNew.CodexNewGleam(0.35f + 0.275f, 0.35f, 0.55f) - 0.5f) < 0.01f
                && CodexNew.CodexNewGleam(2f, 0.35f, 0.55f) < 0f;

            if (!L.CodexNewEnabled)
            {
                bool okOff = once && alpha && slide && gleam;
                results.Add($"UI_CODEXNEW off in profile once={once} alpha={alpha} slide={slide} gleam={gleam} {(okOff ? "PASS" : "FAIL")}");
                yield break;
            }
            if (CodexNew.Instance == null) new GameObject("CodexNew").AddComponent<CodexNew>();
            yield return null;
            var c = CodexNew.Instance;
            if (c == null) { results.Add("UI_CODEXNEW no codex card FAIL"); yield break; }
            c.ResetForTest();

            // another state (not the heroine's) shows nothing
            CodexNew.HookForTest(new GameState(), "codex_test_other");
            bool ignored = c.Queued == 0;

            bool shown = true, faded = true, gleamed = true; float peak = 0f;
            int n0 = c.Shown;
            try
            {
                c.Enqueue("테스트 몬스터");
                c.Enqueue("두번째 몬스터");
                float t0 = Time.realtimeSinceStartup; bool sawGleam = false; string first = null;
                while (Time.realtimeSinceStartup - t0 < 1.4f)
                {
                    peak = Mathf.Max(peak, c.Alpha);
                    if (c.GleamNow >= 0f) sawGleam = true;
                    if (first == null && !string.IsNullOrEmpty(c.Current)) first = c.Current;
                    yield return null;
                }
                bool menu = MenuState.AnyOpen;
                shown = menu || (c.Shown == n0 + 1 && first == "테스트 몬스터" && peak > 0.8f && c.Queued == 1);
                gleamed = menu || sawGleam;
                c.ResetForTest();
                yield return null;
                faded = c.Alpha <= 0.01f && c.Queued == 0;
            }
            finally { c.ResetForTest(); }

            bool ok = once && alpha && slide && gleam && ignored && shown && gleamed && faded;
            results.Add($"UI_CODEXNEW once={once} alpha={alpha} slide={slide} gleam={gleam} ignored={ignored} shown={shown} peak={peak:0.00} gleamed={gleamed} faded={faded} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
