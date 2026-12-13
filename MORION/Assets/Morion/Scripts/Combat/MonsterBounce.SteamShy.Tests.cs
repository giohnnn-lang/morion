using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_STEAMSHY self-test: rules (full beside the blade, edge share at the rim, nothing beyond; the shape and
    // hop are 0 at both ends). Hook: with the iron longsword pretended into her hand, heating it and letting it go cold
    // sends one hiss. Live on a creature: a hiss in front of it tips it back (negative pitch) close to its full lean and
    // is over in time; a hiss on its right rolls it left (positive roll); a hiss far outside the radius does nothing.
    // No heroine / no creature / time paused: that part is reported, not judged.
    public static class SteamShyTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterSteamShyTest(List<string> results)
        {
            bool size = MonsterBounce.SteamShySize(0f, 4f, 0.4f) == 1f && Mathf.Abs(MonsterBounce.SteamShySize(4f, 4f, 0.4f) - 0.4f) < 1e-4f
                        && MonsterBounce.SteamShySize(4.1f, 4f, 0.4f) == 0f && MonsterBounce.SteamShySize(1f, 0f, 0.4f) == 0f;
            bool shape = MonsterBounce.SteamShyShape(0f) == 0f && MonsterBounce.SteamShyShape(1f) == 0f && Mathf.Abs(MonsterBounce.SteamShyShape(0.3f) - 1f) < 1e-4f
                         && MonsterBounce.SteamShyShape(0.8f) > 0f && MonsterBounce.SteamShyShape(0.8f) < 1f
                         && MonsterBounce.SteamShyHopArc(0f) == 0f && MonsterBounce.SteamShyHopArc(0.5f) == 0f && MonsterBounce.SteamShyHopArc(0.15f) > 0.99f;
            bool rules = size && shape;

            string hook = "hook=(not judged: no heroine)"; bool hookOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && (!ctl.TemperEnabledForTest || ctl.TemperMaxForTest < 1)) hook = "hook=(not judged: iron temper off)";
            else if (ctl != null)
            {
                var ironD = ScriptableObject.CreateInstance<ItemData>(); ironD.Id = "iron_longsword"; ironD.Rarity = Rarity.Fine; ironD.Slot = ItemSlot.Weapon;
                var dummy = new GameObject("SteamShyDummy"); dummy.transform.position = new Vector3(-870f, -480f, 870f);
                var dc = dummy.AddComponent<Combatant>(); dc.Init(1000f, 0f);
                try
                {
                    WeaponSlash.UseOverrideForTest = true;
                    WeaponSlash.OverrideForTest = new ItemInstance(ironD, 50, 0);
                    ctl.TemperClearForTest();
                    ctl.TemperRawForTest(100f); ctl.TemperHitForTest(dc, 10f);
                    int h0 = MonsterAI.SteamHisses;
                    ctl.TemperAgeForTest(ctl.TemperHoldForTest + 0.5f);
                    bool cold = ctl.TemperSteps == 0;
                    hookOk = cold && MonsterAI.SteamHisses == h0 + 1;
                    hook = $"hook={hookOk}";
                }
                finally
                {
                    WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                    ctl.TemperClearForTest();
                    Object.Destroy(dummy); Object.Destroy(ironD);
                }
            }

            string live = "live=(not judged: no creature or time paused)"; bool liveOk = true;
            MonsterAI pick = null; MonsterBounce mb = null;
            if (Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                    if (c == null || c.IsDead || b == null || b.Profile == null || !b.Profile.SteamShyEnabled || b.Profile.SteamShyLeanDeg <= 1f
                        || b.Profile.SteamShyRadius < 1.5f || a.Vanished || a.FrozenNow) continue;
                    pick = a; mb = b; break;
                }
            if (pick != null)
            {
                bool front = false, right = false, far = false, over = false;
                float minPitch = 0f, maxRoll = 0f, rollFront = 0f;
                try
                {
                    var t = pick.transform;
                    mb.SteamShyClearForTest();
                    far = !mb.SteamShy(t.position + t.right * (mb.Profile.SteamShyRadius + 5f));
                    int s0 = mb.SteamShies;
                    bool started = mb.SteamShy(t.position + t.forward * 0.5f);
                    float len = Mathf.Max(0.05f, mb.Profile.SteamShySeconds);
                    float want = mb.Profile.SteamShyLeanDeg * MonsterBounce.SteamShySize(0.5f, mb.Profile.SteamShyRadius, mb.Profile.SteamShyEdgeShare);
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (mb != null && mb.SteamShying && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                    {
                        yield return null;
                        if (mb == null) break;
                        minPitch = Mathf.Min(minPitch, mb.SteamShyPitchNow);
                        rollFront = Mathf.Max(rollFront, Mathf.Abs(mb.SteamShyRollNow));
                    }
                    over = mb != null && !mb.SteamShying && Time.time - g <= len + 0.2f;
                    front = started && mb != null && mb.SteamShies == s0 + 1 && minPitch < -want * 0.8f && rollFront < want * 0.2f;
                    if (mb != null)
                    {
                        mb.SteamShy(t.position + t.right * 0.5f);
                        float g2 = Time.time, r2 = Time.realtimeSinceStartup;
                        while (mb != null && mb.SteamShying && Time.time - g2 < len * 0.5f && Time.realtimeSinceStartup - r2 < 5f)
                        {
                            yield return null;
                            if (mb == null) break;
                            maxRoll = Mathf.Max(maxRoll, mb.SteamShyRollNow);
                        }
                        right = maxRoll > want * 0.8f;
                    }
                }
                finally
                {
                    if (mb != null) mb.SteamShyClearForTest();
                }
                if (mb == null) live = "live=(creature gone mid-test, not judged)";
                else
                {
                    liveOk = front && right && far && over;
                    live = $"front={front}({minPitch:0.0}) right={right}({maxRoll:0.0}) far={far} over={over}";
                }
            }
            yield return null;
            bool ok = rules && hookOk && liveOk;
            results.Add($"MMOTION_STEAMSHY size={size} shape={shape} {hook} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
