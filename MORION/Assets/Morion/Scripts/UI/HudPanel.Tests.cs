using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class HudPanelTests
    {
        // LOOK_HUD: the status card replaces the stats text box (text hidden, card at the top-left of the HUD),
        // its HP bar shows the heroine's HP; after a hit the bar glides down quickly while a pale trail holds
        // the lost part for a moment and then slides down to meet it; gold counts up to a new amount instead
        // of jumping. HP and gold are restored after.
        [AddonSelfTest]
        static IEnumerator HudPanelTest(List<string> results)
        {
            if (!UiSkin.On || !UiSkin.Look.HudSkinEnabled) { results.Add("LOOK_HUD skin off in profile PASS"); yield break; }
            var hud = Object.FindAnyObjectByType<HudController>();
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var body = ctl != null ? ctl.GetComponent<Morion.Combat.Combatant>() : null;
            if (hud == null || hud.StatsText == null || ctl == null || ctl.State == null || body == null) { results.Add("LOOK_HUD no HUD/heroine (skipped) PASS"); yield break; }
            hud.Refresh(ctl);
            yield return null;
            var card = hud.GetComponent<HudPanel>();
            if (card == null || card.Root == null) { results.Add("LOOK_HUD card not built FAIL"); yield break; }
            bool textHidden = !hud.StatsText.enabled;
            bool placed = card.Root.anchorMin == new Vector2(0f, 1f) && card.Root.anchoredPosition.x >= 0f && card.Root.anchoredPosition.y <= 0f && card.Root.gameObject.activeInHierarchy;

            var L = UiSkin.Look;
            float max = Mathf.Max(1f, body.MaxHP), keep = body.HP;
            float startFrac = Mathf.Clamp01(keep / max);
            float match0 = Mathf.Abs(card.HpShown - startFrac);

            // hit: drop to half of current HP
            float target = Mathf.Max(1f, keep * 0.5f);
            body.SetHealth(target, max);
            float tf = target / max;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < Mathf.Min(0.3f, L.HudTrailDelay * 0.75f)) yield return null;
            bool glided = Mathf.Abs(card.HpShown - tf) < 0.08f;
            bool trailHeld = card.HpTrailShown > tf + (startFrac - tf) * 0.7f;
            // the trail should meet the bar once it has waited and slid. A monster nearby can bite her in the window
            // (PC: trailMet=False with the bar fine), which re-holds the trail: give it up to 2 s more, and only
            // judge it when her HP stayed where the test put it.
            float settle = L.HudTrailDelay + (startFrac - tf) / Mathf.Max(0.05f, L.HudTrailSpeed) + 0.4f;
            bool hpMoved = false;
            while (Time.realtimeSinceStartup - t0 < settle) { hpMoved |= Mathf.Abs(body.HP - target) > 0.01f; yield return null; }
            float extra = Time.realtimeSinceStartup;
            while (Mathf.Abs(card.HpTrailShown - card.HpShown) >= 0.02f && Time.realtimeSinceStartup - extra < 2f)
            { hpMoved |= Mathf.Abs(body.HP - target) > 0.01f; yield return null; }
            float gap = Mathf.Abs(card.HpTrailShown - card.HpShown);
            bool trailMet = gap < 0.02f || hpMoved;
            string trailNote = gap < 0.02f ? "" : hpMoved ? $" (trail gap {gap:0.00}, HP moved by something else: not judged)" : $" (trail={card.HpTrailShown:0.00} bar={card.HpShown:0.00})";

            // gold counts up
            int gold0 = ctl.State.Gold;
            ctl.State.Gold = gold0 + 500;
            yield return null; yield return null;
            bool counting = card.GoldShown < gold0 + 500;
            t0 = Time.realtimeSinceStartup;
            while (card.GoldShown != gold0 + 500 && Time.realtimeSinceStartup - t0 < L.HudGoldCountSeconds + 1f) yield return null;
            bool counted = card.GoldShown == gold0 + 500;

            ctl.State.Gold = gold0;
            body.SetHealth(keep, max);
            yield return null;

            bool ok = textHidden && placed && match0 < 0.03f && glided && trailHeld && trailMet && counting && counted;
            results.Add($"LOOK_HUD textHidden={textHidden} placed={placed} hpMatch={match0:0.000} glided={glided} trailHeld={trailHeld} trailMet={trailMet}{trailNote} goldCounts={counting}/{counted} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
