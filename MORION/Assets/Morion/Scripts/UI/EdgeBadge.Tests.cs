using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class EdgeBadgeTests
    {
        // UI_EDGEBADGE: rules (none with no edge, the one with time left otherwise; it sits above the parry slot).
        // Live, with the hotbar up: an ember edge started by the test shows the badge nearly full in ember and pops it;
        // switched to frost it shows frost; with both cleared it hides. Her edges are cleared after.
        [AddonSelfTest]
        static IEnumerator EdgeBadgeTest(List<string> results)
        {
            bool kind = EdgeBadge.EdgeKind(0f, 0f) == EdgeBadge.None && EdgeBadge.EdgeKind(2f, 0f) == EdgeBadge.Frost
                        && EdgeBadge.EdgeKind(0f, 1f) == EdgeBadge.Ember && EdgeBadge.EdgeKind(1f, 3f) == EdgeBadge.Ember;
            bool place = Mathf.Abs(EdgeBadge.BadgeY(2f, 46f, 6f, 28f) - 45f) < 1e-4f;
            bool rules = kind && place;

            string live = "(not judged)"; bool liveOk = true;
            var L = UiSkin.Look;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var badge = EdgeBadge.Instance;
            float w0 = Time.realtimeSinceStartup;
            while (badge != null && !badge.Attached && Time.realtimeSinceStartup - w0 < 2.5f) yield return null;
            var D = Morion.Combat.MonsterAI.Feel;
            if (!L.EdgeBadgeEnabled || ctl == null || badge == null || !badge.Attached) live = "(not judged: no hotbar or heroine)";
            else if (MenuState.AnyOpen) live = "(not judged: a menu is open)";
            else if (D == null || !D.EmberEdgeEnabled || !D.FrostEdgeEnabled) live = "(not judged: edges off in data)";
            else
            {
                try
                {
                    ctl.FrostEdgeClearForTest(); ctl.EmberEdgeClearForTest();
                    yield return null; yield return null;
                    int p0 = badge.Pops;
                    ctl.BeginEmberEdge();
                    yield return null; yield return null;
                    bool ember = badge.Shown == EdgeBadge.Ember && badge.FillShown > 0.8f && badge.Pops == p0 + 1;
                    ctl.BeginFrostEdge();
                    yield return null; yield return null;
                    bool frost = badge.Shown == EdgeBadge.Frost && badge.FillShown > 0.8f;
                    ctl.FrostEdgeClearForTest(); ctl.EmberEdgeClearForTest();
                    yield return null; yield return null;
                    bool hidden = badge.Shown == EdgeBadge.None;
                    liveOk = ember && frost && hidden;
                    live = $"ember={ember} frost={frost} hidden={hidden}";
                }
                finally
                {
                    ctl.FrostEdgeClearForTest(); ctl.EmberEdgeClearForTest();
                }
            }
            bool ok = rules && liveOk;
            results.Add($"UI_EDGEBADGE kind={kind} place={place} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
