using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Merchant: E nearby (GameLoop interact scan) opens the shop window with this stock.
    public class Shopkeeper : MonoBehaviour
    {
        public ShopData Shop;

        public void Open(GameLoop loop)
        {
            if (Shop == null || loop == null) return;
            loop.Log($"【{Shop.MerchantName}】 {Shop.Greeting}");
            ShopUI.Ensure().Open(Shop, loop.Catalog);
        }
    }
}
