using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;
using Morion.Player;

namespace Morion.Combat
{
    // WEAPON_MOONLIGHT self-test: the darkness rule (noon 0, sunset small, midnight 1), only moon blades wake, the
    // arc brightens and lingers by the profile's shares, the damage multiplier rule, and live: with a moon blade
    // pretended into her hand, the sweep slash is brighter at midnight than at noon, and (test flag on) her swing's
    // damage grows at midnight and stays at noon. No player in the scene: the live damage part is not judged.
    public static class WeaponSlashMoonlightTests
    {
        [AddonSelfTest]
        static IEnumerator WeaponMoonlightTest(List<string> results)
        {
            var L = ScriptableObject.CreateInstance<LookProfile>();
            var moonD = MoonItem("moonlit_blade"); var ironD = MoonItem("iron_longsword");
            var moon = new ItemInstance(moonD, 50, 0); var iron = new ItemInstance(ironD, 50, 0);
            float nNoon = WeaponSlash.NightShare(0.25f), nMid = WeaponSlash.NightShare(0.75f), nDusk = WeaponSlash.NightShare(0.5f);
            bool dark = nNoon < 0.01f && nMid > 0.99f && nDusk < 0.2f;
            bool who = WeaponSlash.MoonShare(L, moon, 1f) > 0.99f && WeaponSlash.MoonShare(L, iron, 1f) == 0f
                       && WeaponSlash.MoonShare(L, null, 1f) == 0f && Mathf.Abs(WeaponSlash.MoonShare(L, moon, 0.5f) - 0.5f) < 1e-4f;
            float b = 1f, l = 1f; WeaponSlash.Moonlight(L, moon, 1f, ref b, ref l);
            float bD = 1f, lD = 1f; WeaponSlash.Moonlight(L, moon, 0f, ref bD, ref lD);
            float bI = 1f, lI = 1f; WeaponSlash.Moonlight(L, iron, 1f, ref bI, ref lI);
            bool arc = Mathf.Abs(b - (1f + L.MoonlightBright)) < 1e-4f && Mathf.Abs(l - (1f + L.MoonlightLife)) < 1e-4f
                       && bD == 1f && lD == 1f && bI == 1f && lI == 1f;
            L.MoonlightEnabled = false;
            bool off = WeaponSlash.MoonShare(L, moon, 1f) == 0f;
            L.MoonlightEnabled = true;
            bool mul = Mathf.Abs(PlayerController.MoonlightDamageMul(1f, 0.2f) - 1.2f) < 1e-4f && PlayerController.MoonlightDamageMul(0f, 0.2f) == 1f
                       && Mathf.Abs(PlayerController.MoonlightDamageMul(0.5f, 0.2f) - 1.1f) < 1e-4f && PlayerController.MoonlightDamageMul(1f, -1f) == 1f;
            bool rules = dark && who && arc && off && mul;
            string ruleText = $"dark={dark}({nNoon:0.##}/{nDusk:0.##}/{nMid:0.##}) who={who} arc={arc}({b:0.##}/{l:0.##}) off={off} mul={mul}";
            Object.Destroy(L);

            string live = "", hitText;
            bool liveOk = true, hitOk;
            var G = Morion.UiSkin.Look;
            var owner = new GameObject("MoonlightTestOwner").transform;
            owner.position = new Vector3(0f, -50f, 0f);
            var made = new List<CombatFx>();
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            try
            {
                WeaponSlash.UseOverrideForTest = true;
                WeaponSlash.OverrideForTest = moon;
                WeaponSlash.NightForTest = 0f;
                made.Add(CombatFx.Slash(owner, 0));
                float brNoon = WeaponSlash.LastBright, lfNoon = WeaponSlash.LastLife;
                int sw0 = WeaponSlash.MoonlitSwings;
                WeaponSlash.NightForTest = 1f;
                made.Add(CombatFx.Slash(owner, 0));
                float brMid = WeaponSlash.LastBright, lfMid = WeaponSlash.LastLife;
                if (!G.SlashSweepEnabled || !G.MoonlightEnabled || G.MoonlightBright <= 0f) live = "arc look off in profile (not judged)";
                else
                {
                    bool brighter = brMid > brNoon * 1.01f && Mathf.Abs(brMid / Mathf.Max(1e-4f, brNoon) - (1f + G.MoonlightBright)) < 1e-2f;
                    bool counted = WeaponSlash.MoonlitSwings == sw0 + 1 && WeaponSlash.LastMoonShare > 0.99f;
                    liveOk = brighter && counted && lfMid >= lfNoon;
                    live = $"arc brighter={brighter}({brNoon:0.##}->{brMid:0.##}) counted={counted}";
                }

                if (ctl == null) { hitText = "no player (not judged)"; hitOk = true; }
                else
                {
                    PlayerController.MoonlightLiveForTest = true;
                    int k0 = ctl.MoonlightBoosts;
                    WeaponSlash.NightForTest = 1f; float rMid = ctl.MoonlightRawForTest(100f); float mulMid = ctl.LastMoonlightMul;
                    int k1 = ctl.MoonlightBoosts;
                    WeaponSlash.NightForTest = 0f; float rNoon = ctl.MoonlightRawForTest(100f);
                    WeaponSlash.OverrideForTest = iron;
                    WeaponSlash.NightForTest = 1f; float rIron = ctl.MoonlightRawForTest(100f);
                    float wantMid = 100f * PlayerController.MoonlightDamageMul(1f, ctl.MoonlightDamageForTest);
                    bool mid = Mathf.Abs(rMid - wantMid) < 1e-3f && Mathf.Abs(mulMid * 100f - wantMid) < 1e-3f && (wantMid > 100.001f ? k1 == k0 + 1 : k1 == k0);   // no extra damage in the profile: flat
                    hitOk = mid && Mathf.Abs(rNoon - 100f) < 1e-3f && Mathf.Abs(rIron - 100f) < 1e-3f && ctl.MoonlightBoosts == k1;
                    hitText = $"bite mid={rMid:0.#} noon={rNoon:0.#} iron={rIron:0.#} boosts={ctl.MoonlightBoosts - k0}";
                }
            }
            finally
            {
                WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null; WeaponSlash.NightForTest = null;
                PlayerController.MoonlightLiveForTest = false;
                foreach (var f in made) if (f != null) Object.Destroy(f.gameObject);
                Object.Destroy(owner.gameObject);
                Object.Destroy(moonD); Object.Destroy(ironD);
            }
            yield return null;
            bool ok = rules && liveOk && hitOk;
            results.Add($"WEAPON_MOONLIGHT {ruleText} {live} {hitText} {(ok ? "PASS" : "FAIL")}");
        }

        static ItemData MoonItem(string id)
        {
            var d = ScriptableObject.CreateInstance<ItemData>();
            d.Id = id; d.Rarity = Rarity.Rare; d.Slot = ItemSlot.Weapon;
            return d;
        }
    }
}
