using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // WEAPON_RAINFLICK self-test: the count rule (dry throws nothing, full wet throws the count, half wet lands
    // between, the finisher throws more, a hot blade throws none and a warm one fewer), the droplets leave the later
    // part of the arc in order, and each leaves along the swing (across the radius, in the swing's own direction,
    // both ways round). Live: with real droplets on, a wet swing puts its droplets out and a dry one none, and a
    // sweep slash in the rain flings them through CombatFx.
    public static class WeaponSlashRainFlickTests
    {
        [AddonSelfTest]
        static IEnumerator WeaponRainFlickTest(List<string> results)
        {
            const float From = 0.5f, HeatOff = 0.5f, FinMul = 1.6f; const int Count = 8;
            int dry = WeaponSlash.RainFlickCount(0.2f, From, Count, 0f, HeatOff, false, FinMul);
            int full = WeaponSlash.RainFlickCount(1f, From, Count, 0f, HeatOff, false, FinMul);
            int half = WeaponSlash.RainFlickCount(0.75f, From, Count, 0f, HeatOff, false, FinMul);
            int fin = WeaponSlash.RainFlickCount(1f, From, Count, 0f, HeatOff, true, FinMul);
            int hot = WeaponSlash.RainFlickCount(1f, From, Count, 0.8f, HeatOff, false, FinMul);
            int warm = WeaponSlash.RainFlickCount(1f, From, Count, 0.25f, HeatOff, false, FinMul);
            int noHeatRule = WeaponSlash.RainFlickCount(1f, From, Count, 0.9f, 0f, false, FinMul);
            bool counts = dry == 0 && full == Count && half > 0 && half < full && fin > full && hot == 0
                          && warm > 0 && warm < full && noHeatRule == full;

            bool along = true; float prev = -1f;
            for (int i = 0; i < 6; i++)
            {
                float k = WeaponSlash.RainFlickAlong(i, 6, 0.45f);
                if (k < 0.45f - 1e-4f || k > 1f + 1e-4f || k <= prev) along = false;
                prev = k;
            }
            along &= Mathf.Abs(WeaponSlash.RainFlickAlong(5, 6, 0.45f) - 1f) < 1e-4f;

            bool tangent = true;
            foreach (float dir in new[] { 1f, -1f })
                for (int i = 0; i <= 4; i++)
                {
                    float k = 0.1f + 0.2f * i;
                    Vector3 p0 = WeaponSlash.RainFlickLocal(k, 150f, dir, 1.5f);
                    Vector3 p1 = WeaponSlash.RainFlickLocal(k + 0.01f, 150f, dir, 1.5f);
                    Vector3 t = WeaponSlash.RainFlickTangent(k, 150f, dir);
                    bool across = Mathf.Abs(Vector3.Dot(t, p0.normalized)) < 1e-3f && Mathf.Abs(t.magnitude - 1f) < 1e-3f;
                    bool onward = Vector3.Dot(t, p1 - p0) > 0f;
                    if (!across || !onward) tangent = false;
                }
            bool rules = counts && along && tangent;
            string ruleText = $"counts={counts}({dry}/{half}/{full}/{fin} hot={hot} warm={warm}) along={along} tangent={tangent}";

            string live; bool liveOk = true;
            var G = Morion.UiSkin.Look;
            var hm = HitMatter.Instance;
            var root = new GameObject("RainFlickTestRoot").transform;
            root.position = new Vector3(0f, -50f, 0f);
            var owner = new GameObject("RainFlickTestOwner").transform;
            owner.position = new Vector3(0f, -50f, 0f);
            CombatFx made = null;
            try
            {
                if (G == null || !G.RainFlickEnabled || G.RainFlickCount <= 0) live = "rain flick off in profile (not judged)";
                else if (hm == null) live = "no droplet system (not judged)";
                else
                {
                    WeaponSlash.RainFlickWetForTest = 0f;
                    int d0 = hm.RainFlickDrops, s0 = WeaponSlash.RainFlickSwings;
                    WeaponSlash.RainFlick(G, root, 1.5f, 150f, 1f, false, 0f);
                    bool dryNone = hm.RainFlickDrops == d0 && WeaponSlash.RainFlickSwings == s0 && WeaponSlash.RainFlickLastCount == 0;

                    WeaponSlash.RainFlickWetForTest = 1f;
                    WeaponSlash.RainFlick(G, root, 1.5f, 150f, 1f, false, 0f);
                    int n = WeaponSlash.RainFlickLastCount;
                    bool wetOut = n > 0 && hm.RainFlickDrops == d0 + n && WeaponSlash.RainFlickSwings == s0 + 1;

                    string wiring;
                    if (!G.SlashSweepEnabled) wiring = "sweep off (wiring not judged)";
                    else
                    {
                        WeaponSlash.UseOverrideForTest = true; WeaponSlash.OverrideForTest = null;
                        WeaponSlash.HeatForTest = 0f; WeaponSlash.NightForTest = 0f; WeaponSlash.LuckReadyForTest = false;
                        int s1 = WeaponSlash.RainFlickSwings;
                        made = CombatFx.Slash(owner, 0);
                        bool wired = WeaponSlash.RainFlickSwings == s1 + 1 && WeaponSlash.RainFlickLastCount > 0;
                        liveOk &= wired;
                        wiring = $"wired={wired}";
                    }
                    liveOk &= dryNone && wetOut;
                    live = $"dryNone={dryNone} wetOut={wetOut}({n}) {wiring}";
                }
            }
            finally
            {
                WeaponSlash.RainFlickWetForTest = null;
                WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                WeaponSlash.HeatForTest = null; WeaponSlash.NightForTest = null; WeaponSlash.LuckReadyForTest = null;
                if (made != null) Object.Destroy(made.gameObject);
                Object.Destroy(root.gameObject);
                Object.Destroy(owner.gameObject);
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"WEAPON_RAINFLICK {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
