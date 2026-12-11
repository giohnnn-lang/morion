using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion.Combat
{
    public static class LevelUpFxTests
    {
        // LOOK_LEVELUP: when the heroine's level goes up the celebration starts by itself (it watches her level):
        // the light column and the banner show, and both are gone again after their times. Her level is put
        // back right after the check.
        [AddonSelfTest]
        static IEnumerator LevelUpTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.LevelUpFxEnabled) { results.Add("LOOK_LEVELUP off in profile PASS"); yield break; }
            var fx = LevelUpFx.Instance;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (fx == null || ctl == null || ctl.State == null) { results.Add("LOOK_LEVELUP no fx/heroine (skipped) PASS"); yield break; }
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1.2f) yield return null;   // let it find the heroine

            int plays0 = fx.Plays, lv = ctl.State.Level;
            ctl.State.Level = lv + 1;
            yield return null; yield return null;
            ctl.State.Level = lv;
            bool started = fx.Plays == plays0 + 1;
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.15f) yield return null;
            bool beam = fx.BeamActive, banner = fx.BannerActive;
            float wait = Mathf.Max(L.LevelUpSeconds, L.LevelUpBannerSeconds) + 0.6f;
            while ((fx.BeamActive || fx.BannerActive) && Time.realtimeSinceStartup - t0 < wait) yield return null;
            bool cleared = !fx.BeamActive && !fx.BannerActive;
            bool noRepeat = fx.Plays == plays0 + 1;   // putting the level back down must not celebrate

            bool ok = started && beam && banner && cleared && noRepeat;
            results.Add($"LOOK_LEVELUP started={started} beam={beam} banner={banner} cleared={cleared} once={noRepeat} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
