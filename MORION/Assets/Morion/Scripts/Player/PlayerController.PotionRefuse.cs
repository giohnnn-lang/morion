using UnityEngine;

namespace Morion.Player
{
    // A potion she reached for but could not drink: none left (empty) or HP / mana already full. UsePotion still says
    // why in the log; this tells anything that wants to show it (HeroineMotion.PotionShrug).
    public partial class PlayerController
    {
        // (who, red?, empty? — false means already full)
        public static event System.Action<PlayerController, bool, bool> PotionRefused;
        public int PotionRefusals { get; private set; }

        void PotionRefusedNow(bool red, bool empty)
        {
            PotionRefusals++;
            try { PotionRefused?.Invoke(this, red, empty); }
            catch (System.Exception e) { Debug.LogException(e); }
        }
    }
}
