using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class GearCheckTests
    {
        // HMOTION_GEARCHECK: rules (slots map to the sword-hand, shield, head and body looks; rarer pieces get a bigger
        // look, capped; the length is hold plus ease-out). Hook: putting a circlet on her head through the real equip
        // path makes her start a head look, once. Live: a weapon look turns her head right (+) and down near the set
        // amounts, a shield look turns it left (-), a head look tips it both ways, a body look looks down and turns
        // her chest both ways; each is over by its length. Her gear is restored after. No heroine / look off / time
        // paused / she is down: that part is reported, not judged.
        [AddonSelfTest]
        static IEnumerator GearCheckTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = HeroineMotion.GearCheckKind(ItemSlot.Weapon) == 0 && HeroineMotion.GearCheckKind(ItemSlot.Shield) == 1
                        && HeroineMotion.GearCheckKind(ItemSlot.Head) == 2 && HeroineMotion.GearCheckKind(ItemSlot.Face) == 2
                        && HeroineMotion.GearCheckKind(ItemSlot.Torso) == 3 && HeroineMotion.GearCheckKind(ItemSlot.Accessory) == 3
                        && Mathf.Abs(HeroineMotion.GearCheckRarityMul(Rarity.Common, 0.08f, 0.4f) - 1f) < eps
                        && Mathf.Abs(HeroineMotion.GearCheckRarityMul(Rarity.Rare, 0.08f, 0.4f) - 1.16f) < eps
                        && Mathf.Abs(HeroineMotion.GearCheckRarityMul(Rarity.Unique, 0.1f, 0.4f) - 1.4f) < eps
                        && Mathf.Abs(HeroineMotion.GearCheckLength(0.8f, 0.4f) - 1.2f) < eps;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var body = ctl != null ? ctl.GetComponent<Combatant>() : null;
            if (m == null || !m.BonesFound || m.Profile == null || !m.Profile.Enabled || !m.Profile.GearCheckEnabled
                || Time.timeScale < 0.05f || (body != null && body.IsDead) || ctl.State == null)
            {
                results.Add($"HMOTION_GEARCHECK no heroine/look off/she is down or time paused (hook and live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            yield return null;   // she has stepped once and listens

            // hook: the real equip path
            string hook = "hook=(not judged: no item catalog or equip look off)"; bool hookOk = true;
            var cat = ItemCatalog.Load();
            var look = ctl.GetComponent<EquipLook>();
            var st = ctl.State;
            var EL = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (cat != null && look != null && EL != null && EL.EquipLookEnabled && EL.EquipBurst)
            {
                var keepHead = st.GetEquipped(ItemSlot.Head);
                bool started = false, headKind = false;
                try
                {
                    st.Equipped.Remove(ItemSlot.Head);
                    ctl.ApplyEquipTint();
                    m.GearCheckClearForTest();
                    int g0 = m.GearChecks;
                    var circ = cat.Create("leaf_circlet", 70);
                    if (circ != null)
                    {
                        st.Equipped[ItemSlot.Head] = circ;
                        ctl.ApplyEquipTint();
                        started = m.GearChecks == g0 + 1;
                        headKind = m.GearCheckKindNow == 2;
                    }
                    else { started = true; headKind = true; hook = "hook=(not judged: no circlet item)"; }
                }
                finally
                {
                    if (keepHead != null) st.Equipped[ItemSlot.Head] = keepHead; else st.Equipped.Remove(ItemSlot.Head);
                    ctl.ApplyEquipTint();
                    m.GearCheckClearForTest();
                }
                hookOk = started && headKind;
                if (!hook.Contains("no circlet")) hook = $"hook={hookOk}(started={started} head={headKind})";
            }

            var P = m.Profile;
            float len = HeroineMotion.GearCheckLength(P.GearCheckHold, P.GearCheckOut);
            ItemSlot[] slots = { ItemSlot.Weapon, ItemSlot.Shield, ItemSlot.Head, ItemSlot.Torso };
            float[] yawHi = new float[4], yawLo = new float[4], downHi = new float[4], rollHi = new float[4], rollLo = new float[4], chestHi = new float[4], chestLo = new float[4];
            bool[] over = new bool[4];
            bool gone = false;
            for (int k = 0; k < 4 && !gone; k++)
            {
                try
                {
                    m.GearCheckClearForTest();
                    m.GearCheckForTest(slots[k], Rarity.Common);
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (m != null && m.GearChecking && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                    {
                        yield return null;
                        if (m == null) break;
                        yawHi[k] = Mathf.Max(yawHi[k], m.GearCheckYawNow); yawLo[k] = Mathf.Min(yawLo[k], m.GearCheckYawNow);
                        downHi[k] = Mathf.Max(downHi[k], m.GearCheckDownNow);
                        rollHi[k] = Mathf.Max(rollHi[k], m.GearCheckRollNow); rollLo[k] = Mathf.Min(rollLo[k], m.GearCheckRollNow);
                        chestHi[k] = Mathf.Max(chestHi[k], m.GearCheckChestNow); chestLo[k] = Mathf.Min(chestLo[k], m.GearCheckChestNow);
                    }
                    over[k] = m != null && !m.GearChecking && Time.time - g <= len + 0.2f;
                    gone = m == null;
                }
                finally { if (m != null) m.GearCheckClearForTest(); }
            }
            if (gone) { results.Add($"HMOTION_GEARCHECK heroine gone mid-test (live not judged) rule={rule} {hook} {(rule && hookOk ? "PASS" : "FAIL")}"); yield break; }

            float turn = P.GearCheckTurnDeg, dn = P.GearCheckDownDeg, wag = P.GearCheckWaggleDeg, sw = P.GearCheckSweepDeg;
            bool weapon = turn <= 0.5f || (yawHi[0] > turn * 0.8f && yawHi[0] <= turn + eps && yawLo[0] > -eps && downHi[0] > dn * 0.8f - eps);
            bool shield = turn <= 0.5f || (yawLo[1] < -turn * 0.8f && yawLo[1] >= -turn - eps && yawHi[1] < eps);
            bool headLook = wag <= 0.5f || (rollHi[2] > wag * 0.3f && rollLo[2] < -wag * 0.3f && rollHi[2] <= wag + eps && rollLo[2] >= -wag - eps);
            bool bodyLook = sw <= 0.5f || (chestHi[3] > sw * 0.3f && chestLo[3] < -sw * 0.3f && chestHi[3] <= sw + eps && downHi[3] > dn * 0.8f);
            bool allOver = over[0] && over[1] && over[2] && over[3];
            bool ok = rule && hookOk && weapon && shield && headLook && bodyLook && allOver;
            results.Add($"HMOTION_GEARCHECK rule={rule} {hook} weapon={weapon}({yawHi[0]:0.0}) shield={shield}({yawLo[1]:0.0}) head={headLook}({rollLo[2]:0.0}..{rollHi[2]:0.0}) "
                        + $"body={bodyLook}({chestLo[3]:0.0}..{chestHi[3]:0.0}) over={allOver} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
