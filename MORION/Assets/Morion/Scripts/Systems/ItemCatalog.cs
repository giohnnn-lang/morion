using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Id -> ItemData lookup. Loads SO assets from Resources/MorionItems; falls back to ItemDefinitions if none exist.
    public class ItemCatalog
    {
        public const string ResourceFolder = "MorionItems";
        private readonly Dictionary<string, ItemData> _byId = new();
        public IReadOnlyCollection<ItemData> All => _byId.Values;
        public bool FromAssets { get; }

        public ItemCatalog(IEnumerable<ItemData> items, bool fromAssets = false)
        {
            FromAssets = fromAssets;
            foreach (var i in items)
                if (i != null && !string.IsNullOrEmpty(i.Id)) _byId[i.Id] = i;
        }

        public static ItemCatalog Load()
        {
            var assets = Resources.LoadAll<ItemData>(ResourceFolder);
            return assets.Length > 0 ? new ItemCatalog(assets, true) : new ItemCatalog(ItemDefinitions.CreateAll());
        }

        public ItemData Find(string id) => id != null && _byId.TryGetValue(id, out var d) ? d : null;

        public ItemInstance Create(string id, int quality)
        {
            var d = Find(id);
            return d != null ? new ItemInstance(d, Mathf.Clamp(quality, 0, 100)) : null;
        }
    }
}
