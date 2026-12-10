using UnityEngine;

namespace Morion.Data
{
    [System.Serializable]
    public class ShopEntry
    {
        public string ItemId;
        [Range(1, 100)] public int Quality = 70;
        public int Price = 100;
    }

    // A merchant's stock. Items are unlimited; prices and qualities are authored per entry.
    [CreateAssetMenu(menuName = "Morion/Shop", fileName = "Shop_")]
    public class ShopData : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public string MerchantName;
        [TextArea] public string Greeting;
        public ShopEntry[] Entries;
    }
}
