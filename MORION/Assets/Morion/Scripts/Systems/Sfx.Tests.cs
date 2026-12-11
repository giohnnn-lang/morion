using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;

namespace Morion.Systems
{
    public static class SfxTests
    {
        // SFX_PASS: every new sound synthesizes non-silent and short enough for its job (a step or a swing that
        // rang on would smear); a swing plays when she attacks and a whoosh when she dodges; two steps in the same
        // instant play once; a burst of sounds never grows past the voice limit.
        [AddonSelfTest]
        static IEnumerator SfxPassTest(List<string> results)
        {
            Sfx.EnsureClips();
            string[] names = { "hit", "crit", "kill", "swing", "dodge", "step", "land", "ui_click", "ui_open", "ui_deny", "buy" };
            bool clips = true;
            foreach (var n in names) clips &= Sfx.Peak(n) > 0.05f && Sfx.Length(n) > 0.02f;
            bool short_ = Sfx.Length("step") <= 0.12f && Sfx.Length("swing") <= 0.2f && Sfx.Length("ui_click") <= 0.08f;

            bool swung = true, dodged = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null)
            {
                float t0 = Time.realtimeSinceStartup;
                while ((ctl.AttackCooldownRemaining > 0f || ctl.IsDodging) && Time.realtimeSinceStartup - t0 < 2f) yield return null;
                int s0 = Sfx.PlayCount("swing");
                ctl.QueueAttack();
                t0 = Time.realtimeSinceStartup;
                while (Sfx.PlayCount("swing") == s0 && Time.realtimeSinceStartup - t0 < 0.6f) yield return null;
                swung = Sfx.PlayCount("swing") > s0;

                t0 = Time.realtimeSinceStartup;
                while ((ctl.DodgeCooldownRemaining > 0f || ctl.IsDodging) && Time.realtimeSinceStartup - t0 < 2f) yield return null;
                int d0 = Sfx.PlayCount("dodge");
                ctl.QueueDodge(ctl.transform.forward);
                t0 = Time.realtimeSinceStartup;
                while (Sfx.PlayCount("dodge") == d0 && Time.realtimeSinceStartup - t0 < 0.6f) yield return null;
                dodged = Sfx.PlayCount("dodge") > d0;
            }

            yield return null;
            float wait = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - wait < Sfx.Profile.StepMinGap + 0.05f) yield return null;
            int st0 = Sfx.PlayCount("step");
            Sfx.PlayStep(0, 2f); Sfx.PlayStep(1, 2f);
            bool stepGap = Sfx.PlayCount("step") == st0 + 1;

            for (int i = 0; i < 16; i++) Sfx.PlayUiClick();
            bool voices = Sfx.VoiceCount <= Mathf.Clamp(Sfx.Profile.Voices, 1, 32);

            bool ok = clips && short_ && swung && dodged && stepGap && voices;
            results.Add($"SFX_PASS clips={clips} short={short_} swing={swung} dodge={dodged} stepGap={stepGap} voices={Sfx.VoiceCount} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
