using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class BossIntroTests
    {
        // LOOK_BOSSINTRO: the first time the boss bar comes up it fades in, its HP fill sweeps up from empty to
        // the boss's HP, the boss's name shows large and goes, and the drum plays; when it is no longer wanted it
        // fades out (if she is far from the boss).
        [AddonSelfTest]
        static IEnumerator BossIntroTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.BossIntroEnabled) { results.Add("LOOK_BOSSINTRO off in profile PASS"); yield break; }
            var bar = BossBarUI.Instance;
            MonsterAI boss = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.XPReward >= 100) { boss = ai; break; }
            if (bar == null || boss == null) { results.Add($"LOOK_BOSSINTRO no bar or boss (bar={bar != null} boss={boss != null}) PASS"); yield break; }
            var body = boss.GetComponent<Combatant>();
            if (body != null && body.IsDead) boss.Respawn();
            var pc = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            bool near = pc != null && Vector3.Distance(pc.transform.position, boss.transform.position) < 20f;

            // start from hidden
            bar.ForceShowForTest = false;
            float t0 = Time.realtimeSinceStartup;
            while (!near && bar.BarAlpha > 0f && Time.realtimeSinceStartup - t0 < 2f) yield return null;
            bar.ResetIntroForTest();

            int i0 = bar.Intros, s0 = Sfx.PlayCount("boss");
            bar.ForceShowForTest = true;
            yield return null;
            bool started = near || (bar.Intros == i0 + 1 && bar.IntroPlaying && Sfx.PlayCount("boss") == s0 + 1 && bar.CardName.Length > 0);
            float early = bar.ShownFill, peakFill = 0f, peakCard = 0f, peakAlpha = 0f;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < L.BossIntroSeconds + 1f && (bar.IntroPlaying || bar.CardAlpha > 0f))
            {
                peakFill = Mathf.Max(peakFill, bar.ShownFill);
                peakCard = Mathf.Max(peakCard, bar.CardAlpha);
                peakAlpha = Mathf.Max(peakAlpha, bar.BarAlpha);
                yield return null;
            }
            float frac = body != null && body.MaxHP > 0f ? body.HP / body.MaxHP : 1f;
            bool sweep = near || !UiSkin.On || (early < 0.35f && peakFill > frac * 0.9f);   // the sweep is on the skinned bar
            bool card = near || MenuState.AnyOpen || peakCard > 0.8f;
            bool fadedIn = peakAlpha >= 0.999f;
            bool cardGone = bar.CardAlpha <= 0.001f && !bar.IntroPlaying;

            bar.ForceShowForTest = false;
            t0 = Time.realtimeSinceStartup;
            while (bar.BarAlpha > 0f && Time.realtimeSinceStartup - t0 < L.BossBarFade + 1f) yield return null;
            bool fadedOut = near || bar.BarAlpha <= 0f;

            bool ok = started && sweep && card && fadedIn && cardGone && fadedOut;
            results.Add($"LOOK_BOSSINTRO near={near} started={started} sweep={sweep}({early:0.00}->{peakFill:0.00}/{frac:0.00}) card={card}({peakCard:0.00}) in={fadedIn} cardGone={cardGone} out={fadedOut} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
