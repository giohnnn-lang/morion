using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class QuestPointerTests
    {
        // UI_QUESTPOINTER: the edge math puts an off-screen goal on the inset screen edge with the arrow turned
        // toward it (right of screen -> right edge, arrow -90 deg; behind the camera -> mirrored); the live goal
        // follows the quest (the quest villager when there is a quest to pick up or report, a living monster of
        // the hunted kind during a hunt); when the goal is off-screen or far the pointer shows with
        // "name Nm", when near and on screen it hides.
        [AddonSelfTest]
        static IEnumerator PointerTest(List<string> results)
        {
            var L = UiSkin.Look;
            Vector2 scr = new Vector2(1920f, 1080f);
            var right = QuestPointer.EdgePoint(new Vector3(3000f, 540f, 10f), scr, 70f, out float angR);
            var back = QuestPointer.EdgePoint(new Vector3(3000f, 540f, -10f), scr, 70f, out float angB);
            var corner = QuestPointer.EdgePoint(new Vector3(-5000f, -5000f, 10f), scr, 70f, out _);
            bool math = Mathf.Abs(right.x - 1850f) < 0.5f && Mathf.Abs(right.y - 540f) < 0.5f && Mathf.Abs(Mathf.DeltaAngle(angR, -90f)) < 0.5f
                        && Mathf.Abs(back.x - 70f) < 0.5f && Mathf.Abs(Mathf.DeltaAngle(angB, 90f)) < 0.5f
                        && corner.x >= 69.5f && corner.y >= 69.5f && (Mathf.Abs(corner.x - 70f) < 0.5f || Mathf.Abs(corner.y - 70f) < 0.5f);
            if (!L.QuestPointerEnabled) { results.Add($"UI_QUESTPOINTER off in profile math={math} {(math ? "PASS" : "FAIL")}"); yield break; }
            var qp = QuestPointer.Instance;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var giver = Object.FindFirstObjectByType<QuestGiver>();
            var cam = UnityEngine.Camera.main;
            if (qp == null || ctl == null || giver == null || cam == null || MenuState.AnyOpen)
            { results.Add($"UI_QUESTPOINTER math={math} live skipped (no pointer/heroine/quest/camera or a menu is open) {(math ? "PASS" : "FAIL")}"); yield break; }

            qp.RescanForTest();
            float t = 0f;
            while (t < Mathf.Max(0.5f, L.QuestPointerFade * 3f)) { t += Time.unscaledDeltaTime; yield return null; }
            var mode = qp.CurrentMode;
            string st = giver.QuestState;
            bool modeOk = (st == "NotAccepted" || st == "Ready") ? mode == QuestPointer.Mode.Talk && qp.Goal == giver.transform
                        : st == "Active" ? mode == QuestPointer.Mode.Hunt || mode == QuestPointer.Mode.None
                        : mode == QuestPointer.Mode.None;
            bool visOk = true; string why = "";
            if (qp.Goal != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(qp.Goal.position + Vector3.up * 1.5f);
                float dist = Vector3.Distance(ctl.transform.position, qp.Goal.position);
                bool clearlyOff = sp.z < 0f || sp.x < -50f || sp.x > Screen.width + 50f || sp.y < -50f || sp.y > Screen.height + 50f;
                bool clearlyNearOn = !clearlyOff && dist < L.QuestPointerNear - 1f && sp.x > Screen.width * 0.2f && sp.x < Screen.width * 0.8f && sp.y > Screen.height * 0.2f && sp.y < Screen.height * 0.8f;
                bool labelOk = qp.LabelText.EndsWith("m") && qp.LabelText.Length > 2;
                if ((clearlyOff || dist > L.QuestPointerNear + 1f) && (!qp.Visible || !labelOk)) { visOk = false; why = " (should show)"; }
                if (clearlyNearOn && qp.Alpha > 0.5f) { visOk = false; why = " (should hide)"; }
                if (clearlyOff && !qp.OnEdge) { visOk = false; why = " (should sit on the edge)"; }
            }
            bool ok = math && modeOk && visOk;
            results.Add($"UI_QUESTPOINTER math={math} quest={st} mode={mode} goal={(qp.Goal != null ? qp.Goal.name : "none")} visible={qp.Visible} edge={qp.OnEdge} label='{qp.LabelText}'{why} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
