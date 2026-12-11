using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class RestoreFxTests
    {
        // LOOK_RESTORE: a red potion on a hurt heroine sends up its sparkles, spreads a ring that grows and goes,
        // shows a green "+N" for the HP she got back and plays the potion sound; a blue potion shows "+N MP";
        // a heal on a monster shows nothing. Her HP, MP and potion counts are put back afterwards.
        [AddonSelfTest]
        static IEnumerator RestoreFxTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.RestoreFxEnabled) { results.Add("LOOK_RESTORE off in profile PASS"); yield break; }
            if (RestoreFx.Instance == null) new GameObject("RestoreFx").AddComponent<RestoreFx>();
            yield return null;
            var fx = RestoreFx.Instance;
            var pc = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            var body = pc != null ? pc.GetComponent<Combatant>() : null;
            if (fx == null || pc == null || body == null || pc.State == null) { results.Add("LOOK_RESTORE no fx or heroine FAIL"); yield break; }
            fx.ClearForTest();

            var st = pc.State;
            float hp0 = body.HP, mp0 = st.CurrentMP; int red0 = st.RedPotions, blue0 = st.BluePotions;
            var stats = st.ComputeStats();

            // red potion on a hurt heroine
            st.RedPotions = 1;
            body.SetHealth(Mathf.Max(1f, body.MaxHP * 0.3f), body.MaxHP);
            int f0 = fx.Fountains, n0 = fx.Numbers, s0 = Sfx.PlayCount("potion");
            bool used = pc.UsePotion(true);
            bool fountain = used && fx.Fountains == f0 + 1 && (fx.LastSparkles == Mathf.Max(0, L.RestoreSparkles) || HitFeedback.Instance == null);
            bool healNum = fx.Numbers == n0 + 1 && fx.LastKind == DamageNumber.NumberKind.Heal && fx.LastText.StartsWith("+");
            bool sound = Sfx.PlayCount("potion") == s0 + 1;

            // the ring grows, then is gone
            float r0 = fx.ActiveRings > 0 ? fx.RingRadius(0) : 0f, rMax = r0;
            bool hadRing = fx.ActiveRings > 0;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < L.RestoreRingSeconds + 0.5f && fx.ActiveRings > 0) { rMax = Mathf.Max(rMax, fx.RingRadius(0)); yield return null; }
            bool ring = hadRing && rMax > r0 + 0.1f && fx.ActiveRings == 0;

            // blue potion with mana missing
            st.BluePotions = 1;
            st.CurrentMP = 0f;
            int n1 = fx.Numbers;
            bool usedBlue = pc.UsePotion(false);
            bool manaNum = usedBlue && fx.Numbers == n1 + 1 && fx.LastKind == DamageNumber.NumberKind.Mana && fx.LastText.EndsWith("MP");

            // a monster being healed shows nothing
            bool monsterQuiet = true;
            foreach (var c in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None))
                if (!c.IsPlayer && !c.IsDead) { int n2 = fx.Numbers; fx.OnHealed(c, 10f); monsterQuiet = fx.Numbers == n2; break; }

            // put everything back
            body.SetHealth(Mathf.Clamp(hp0, 1f, body.MaxHP), body.MaxHP);
            st.CurrentHP = body.HP;
            st.CurrentMP = Mathf.Min(mp0, stats.MaxMP);
            st.RedPotions = red0; st.BluePotions = blue0;
            fx.ClearForTest();

            bool ok = fountain && healNum && sound && ring && manaNum && monsterQuiet;
            results.Add($"LOOK_RESTORE fountain={fountain} sparkles={fx.LastSparkles} heal={healNum} sound={sound} ring={ring}({r0:0.00}->{rMax:0.00}m) mana={manaNum} monsterQuiet={monsterQuiet} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
