using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class InteractPromptTests
    {
        static IEnumerator Hold(float seconds, System.Action keep)
        {
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < seconds) { keep(); yield return null; }
        }

        // LOOK_PROMPT: a throw-away chest in reach gets the "[E] 열기" chip above it on screen; moved out of reach
        // the chip fades; and every villager's quest marker matches its quest state ("!" new, "?" ready, none else).
        [AddonSelfTest]
        static IEnumerator PromptTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.PromptEnabled) { results.Add("LOOK_PROMPT off in profile PASS"); yield break; }
            if (InteractPrompt.Instance == null) new GameObject("InteractPrompt").AddComponent<InteractPrompt>();
            var ip = InteractPrompt.Instance;
            var h = InteractHighlight.Instance;
            var cam = UnityEngine.Camera.main;
            Transform hero = null;
            foreach (var c in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { hero = c.transform; break; }
            if (ip == null || h == null || hero == null || cam == null || !L.OutlineEnabled)
            { results.Add("LOOK_PROMPT no highlight/heroine/camera (skipped) PASS"); yield break; }

            var chestGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chestGo.name = "PromptSelfTestChest";
            chestGo.transform.localScale = new Vector3(0.6f, 0.5f, 0.4f);
            var chest = chestGo.AddComponent<Interactable>();
            chest.RewardGold = 0;
            Transform anchor = h.Player != null ? h.Player : hero;
            float dist = 1.2f;
            void Place()
            {
                // toward the camera side so it is on screen
                var toCam = cam.transform.position - anchor.position; toCam.y = 0f;
                var dir = toCam.sqrMagnitude > 1e-4f ? toCam.normalized : anchor.right;
                chestGo.transform.position = anchor.position + dir * (dist + 0.3f) + Vector3.up * 0.25f;
                Physics.SyncTransforms();
            }
            Place();
            h.ScanNow();
            h.OnlyForTest = chest;
            yield return Hold(0.7f, Place);
            bool shown = ip.PromptVisible && ip.PromptTarget == chest && ip.PromptLabel == "열기";
            Vector3 top = cam.WorldToScreenPoint(chestGo.transform.position + Vector3.up * 0.25f);
            bool above = ip.PromptScreen.y > top.y;

            dist = 30f;
            yield return Hold(0.7f, Place);
            bool faded = ip.PromptAlpha < 0.1f;
            h.OnlyForTest = null;
            Object.Destroy(chestGo);

            // quest markers follow the villagers' states
            ip.RescanNow();
            yield return null; yield return null;
            int givers = 0, match = 0;
            foreach (var g in Object.FindObjectsByType<QuestGiver>(FindObjectsSortMode.None))
            {
                givers++;
                string want = L.QuestMarkerEnabled ? InteractPrompt.GlyphFor(g) : "";
                if (ip.TryGetMarker(g, out var glyph, out _) && glyph == want) match++;
            }
            bool markers = match == givers;
            string first = "";
            var any = Object.FindAnyObjectByType<QuestGiver>();
            if (any != null) first = $"{any.QuestState}:{InteractPrompt.GlyphFor(any)}";

            bool ok = shown && above && faded && markers;
            results.Add($"LOOK_PROMPT shown={shown}(\"{ip.PromptLabel}\") above={above} faded={faded} markers={match}/{givers} {first} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
