using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion
{
    public static class SpeechBubbleTests
    {
        // LOOK_SPEECH: a villager's line shows in a bubble above their head on screen, typed out (part of it
        // first, all of it later), a queued line waits its turn, and the bubble fades away after its time.
        // Runs on a stand-in object in front of the camera so no villager's real talk is disturbed.
        [AddonSelfTest]
        static IEnumerator SpeechTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.SpeechEnabled) { results.Add("LOOK_SPEECH off in profile PASS"); yield break; }
            var cam = UnityEngine.Camera.main;
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (cam == null || ctl == null) { results.Add("LOOK_SPEECH no camera/heroine (skipped) PASS"); yield break; }

            var speaker = new GameObject("SpeechTestVillager").transform;
            speaker.position = ctl.transform.position + ctl.transform.right * 1.5f;
            const string line = "오늘은 숲이 조용하네요. 조심히 다녀와요!";
            SpeechBubble.Say(speaker, "테스트", line);
            SpeechBubble.Say(speaker, "테스트", "또 봐요!", queue: true);
            yield return null; yield return null; yield return null;
            var sb = SpeechBubble.Instance;
            if (sb == null) { Object.Destroy(speaker.gameObject); results.Add("LOOK_SPEECH no bubble system FAIL"); yield break; }
            bool exists = sb.TryGet(speaker, out var shown, out var full, out _, out var screen, out var pending);
            bool typing = exists && shown.Length > 0 && shown.Length < full.Length;
            Vector3 head = cam.WorldToScreenPoint(speaker.position);
            bool above = !(head.z > 0.1f) || screen.y > head.y;
            bool queued = pending == 1;

            // The bubble's clock counts at most 0.05 s a frame, so on a slow (headless) run it falls behind real
            // time: wait for the line itself, with a generous real-time cap, rather than for its nominal time.
            float typeTime = line.Length / Mathf.Max(1f, L.SpeechCharsPerSec);
            float t0 = Time.realtimeSinceStartup;
            float alpha = 0f;
            while (Time.realtimeSinceStartup - t0 < (typeTime + 0.3f) * 4f + 2f)
            {
                yield return null;
                if (sb.TryGet(speaker, out shown, out full, out alpha, out _, out _) && shown == line) break;
            }
            for (int i = 0; i < 3; i++) yield return null;   // let it settle fully opaque
            sb.TryGet(speaker, out shown, out full, out alpha, out _, out _);
            bool typed = shown == line;
            bool seen = alpha > 0.9f || !(head.z > 0.1f) || Morion.MenuState.AnyOpen;

            // first line ends, the queued one takes its place, then everything fades
            float hold = L.SpeechHoldBase + L.SpeechHoldPerChar * line.Length + L.SpeechFade + 0.4f;
            t0 = Time.realtimeSinceStartup;
            bool second = false;
            while (Time.realtimeSinceStartup - t0 < hold * 3f + 4f)   // same slow-clock allowance
            {
                bool on = sb.TryGet(speaker, out _, out full, out _, out _, out _);
                if (on && full == "또 봐요!") second = true;
                if (!on && second) break;
                yield return null;
            }
            bool gone = !sb.TryGet(speaker, out _, out _, out _, out _, out _);
            Object.Destroy(speaker.gameObject);

            bool ok = exists && typing && above && queued && typed && seen && second && gone;
            results.Add($"LOOK_SPEECH shown={exists} typing={typing} above={above} queued={queued} typed={typed} visible={seen} next={second} faded={gone} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
