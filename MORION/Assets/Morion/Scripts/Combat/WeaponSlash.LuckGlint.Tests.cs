using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion.Combat
{
    // WEAPON_LUCKGLINT self-test: the glint rule (not ready changes nothing; ready moves the colour the profile's share
    // toward gold, brighter and longer, alpha kept; switched off changes nothing). Live: a plain sweep keeps its colour
    // and a lucky one is more gold (red over blue), brighter and counted. Hook: with the wooden sword pretended into
    // her hand, she is "ready" exactly on the swing before every NoviceLuckEvery-th landed one.
    public static class WeaponSlashLuckGlintTests
    {
        [AddonSelfTest]
        static IEnumerator WeaponLuckGlintTest(List<string> results)
        {
            var L = ScriptableObject.CreateInstance<LookProfile>();
            var steel = new Color(0.65f, 0.85f, 1f, 0.8f);
            Color c0 = steel; float b0 = 1f, l0 = 1f; WeaponSlash.LuckGlint(L, false, ref c0, ref b0, ref l0);
            Color c1 = steel; float b1 = 1f, l1 = 1f; WeaponSlash.LuckGlint(L, true, ref c1, ref b1, ref l1);
            var want = Color.Lerp(steel, L.LuckGlintColor, L.LuckGlintTint);
            bool plain = c0 == steel && b0 == 1f && l0 == 1f;
            bool gold = Mathf.Abs(c1.r - want.r) < 1e-4f && Mathf.Abs(c1.b - want.b) < 1e-4f && Mathf.Abs(c1.a - steel.a) < 1e-4f
                        && Mathf.Abs(b1 - (1f + L.LuckGlintBright)) < 1e-4f && Mathf.Abs(l1 - (1f + L.LuckGlintLife)) < 1e-4f;
            L.LuckGlintEnabled = false;
            Color cOff = steel; float bOff = 1f, lOff = 1f; WeaponSlash.LuckGlint(L, true, ref cOff, ref bOff, ref lOff);
            bool off = cOff == steel && bOff == 1f && lOff == 1f;
            Object.Destroy(L);
            bool rules = plain && gold && off;
            string ruleText = $"plain={plain} gold={gold}({b1:0.##}) off={off}";

            string live; bool liveOk = true;
            var G = Morion.UiSkin.Look;
            var woodD = ScriptableObject.CreateInstance<ItemData>();
            woodD.Id = "novice_sword"; woodD.Rarity = Rarity.Common; woodD.Slot = ItemSlot.Weapon;
            var owner = new GameObject("LuckGlintTestOwner").transform;
            owner.position = new Vector3(0f, -50f, 0f);
            var made = new List<CombatFx>();
            try
            {
                WeaponSlash.UseOverrideForTest = true;
                WeaponSlash.OverrideForTest = new ItemInstance(woodD, 50, 0);
                WeaponSlash.NightForTest = 0f;
                WeaponSlash.HeatForTest = 0f;
                WeaponSlash.LuckReadyForTest = false;
                made.Add(CombatFx.Slash(owner, 0));
                Color colPlain = WeaponSlash.LastColor; float brPlain = WeaponSlash.LastBright;
                int n0 = WeaponSlash.GlintedSwings;
                WeaponSlash.LuckReadyForTest = true;
                made.Add(CombatFx.Slash(owner, 0));
                Color colLuck = WeaponSlash.LastColor; float brLuck = WeaponSlash.LastBright;
                if (G == null || !G.SlashSweepEnabled || !G.LuckGlintEnabled || G.LuckGlintTint <= 0f) live = "arc look off in profile (not judged)";
                else
                {
                    bool golder = (colLuck.r - colLuck.b) > (colPlain.r - colPlain.b) + 0.05f;
                    bool brighter = G.LuckGlintBright <= 0f || brLuck > brPlain * 1.01f;
                    bool counted = WeaponSlash.GlintedSwings == n0 + 1 && WeaponSlash.LastLuckGlint;
                    liveOk = golder && brighter && counted;
                    live = $"golder={golder}({colPlain.r - colPlain.b:0.###}->{colLuck.r - colLuck.b:0.###}) brighter={brighter}({brPlain:0.##}->{brLuck:0.##}) counted={counted}";
                }
            }
            finally
            {
                WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                WeaponSlash.NightForTest = null; WeaponSlash.HeatForTest = null; WeaponSlash.LuckReadyForTest = null;
                foreach (var f in made) if (f != null) Object.Destroy(f.gameObject);
                Object.Destroy(owner.gameObject);
            }

            string hook = "hook=(not judged: no heroine or luck off)"; bool hookOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && ctl.NoviceEnabledForTest && ctl.NoviceEveryForTest >= 2)
            {
                var dummy = new GameObject("LuckGlintDummy"); dummy.transform.position = new Vector3(-905f, -480f, 900f);
                var dc = dummy.AddComponent<Combatant>(); dc.Init(1000f, 0f);
                bool early = true, ready = false, after = true;
                int every = ctl.NoviceEveryForTest;
                try
                {
                    WeaponSlash.UseOverrideForTest = true;
                    WeaponSlash.OverrideForTest = new ItemInstance(woodD, 50, 0);
                    ctl.NoviceClearForTest();
                    for (int i = 0; i < every - 1; i++)
                    {
                        if (WeaponSlash.LuckReadyOf(ctl.transform)) early = false;
                        ctl.NoviceRawForTest(100f); ctl.NoviceHitForTest(dc, 10f);
                    }
                    ready = WeaponSlash.LuckReadyOf(ctl.transform);
                    ctl.NoviceRawForTest(100f); ctl.NoviceHitForTest(dc, 10f);   // the lucky one
                    after = !WeaponSlash.LuckReadyOf(ctl.transform);
                }
                finally
                {
                    WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                    if (ctl != null) ctl.NoviceClearForTest();
                    Object.Destroy(dummy);
                }
                hookOk = early && ready && after;
                hook = $"early={early} ready={ready} after={after}";
            }
            Object.Destroy(woodD);
            yield return null;
            bool ok = rules && liveOk && hookOk;
            results.Add($"WEAPON_LUCKGLINT {ruleText} {live} {hook} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
