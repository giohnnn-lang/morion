using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class WeaponSlashTests
    {
        // WEAPON_SLASHSTYLE: rules on a fresh profile (each default weapon has its look; the wooden sword reaches less
        // than the steel longsword, the star staff swings the widest band; no weapon or the look switched off leaves the
        // arc as it was; the finisher only leans toward the weapon's colour; rarity and +7 enhancement add glints and
        // enhancement brightens). Live: a throw-away owner swinging as if holding the moonlit blade, then the steel
        // longsword, builds each arc with that weapon's reach and glints from the game's own profile.
        [AddonSelfTest]
        static IEnumerator WeaponSlashTest(List<string> results)
        {
            var L = ScriptableObject.CreateInstance<LookProfile>();
            var wood = Item("novice_sword", Rarity.Common); var iron = Item("iron_longsword", Rarity.Fine);
            var moon = Item("moonlit_blade", Rarity.Rare); var star = Item("star_staff", Rarity.Rare); var odd = Item("no_such_blade", Rarity.Epic);
            bool found = WeaponSlash.Find(L, "novice_sword") != null && WeaponSlash.Find(L, "iron_longsword") != null
                         && WeaponSlash.Find(L, "moonlit_blade") != null && WeaponSlash.Find(L, "star_staff") != null
                         && WeaponSlash.Find(L, "no_such_blade") == null;
            Run(L, null, false, out float o0, out float w0, out float s0, out Color c0, out float b0, out int g0);
            bool plain = Mathf.Abs(o0 - 1.7f) < 1e-4f && Mathf.Abs(w0 - 0.75f) < 1e-4f && Mathf.Abs(s0 - 150f) < 1e-4f && g0 == 0 && Mathf.Abs(b0 - 1f) < 1e-4f;
            Run(L, new ItemInstance(wood, 50, 0), false, out float oW, out _, out _, out Color cW, out _, out int gW);
            Run(L, new ItemInstance(iron, 50, 0), false, out float oI, out float wI, out _, out _, out _, out int gI);
            Run(L, new ItemInstance(star, 50, 0), false, out _, out float wS, out _, out _, out _, out _);
            bool shapes = oW < oI && wS > wI && (cW - c0).maxColorComponent > 0.05f && gW == 0 && gI == 0;
            Run(L, new ItemInstance(moon, 50, 0), false, out _, out _, out _, out _, out float bM0, out int gM0);
            Run(L, new ItemInstance(moon, 50, 7), false, out _, out _, out _, out _, out float bM7, out int gM7);
            var ms = WeaponSlash.Find(L, "moonlit_blade");
            bool glints = gM0 == ms.Glints + L.RarityGlints[(int)Rarity.Rare] && gM7 == gM0 + L.EnhanceGlints
                          && WeaponSlash.GlintsFor(L, null, Rarity.Epic, 0) == L.RarityGlints[(int)Rarity.Epic];
            bool brighter = Mathf.Abs(bM7 - bM0 * (1f + 7f * L.EnhanceBrightPerLevel)) < 1e-3f && bM7 > bM0;
            Color fin = L.SlashFinisherColor;
            Run(L, new ItemInstance(moon, 50, 0), true, out _, out _, out _, out Color cF, out _, out _);
            bool finisher = (cF - Color.Lerp(fin, ms.Color, ms.FinisherTint)).maxColorComponent < 1e-3f;
            L.WeaponSlashEnabled = false;
            Run(L, new ItemInstance(odd, 50, 9), false, out float oOff, out _, out _, out _, out _, out int gOff);
            bool off = Mathf.Abs(oOff - 1.7f) < 1e-4f && gOff == 0;
            Run(L, new ItemInstance(odd, 50, 0), false, out float oOdd, out _, out _, out _, out _, out int gOdd);   // still off
            L.WeaponSlashEnabled = true;
            Run(L, new ItemInstance(odd, 50, 0), false, out float oOdd2, out _, out _, out _, out _, out int gOdd2);
            bool unknown = Mathf.Abs(oOdd2 - 1.7f) < 1e-4f && gOdd2 == L.RarityGlints[(int)Rarity.Epic] && gOdd == 0 && Mathf.Abs(oOdd - 1.7f) < 1e-4f;
            bool rules = found && plain && shapes && glints && brighter && finisher && off && unknown;
            string ruleText = $"found={found} plain={plain} shapes={shapes}({oW:0.##}<{oI:0.##}) glints={glints}({gM0}/{gM7}) brighter={brighter} finisher={finisher} off={off} unknown={unknown}";
            Object.Destroy(L);

            string live;
            bool liveOk;
            var G = Morion.UiSkin.Look;
            var owner = new GameObject("WeaponSlashTestOwner").transform;
            owner.position = new Vector3(0f, -50f, 0f);
            var made = new List<CombatFx>();
            try
            {
                WeaponSlash.UseOverrideForTest = true;
                int a0 = WeaponSlash.Applied;
                WeaponSlash.OverrideForTest = new ItemInstance(moon, 50, 0);
                made.Add(CombatFx.Slash(owner, 0));
                string idM = WeaponSlash.LastStyleId; float outM = WeaponSlash.LastOuter; int glM = WeaponSlash.LastGlints;
                WeaponSlash.OverrideForTest = new ItemInstance(iron, 50, 0);
                made.Add(CombatFx.Slash(owner, 0));
                string idI = WeaponSlash.LastStyleId; float outI = WeaponSlash.LastOuter; int glI = WeaponSlash.LastGlints;
                if (!G.SlashSweepEnabled || !G.WeaponSlashEnabled) { live = "look off in profile (not judged)"; liveOk = true; }
                else
                {
                    var gm = WeaponSlash.Find(G, "moonlit_blade"); var gi = WeaponSlash.Find(G, "iron_longsword");
                    float wantM = Mathf.Max(0.3f, G.SlashOuter * (gm != null ? Mathf.Max(0.1f, gm.OuterMul) : 1f));
                    float wantI = Mathf.Max(0.3f, G.SlashOuter * (gi != null ? Mathf.Max(0.1f, gi.OuterMul) : 1f));
                    bool built = made[0] != null && made[1] != null && made[0].Sweeping && WeaponSlash.Applied == a0 + 2;
                    bool ids = idM == "moonlit_blade" && idI == "iron_longsword";
                    bool reach = Mathf.Abs(outM - wantM) < 1e-3f && Mathf.Abs(outI - wantI) < 1e-3f;
                    bool sparks = glM == WeaponSlash.GlintsFor(G, gm, Rarity.Rare, 0) && glI == WeaponSlash.GlintsFor(G, gi, Rarity.Fine, 0);
                    liveOk = built && ids && reach && sparks;
                    live = $"built={built} ids={ids} reach={reach}({outM:0.##}/{outI:0.##}) glints={sparks}({glM}/{glI})";
                }
            }
            finally
            {
                WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                foreach (var f in made) if (f != null) Object.Destroy(f.gameObject);
                Object.Destroy(owner.gameObject);
                Object.Destroy(wood); Object.Destroy(iron); Object.Destroy(moon); Object.Destroy(star); Object.Destroy(odd);
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"WEAPON_SLASHSTYLE {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }

        static ItemData Item(string id, Rarity r)
        {
            var d = ScriptableObject.CreateInstance<ItemData>();
            d.Id = id; d.Rarity = r; d.Slot = ItemSlot.Weapon;
            return d;
        }

        static void Run(LookProfile L, ItemInstance w, bool finisher, out float outer, out float width, out float sweep, out Color color, out float bright, out int glints)
        {
            outer = 1.7f; width = 0.75f; sweep = 150f; bright = 1f; float life = 0.24f;
            color = finisher ? L.SlashFinisherColor : L.SlashColor;
            WeaponSlash.Shape(L, w, finisher, ref sweep, ref outer, ref width, ref color, ref bright, ref life, out glints, out _);
        }
    }
}
