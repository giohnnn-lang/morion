using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;

namespace Morion.Systems
{
    public static class InteractHighlightTests
    {
        // The rim fades on real time (1/OutlineFade s), so each stage waits real time; the heroine may be moving
        // during the self-test run, so the chest is kept at its distance from her every frame while we wait.
        static IEnumerator Hold(float seconds, System.Action keep)
        {
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < seconds) { keep(); yield return null; }
        }

        // LOOK_OUTLINE: a throw-away unopened chest 1.5 m from the heroine gets the full white rim (fades in
        // above 0.8); moved 3.5 m away it drops to the faint hint; moved 30 m away or opened, the rim fades out.
        [AddonSelfTest]
        static IEnumerator OutlineTest(List<string> results)
        {
            var look = LookDirector.Instance != null ? LookDirector.Instance.Data : Data.LookProfile.LoadOrDefault();
            var h = InteractHighlight.Instance;
            if (!look.OutlineEnabled) { results.Add("LOOK_OUTLINE off in profile PASS"); yield break; }
            if (h == null) { results.Add("LOOK_OUTLINE no InteractHighlight FAIL"); yield break; }
            Transform hero = null;
            foreach (var c in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { hero = c.transform; break; }
            if (hero == null) { results.Add("LOOK_OUTLINE no heroine (skipped) PASS"); yield break; }

            var chestGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chestGo.name = "OutlineSelfTestChest";
            chestGo.transform.localScale = new Vector3(0.6f, 0.5f, 0.4f);
            var chest = chestGo.AddComponent<Interactable>();
            chest.RewardGold = 0;
            h.ScanNow();
            Transform anchor = h.Player != null ? h.Player : hero;   // place from the transform the rim measures from
            Vector3 side = anchor.right;
            float dist = 0f;
            void Place(float meters)
            {
                dist = meters;
                chestGo.transform.position = anchor.position + side * (meters + 0.3f) + Vector3.up * 0.25f;
                Physics.SyncTransforms();   // ClosestPoint must see the moved collider without waiting for a physics step
            }

            Place(1.2f);
            h.ScanNow();
            h.OnlyForTest = chest;
            yield return Hold(0.8f, () => Place(dist));
            bool nearOk = h.Current == chest && h.Alpha > 0.8f;
            float aNear = h.Alpha;

            Place(3.5f);
            yield return Hold(0.8f, () => Place(dist));
            bool hint = h.Current == chest && Mathf.Abs(h.TargetAlpha - look.OutlineHintAlpha) < 0.01f;
            float aHint = h.Alpha;
            string hintWhy = h.LastSkip.Length > 0 ? h.LastSkip : $"d={h.LastPickDistance:F1}m";
            string who = h.Player == hero ? "same" : h.Player == null ? "none" : $"other {Vector3.Distance(h.Player.position, hero.position):F1}m";

            Place(30f);
            yield return Hold(0.8f, () => Place(dist));
            bool farOk = h.Current != chest;

            Place(1.2f);
            yield return Hold(0.8f, () => Place(dist));
            // mark it opened without granting a reward (Consumed has a private setter)
            bool before = h.Current == chest;
            var prop = typeof(Interactable).GetProperty("Consumed");
            prop.GetSetMethod(true)?.Invoke(chest, new object[] { true });
            yield return Hold(0.8f, () => Place(dist));
            bool openedOk = h.Current != chest;
            h.OnlyForTest = null;
            Object.Destroy(chestGo);

            bool ok = nearOk && hint && farOk && before && openedOk;
            results.Add($"LOOK_OUTLINE near={aNear:F2} hint={aHint:F2}(target {look.OutlineHintAlpha:F2}, {hintWhy}, player={who}) before={(before ? "on" : "off")} far={(farOk ? "off" : "ON")} opened={(openedOk ? "off" : "ON")} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
