using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class UltimateStrikeTests
    {
        // COMBAT_ULTIMATE: the gauge fills with hits she lands (more for a crit, more for a kill), a little with hits
        // she takes, and stops at full; time eases from normal into slow motion over the first part of the gather and
        // holds; the bloom spreads at its speed and stops at its reach; its light holds while it travels, then fades;
        // petals sit on the bloom's edge. Live (test foes under the map): an empty gauge refuses the cast; a hit fills
        // it a little; a full gauge casts and empties; the gather slows time and shows the ring and the column of
        // light; the bloom strikes the near foe before the farther one, each once, for her attack x the multiplier,
        // leaves a foe beyond its reach alone, shows its petals and clears them, gives time back and does not refill
        // the gauge from its own hits.
        [AddonSelfTest]
        static IEnumerator UltimateTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float g1 = UltimateStrike.Gain(0f, D, false, false, false), gc = UltimateStrike.Gain(0f, D, false, true, false);
            float gk = UltimateStrike.Gain(0f, D, false, false, true), gh = UltimateStrike.Gain(0f, D, true, false, false);
            bool gain = Mathf.Abs(g1 - D.UltGainHit) < 1e-5f && gc > g1 && gk > g1 && gh > 0f && gh < gk
                && UltimateStrike.Gain(0.99f, D, false, true, true) == 1f;
            bool slow = Mathf.Abs(UltimateStrike.SlowAt(0f, 0.25f, 0.25f) - 1f) < 1e-5f && Mathf.Abs(UltimateStrike.SlowAt(0.25f, 0.25f, 0.25f) - 0.25f) < 1e-4f
                && Mathf.Abs(UltimateStrike.SlowAt(1f, 0.25f, 0.25f) - 0.25f) < 1e-4f;
            float last = 2f;
            for (int i = 0; i <= 50; i++) { float s = UltimateStrike.SlowAt(i / 50f, 0.25f, 0.25f); if (s > last + 1e-5f) slow = false; last = s; }
            bool wave = UltimateStrike.WaveRadius(0f, 20f, 7f) == 0f && Mathf.Abs(UltimateStrike.WaveRadius(0.1f, 20f, 7f) - 2f) < 1e-4f
                && UltimateStrike.WaveRadius(5f, 20f, 7f) == 7f;
            bool fade = UltimateStrike.BloomFade(0.2f, 0.35f, 0.5f) == 1f && Mathf.Abs(UltimateStrike.BloomFade(0.6f, 0.35f, 0.5f) - 0.5f) < 1e-4f
                && UltimateStrike.BloomFade(2f, 0.35f, 0.5f) == 0f;
            Vector3 c0 = new Vector3(1f, 2f, 3f);
            bool petal = (UltimateStrike.PetalPoint(c0, 0f, 2f) - new Vector3(1f, 2f, 5f)).magnitude < 1e-4f
                && (UltimateStrike.PetalPoint(c0, 90f, 2f) - new Vector3(3f, 2f, 3f)).magnitude < 1e-4f;
            Object.Destroy(D);
            bool rule = gain && slow && wave && fade && petal;
            string ruleText = $"rule={rule} (gain={gain} slow={slow} wave={wave} fade={fade} petal={petal})";

            var u = UltimateStrike.Instance;
            if (u == null || u.Now != UltimateStrike.Phase.Ready || Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen)
            {
                results.Add($"COMBAT_ULTIMATE {ruleText} (live skipped: no ultimate, busy or paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var hfData = HitFeedback.Instance != null && HitFeedback.Instance.Data != null ? HitFeedback.Instance.Data : null;
            if (hfData != null && !hfData.UltEnabled)
            {
                results.Add($"COMBAT_ULTIMATE {ruleText} (live skipped: off in data) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            float radius = hfData != null ? hfData.UltRadius : 7f, mul = hfData != null ? hfData.UltDamageMul : 6f;
            int petalsWant = hfData != null ? Mathf.Clamp(hfData.UltPetals, 0, 32) : 10;
            float slowWant = hfData != null ? hfData.UltSlowScale : 0.25f, gainHit = hfData != null ? hfData.UltGainHit : 0.06f;

            Vector3 o = new Vector3(760f, -470f, 760f);   // a throwaway spot under the map
            var near = Dummy("UltTestNear", o + new Vector3(1.5f, 0f, 0f));
            var mid = Dummy("UltTestMid", o + new Vector3(0f, 0f, Mathf.Max(2.5f, radius - 1.5f)));
            var far = Dummy("UltTestFar", o + new Vector3(-(radius + 3f), 0f, 0f));
            float keepGauge = u.Gauge;
            bool refused = false, filled = false, cast = false, emptied = false, slowed = false, shown = false, petals = false;
            bool order = false, once = false, dmgOk = false, farSafe = false, cleared = false, timeBack = false, noRefill = false;
            float minScale = 1f, dNear = 0f;
            try
            {
                u.OnlyForTest = new List<Combatant> { near, mid, far };
                u.CenterForTest = o;
                u.AttackForTest = 10f;
                u.SetGaugeForTest(0f);
                int r0 = u.Refused;
                refused = !u.TryCast() && u.Refused == r0 + 1;
                far.TakeDamage(5f, Vector3.forward, 0f, false);
                filled = u.Gauge >= gainHit - 1e-4f && u.Gauge < 0.5f;
                float farHp = far.HP;

                u.SetGaugeForTest(1f);
                cast = u.TryCast();
                emptied = u.Gauge == 0f && u.Now == UltimateStrike.Phase.Gather;
                float t0 = Time.realtimeSinceStartup;
                while (u.Now == UltimateStrike.Phase.Gather && Time.realtimeSinceStartup - t0 < 4f)
                {
                    if (!Morion.PauseMenu.IsOpen) minScale = Mathf.Min(minScale, Time.timeScale);
                    shown |= u.GatherShownForTest;
                    yield return null;
                }
                slowed = minScale <= slowWant + 0.05f;
                petals = u.Now == UltimateStrike.Phase.Bloom && u.PetalsAlive == petalsWant;
                while (u.Now == UltimateStrike.Phase.Bloom && Time.realtimeSinceStartup - t0 < 8f) yield return null;
                float t1 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t1 < 0.3f) yield return null;   // let the hit stop end

                var hits = u.HitOrder;
                int iNear = -1, iMid = -1, nNear = 0, nMid = 0, nFar = 0;
                for (int i = 0; i < hits.Count; i++)
                {
                    if (hits[i] == near) { nNear++; if (iNear < 0) { iNear = i; dNear = u.HitDamage[i]; } }
                    if (hits[i] == mid) { nMid++; if (iMid < 0) iMid = i; }
                    if (hits[i] == far) nFar++;
                }
                order = iNear >= 0 && iMid > iNear;
                once = nNear == 1 && nMid == 1;
                dmgOk = Mathf.Abs(dNear - 10f * mul) < 1.5f;
                farSafe = nFar == 0 && Mathf.Abs(far.HP - farHp) < 1e-3f;
                cleared = u.Now == UltimateStrike.Phase.Ready && u.PetalsAlive == 0 && !u.GatherShownForTest;
                timeBack = Morion.PauseMenu.IsOpen || Mathf.Abs(Time.timeScale - 1f) < 0.01f;
                noRefill = u.Gauge == 0f;
            }
            finally
            {
                if (u.Now == UltimateStrike.Phase.Gather && !Morion.PauseMenu.IsOpen) Time.timeScale = 1f;
                u.OnlyForTest = null;
                u.CenterForTest = null;
                u.AttackForTest = 10f;
                u.SetGaugeForTest(keepGauge);
                foreach (var d in new[] { near, mid, far }) if (d != null) Object.Destroy(d.gameObject);
            }
            bool liveOk = refused && filled && cast && emptied && slowed && shown && petals && order && once && dmgOk && farSafe && cleared && timeBack && noRefill;
            bool ok = rule && liveOk;
            results.Add($"COMBAT_ULTIMATE {ruleText} refused={refused} filled={filled} cast={cast} emptied={emptied} slowed={slowed}({minScale:0.00}) shown={shown} petals={petals} order={order} once={once} dmg={dmgOk}({dNear:0}) farSafe={farSafe} cleared={cleared} timeBack={timeBack} noRefill={noRefill} {(ok ? "PASS" : "FAIL")}");
        }

        static Combatant Dummy(string name, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.5f; col.center = Vector3.up * 0.5f;
            var c = go.AddComponent<Combatant>();
            c.Init(1000f, 0f);
            return c;
        }
    }
}
