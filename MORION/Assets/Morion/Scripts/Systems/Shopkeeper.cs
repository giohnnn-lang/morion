using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Merchant: E nearby (GameLoop interact scan) opens the shop window with this stock.
    public class Shopkeeper : MonoBehaviour
    {
        public ShopData Shop;

        private Transform _bob;
        private float _bobBaseY;

        void Start()
        {
            _bob = transform.Find("PopoHD");
            if (_bob != null) _bobBaseY = _bob.localPosition.y;
        }

        void Update()
        {
            if (_bob != null) _bob.localPosition = new Vector3(_bob.localPosition.x, _bobBaseY + Mathf.Sin(Time.time * 1.9f + 1.3f) * 0.025f, _bob.localPosition.z);
        }

        public void Open(GameLoop loop)
        {
            if (Shop == null || loop == null) return;
            loop.Log($"【{Shop.MerchantName}】 {Shop.Greeting}");
            ShopUI.Ensure().Open(Shop, loop.Catalog);
        }
    }
}
