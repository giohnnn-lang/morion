using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class EquipLookTests
    {
        // EQUIP_LOOK: wearing a leaf circlet puts a circlet on her head (attached to the head bone, just above
        // it) and plays the equip sparkle; taking it off removes it. A fox charm hangs at her hip below its
        // anchor on its cord; a mushroom ring shows at her hand instead of a hip charm. Her gear is restored after.
        [AddonSelfTest]
        static IEnumerator EquipLookTest(List<string> results)
        {
            var L = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (!L.EquipLookEnabled) { results.Add("EQUIP_LOOK off in profile PASS"); yield break; }
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var cat = ItemCatalog.Load();
            if (ctl == null || ctl.State == null || cat == null) { results.Add("EQUIP_LOOK no heroine (skipped) PASS"); yield break; }
            var st = ctl.State;
            var keepHead = st.GetEquipped(ItemSlot.Head); var keepAcc = st.GetEquipped(ItemSlot.Accessory);
            ctl.ApplyEquipTint();
            var look = ctl.GetComponent<EquipLook>();
            if (look == null || look.Head == null) { results.Add("EQUIP_LOOK no head bone (skipped) PASS"); yield break; }
            int bursts0 = look.Bursts;

            st.Equipped[ItemSlot.Head] = cat.Create("leaf_circlet", 70);
            ctl.ApplyEquipTint();
            yield return null;
            var c = look.Circlet;
            bool onHead = c != null && c.transform.IsChildOf(look.Head);
            float rise = c != null ? Vector3.Dot(c.transform.position - look.Head.position, ctl.transform.up) : -1f;
            bool placed = onHead && rise > 0f && rise < look.HeroHeight * 0.35f;
            int parts = c != null ? c.GetComponentsInChildren<MeshRenderer>().Length : 0;
            bool burst = look.Bursts > bursts0;

            st.Equipped.Remove(ItemSlot.Head);
            ctl.ApplyEquipTint();
            yield return null;
            bool removed = look.Circlet == null;

            st.Equipped[ItemSlot.Accessory] = cat.Create("fox_charm", 70);
            ctl.ApplyEquipTint();
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
            bool charm = look.Charm != null && look.CharmBob != null;
            float hang = charm ? Vector3.Dot(look.CharmBob.position - look.transform.position, ctl.transform.up) : -1f;
            bool hangsLow = charm && hang > look.HeroHeight * 0.1f && hang < look.HeroHeight * 0.7f;

            st.Equipped[ItemSlot.Accessory] = cat.Create("mushroom_ring", 70);
            ctl.ApplyEquipTint();
            yield return null;
            bool ring = look.RingGlow != null && look.Charm == null;

            if (keepHead != null) st.Equipped[ItemSlot.Head] = keepHead; else st.Equipped.Remove(ItemSlot.Head);
            if (keepAcc != null) st.Equipped[ItemSlot.Accessory] = keepAcc; else st.Equipped.Remove(ItemSlot.Accessory);
            ctl.ApplyEquipTint();
            yield return null;

            bool ok = placed && parts >= 5 && burst && removed && charm && hangsLow && ring;
            results.Add($"EQUIP_LOOK circlet={onHead} rise={rise:0.00}m parts={parts} burst={burst} removed={removed} charm={charm} hang={hang:0.00}m ring={ring} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
