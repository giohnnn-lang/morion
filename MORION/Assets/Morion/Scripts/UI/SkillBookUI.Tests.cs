using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class SkillBookUITests
    {
        // UI_SKILLBOOK: the skill book opens, lists every skill with a usable / locked / other-job tag, blocks
        // gameplay input while open, moves its selection, describes the selected skill in words with its mana and
        // reuse time, gives every skill kind a description, and closes again.
        [AddonSelfTest]
        static IEnumerator SkillBookTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.SkillBookEnabled) { results.Add("UI_SKILLBOOK off in profile PASS"); yield break; }
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var caster = ctl != null ? ctl.GetComponent<SkillCaster>() : null;
            if (ctl == null || caster == null || caster.Skills == null || caster.Skills.Length == 0 || ctl.State == null)
            { results.Add("UI_SKILLBOOK no heroine/skills (skipped) PASS"); yield break; }
            if (MenuState.AnyOpen) { results.Add("UI_SKILLBOOK another window open (skipped) PASS"); yield break; }

            var book = SkillBookUI.Ensure();
            book.Open();
            yield return null;
            bool opened = SkillBookUI.IsOpen && book.PanelActive && MenuState.AnyOpen;
            int n = caster.Skills.Length;
            bool rows = book.RowCount == n;
            bool named = rows && book.NameOf(0).Contains(caster.Skills[0].DisplayName);
            bool tagged = true;
            for (int i = 0; i < book.RowCount; i++) if (string.IsNullOrEmpty(book.TagOf(i))) tagged = false;
            int c0 = book.Cursor;
            book.MoveCursor(1);
            bool moved = n < 2 || book.Cursor == (c0 + 1) % n;
            bool detail = book.DetailText.Contains("마나") && book.DetailText.Contains("재사용");

            // every kind gets words; a too-high level reads as locked
            bool kinds = true;
            var tmp = ScriptableObject.CreateInstance<SkillData>();
            foreach (SkillKind k in System.Enum.GetValues(typeof(SkillKind)))
            {
                tmp.Kind = k; tmp.DisplayName = "t"; tmp.Id = "test_" + k;
                string d = SkillBookUI.Describe(tmp, ctl.State, null);
                if (d.Length < 20 || d.IndexOf('.') < 0) kinds = false;
            }
            tmp.RequiredLevel = ctl.State.Level + 5;
            bool locked = SkillBookUI.StateOf(tmp, ctl.State, 0f) == SkillBookUI.SkillState.Locked;
            Object.Destroy(tmp);

            book.Close();
            yield return null;
            bool closed = !SkillBookUI.IsOpen && !book.PanelActive && !MenuState.AnyOpen;

            bool ok = opened && rows && named && tagged && moved && detail && kinds && locked && closed;
            results.Add($"UI_SKILLBOOK opened={opened} rows={book.RowCount}/{n} named={named} tagged={tagged} moved={moved} detail={detail} kinds={kinds} locked={locked} closed={closed} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
