using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_GEARCHECK (signal): a newly put-on piece says which slot it went to and how rare it is, so the heroine
    // can look it over. Listeners that throw are logged, never stop the equip.
    public partial class EquipLook
    {
        public static event System.Action<EquipLook, ItemSlot, Rarity> GearPutOn;
        public static int GearPutOnsRaised { get; private set; }

        void RaiseGearPutOn(ItemSlot slot, ItemData d)
        {
            GearPutOnsRaised++;
            var h = GearPutOn;
            if (h == null || d == null) return;
            foreach (System.Action<EquipLook, ItemSlot, Rarity> f in h.GetInvocationList())
            {
                try { f(this, slot, d.Rarity); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }
    }
}
