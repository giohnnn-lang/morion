using Morion.Systems;

namespace Morion
{
    public partial class GameLoop
    {
        // Every item reward as it is handed over (UI LootFeed): the item, where it came from ("드롭", a chest, a
        // quest...), and what became of it: -1 for a potion, otherwise the GameState.PickupResult as a number.
        public static event System.Action<ItemInstance, string, int> ItemGiven;
        public static int ItemGivenRaised { get; private set; }

        static void RaiseItemGiven(ItemInstance item, string source, int result)
        {
            if (item == null || item.Data == null) return;
            ItemGivenRaised++;
            try { ItemGiven?.Invoke(item, source, result); }
            catch (System.Exception e) { UnityEngine.Debug.LogException(e); }
        }
    }
}
