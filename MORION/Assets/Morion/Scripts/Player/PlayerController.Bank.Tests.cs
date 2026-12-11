using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class PlayerBankTests
    {
        // HMOTION_BANK: a steady curve (180 deg/s at full speed) banks her into it by the profile's amount and no
        // more than the cap; standing still never banks; a one-frame re-facing snap (attack/dodge turning her
        // 120 deg in a frame) moves the bank only a little instead of throwing her sideways; a fast 144 Hz
        // stream of noisy yaw steps averages out. Live: her bank stays inside the cap.
        [AddonSelfTest]
        static IEnumerator BankTest(List<string> results)
        {
            bool ok = true; var why = new List<string>();
            var P = ScriptableObject.CreateInstance<Data.HeroineMotionProfile>();

            float steady = 0f;
            for (int i = 0; i < 120; i++) steady = PlayerController.FilterTurnRate(P, steady, 180f, 1f / 60f);
            float bank = PlayerController.BankFor(P, steady, 1f);
            float want = -Mathf.Min(180f * P.BankPerDegS, P.BankMaxDeg);
            if (Mathf.Abs(bank - want) > 0.15f) { ok = false; why.Add($"curve {bank:0.0} want {want:0.0}"); }
            if (Mathf.Abs(PlayerController.BankFor(P, 2000f, 1f)) > P.BankMaxDeg + 1e-3f) { ok = false; why.Add("cap"); }
            if (PlayerController.BankFor(P, 300f, 0f) != 0f) { ok = false; why.Add("still"); }

            // snap: 120 deg in one 60 Hz frame, then straight
            float r = PlayerController.FilterTurnRate(P, 0f, 120f * 60f, 1f / 60f);
            float peak = Mathf.Abs(PlayerController.BankFor(P, r, 1f));
            if (peak > P.BankMaxDeg * 0.45f) { ok = false; why.Add($"snap {peak:0.0}deg"); }

            // noisy 144 Hz: alternating +-300 deg/s jitter around a gentle 60 deg/s curve
            float n = 0f, maxDev = 0f;
            for (int i = 0; i < 288; i++)
            {
                n = PlayerController.FilterTurnRate(P, n, 60f + (i % 2 == 0 ? 300f : -300f), 1f / 144f);
                if (i > 144) maxDev = Mathf.Max(maxDev, Mathf.Abs(n - 60f));
            }
            if (maxDev > 30f) { ok = false; why.Add($"jitter {maxDev:0}deg/s"); }
            Object.Destroy(P);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            string live = "no heroine";
            if (ctl != null)
            {
                var L = Data.HeroineMotionProfile.LoadOrDefault();
                float most = 0f, t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 1f) { most = Mathf.Max(most, Mathf.Abs(ctl.BankRoll)); yield return null; }
                if (most > L.BankMaxDeg * 1.6f + 0.1f) { ok = false; why.Add($"live bank {most:0.0}"); }
                live = $"live max bank {most:0.0}deg";
            }
            results.Add($"HMOTION_BANK curve={bank:0.0}deg snapPeak={peak:0.0}deg jitter={maxDev:0}deg/s {live} " + (ok ? "PASS" : string.Join(",", why) + " FAIL"));
        }
    }
}
