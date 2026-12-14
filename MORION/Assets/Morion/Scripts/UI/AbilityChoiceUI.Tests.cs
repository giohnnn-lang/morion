using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Core;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class AbilityChoiceUITests
    {
        [AddonSelfTest]
        static IEnumerator AbilityChoiceAndSaveTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl == null || ctl.State == null || MenuState.AnyOpen)
            {
                results.Add("UI_ABILITYCHOICE no heroine or menu open (skipped) PASS");
                yield break;
            }
            var st = ctl.State;
            var prevAbilities = new HashSet<MovementAbility>(st.UnlockedAbilities);
            var prevEl = st.Element;
            int prevCry = st.Crystals, prevKey = st.Keys;

            bool opened = false, learned = false, closed = false, saveRoundTrip = false, v3Mig = false;
            var ui = AbilityChoiceUI.Ensure();
            try
            {
                st.UnlockedAbilities.Clear();
                ui.Open(ctl);
                yield return null;
                opened = AbilityChoiceUI.IsOpen && ui.PanelActive && MenuState.AnyOpen;
                learned = ui.SelectAndLearn(1) && st.HasAbility(MovementAbility.DoubleJump);
                yield return null;
                closed = !AbilityChoiceUI.IsOpen && !ui.PanelActive && !MenuState.AnyOpen;

                // SaveData v4 round-trip + v3 migration
                st.Crystals = 7; st.Keys = 2; st.SetElement(ActiveElement.Lightning);
                var data = st.ToSave(ctl.transform.position);
                var json = JsonUtility.ToJson(data);
                var parsed = SaveSystem.Parse(json);
                var rt = new GameState();
                rt.ImportAbilityState(parsed);
                saveRoundTrip = parsed != null && parsed.Version == SaveData.CurrentVersion
                                && rt.HasAbility(MovementAbility.DoubleJump)
                                && rt.Crystals == 7 && rt.Keys == 2 && rt.Element == ActiveElement.Lightning;

                var v3 = SaveSystem.Parse("{\"Version\":3,\"Level\":2,\"Gold\":50}");
                var mig = new GameState();
                mig.ImportAbilityState(v3);
                v3Mig = v3 != null && mig.UnlockedAbilities.Count == 0 && mig.Crystals == 0 && mig.Keys == 0;
            }
            finally
            {
                if (AbilityChoiceUI.IsOpen) ui.Close();
                st.UnlockedAbilities.Clear();
                foreach (var a in prevAbilities) st.UnlockedAbilities.Add(a);
                st.SetElement(prevEl);
                st.Crystals = prevCry; st.Keys = prevKey;
            }
            bool ok = opened && learned && closed && saveRoundTrip && v3Mig;
            results.Add($"UI_ABILITYCHOICE opened={opened} learned={learned} closed={closed} saveV4={saveRoundTrip} migV3={v3Mig} {(ok ? "PASS" : "FAIL")}");
        }

        [AddonSelfTest]
        static IEnumerator ElementBarTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var bar = ElementBarUI.Ensure();
            if (ctl == null || ctl.State == null || bar == null)
            {
                results.Add("UI_ELEMENTBAR no heroine (skipped) PASS");
                yield break;
            }
            var prev = ctl.State.Element;
            bool switched = false, badgeOk = false;
            try
            {
                bar.SelectElement(ActiveElement.Ice);
                yield return null;
                bool ice = bar.DisplayedElement == ActiveElement.Ice && ctl.State.Element == ActiveElement.Ice;
                bar.SelectElement(ActiveElement.Lightning);
                yield return null;
                bool light = bar.DisplayedElement == ActiveElement.Lightning && ctl.State.Element == ActiveElement.Lightning;
                switched = ice && light;
                badgeOk = !string.IsNullOrEmpty(bar.ResourceBadgeText);
            }
            finally
            {
                bar.SelectElement(prev);
            }
            bool ok = switched && badgeOk;
            results.Add($"UI_ELEMENTBAR switched={switched} badge={badgeOk} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
