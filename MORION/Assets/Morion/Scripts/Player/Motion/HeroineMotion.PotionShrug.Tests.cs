using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class PotionShrugTests
    {
        // HMOTION_POTIONSHRUG: rules (the head shake is 0 at both ends and swings both ways; the shoulder lift rises by
        // 0.25, holds and is gone by 0.9). Hook: reaching for a red potion with none left is refused, counted and starts
        // a shrug (her potion count is put back). Live "none left": the head turns both ways close to its full shake,
        // shoulders rise and the head droops, over by its length. Live "already full": a smaller shake and shrug and no
        // droop. No heroine, shrug off or time paused: the live parts are reported, not judged.
        [AddonSelfTest]
        static IEnumerator PotionShrugTest(List<string> results)
        {
            bool rule = HeroineMotion.PotionShrugShake(0f, 2f) == 0f && HeroineMotion.PotionShrugShake(1f, 2f) == 0f
                        && Mathf.Abs(HeroineMotion.PotionShrugShake(0.125f, 2f) - 0.38268f) < 2e-3f
                        && HeroineMotion.PotionShrugShake(0.375f, 2f) < -0.9f
                        && HeroineMotion.PotionShrugLift(0f) == 0f && HeroineMotion.PotionShrugLift(0.4f) == 1f && HeroineMotion.PotionShrugLift(0.95f) == 0f
                        && HeroineMotion.PotionShrugLift(0.1f) > 0f && HeroineMotion.PotionShrugLift(0.1f) < 1f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.PotionShrugEnabled || Time.timeScale < 0.05f || ctl.State == null)
            {
                results.Add($"HMOTION_POTIONSHRUG no heroine/shrug off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            float len = Mathf.Max(0.1f, P.PotionShrugSeconds);
            bool hooked = false, overE = false, overF = false;
            float hi = 0f, lo = 0f, sh = 0f, droop = 0f, fHi = 0f, fSh = 0f, fDroop = 0f;
            int red0 = ctl.State.RedPotions;
            try
            {
                yield return null;   // the motion hooks itself on its first step
                m.PotionShrugClearForTest();
                int s0 = m.PotionShrugs, r0 = ctl.PotionRefusals;
                ctl.State.RedPotions = 0;
                hooked = !ctl.UsePotion(true) && ctl.PotionRefusals == r0 + 1 && m.PotionShrugs == s0 + 1 && m.PotionShrugging;
                ctl.State.RedPotions = red0;

                m.PotionShrugClearForTest();
                m.PotionShrugForTest(ctl, true);
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (m.PotionShrugging && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    yield return null;
                    hi = Mathf.Max(hi, m.PotionShrugYawNow); lo = Mathf.Min(lo, m.PotionShrugYawNow);
                    sh = Mathf.Max(sh, m.PotionShrugShoulderNow); droop = Mathf.Max(droop, m.PotionShrugDroopNow);
                }
                overE = !m.PotionShrugging && Time.time - g <= len + 0.2f;

                m.PotionShrugForTest(ctl, false);
                g = Time.time; r = Time.realtimeSinceStartup;
                while (m.PotionShrugging && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    yield return null;
                    fHi = Mathf.Max(fHi, Mathf.Abs(m.PotionShrugYawNow)); fSh = Mathf.Max(fSh, m.PotionShrugShoulderNow);
                    fDroop = Mathf.Max(fDroop, m.PotionShrugDroopNow);
                }
                overF = !m.PotionShrugging && Time.time - g <= len + 0.2f;
            }
            finally { if (m != null) m.PotionShrugClearForTest(); if (ctl != null && ctl.State != null) ctl.State.RedPotions = red0; }
            float sd = P.PotionShrugShakeDeg, share = Mathf.Clamp01(P.PotionShrugFullShare);
            bool shook = sd <= 0.5f || P.PotionShrugShakes < 1f || (hi > sd * 0.6f && lo < -sd * 0.6f && hi <= sd + 1e-3f && lo >= -sd - 1e-3f);
            bool shrugged = P.PotionShrugShoulderDeg <= 0.5f || (sh > P.PotionShrugShoulderDeg * 0.9f && sh <= P.PotionShrugShoulderDeg + 1e-3f);
            bool drooped = P.PotionShrugDroopDeg <= 0.5f || (droop > P.PotionShrugDroopDeg * 0.9f && droop <= P.PotionShrugDroopDeg + 1e-3f);
            bool lighter = fDroop == 0f && fSh <= P.PotionShrugShoulderDeg * share + 1e-3f && fHi <= sd * share + 1e-3f;
            bool ok = rule && hooked && shook && shrugged && drooped && overE && lighter && overF;
            results.Add($"HMOTION_POTIONSHRUG rule={rule} hooked={hooked} shook={shook}({lo:0.0}..{hi:0.0}) shrugged={shrugged}({sh:0.0}) drooped={drooped}({droop:0.0}) over={overE} lighter={lighter}({fHi:0.0}/{fSh:0.0}) overFull={overF} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
