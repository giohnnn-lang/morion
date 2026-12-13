using UnityEngine;
using Morion.Data;

namespace Morion
{
    // UI_POTIONPOP: the potion counts on the status card answer when they change. Drinking one flashes that potion's
    // dot and number bright and fades back; getting one (shop, loot, a quest) flashes them warm gold; a potion she has
    // none of shows a grey dot and a muted number, so an empty slot reads at a glance. Colour only, no size change,
    // so the row keeps its width. Numbers and colours: LookProfile.PotionPop*.
    public partial class HudPanel
    {
        float _redT = -1f, _blueT = -1f;
        bool _redGain, _blueGain;
        int _redSeen = -1, _blueSeen = -1;
        public int PotionPops { get; private set; }
        public float RedFlashNow { get; private set; }
        public float BlueFlashNow { get; private set; }
        public string ItemsTextNow => _items != null ? _items.text : "";

        // Rule: how strong a flash is `t` seconds after the change (1 at once, easing to 0 at `seconds`).
        public static float PotionFlash(float t, float seconds)
        {
            if (t < 0f || t >= seconds || seconds <= 0f) return 0f;
            float u = 1f - t / seconds;
            return u * u;
        }

        // Rule: the row's text. A null number colour leaves that number in the row's own colour.
        public static string PotionLineText(int red, int blue, int bag, Color redDot, Color blueDot, string redNumHex, string blueNumHex)
        {
            string r = redNumHex == null ? red.ToString() : $"<color=#{redNumHex}>{red}</color>";
            string b = blueNumHex == null ? blue.ToString() : $"<color=#{blueNumHex}>{blue}</color>";
            return $"<color=#{ColorUtility.ToHtmlStringRGB(redDot)}>●</color> {r} <size=11>R</size>   <color=#{ColorUtility.ToHtmlStringRGB(blueDot)}>●</color> {b} <size=11>F</size>   가방 {bag}";
        }

        partial void PotionLine(Morion.Systems.GameState st, float dt, bool first, ref string line)
        {
            var L = Look;
            if (!L.PotionPopEnabled || st == null) { RedFlashNow = BlueFlashNow = 0f; return; }
            if (first || _redSeen < 0) { _redSeen = st.RedPotions; _blueSeen = st.BluePotions; _redT = _blueT = -1f; }
            if (st.RedPotions != _redSeen) { _redGain = st.RedPotions > _redSeen; _redSeen = st.RedPotions; _redT = 0f; PotionPops++; }
            if (st.BluePotions != _blueSeen) { _blueGain = st.BluePotions > _blueSeen; _blueSeen = st.BluePotions; _blueT = 0f; PotionPops++; }
            float sec = Mathf.Max(0.05f, L.PotionPopSeconds);
            if (_redT >= 0f && (_redT += dt) >= sec) _redT = -1f;
            if (_blueT >= 0f && (_blueT += dt) >= sec) _blueT = -1f;
            RedFlashNow = PotionFlash(_redT, sec);
            BlueFlashNow = PotionFlash(_blueT, sec);
            Color text = _items != null ? _items.color : Color.white;
            Slot(st.RedPotions, RedFlashNow, _redGain, L.PotionPopRedDot, text, out var redDot, out var redHex);
            Slot(st.BluePotions, BlueFlashNow, _blueGain, L.PotionPopBlueDot, text, out var blueDot, out var blueHex);
            line = PotionLineText(st.RedPotions, st.BluePotions, st.Inventory != null ? st.Inventory.Count : 0, redDot, blueDot, redHex, blueHex);
        }

        static void Slot(int count, float flash, bool gain, Color dot, Color text, out Color dotOut, out string numHex)
        {
            var L = Look;
            bool empty = count <= 0;
            Color baseDot = empty ? L.PotionPopEmptyDot : dot;
            Color baseNum = empty ? L.PotionPopEmptyNumber : text;
            if (flash > 0.01f)
            {
                Color f = gain ? L.PotionPopGainFlash : L.PotionPopDrinkFlash;
                dotOut = Color.Lerp(baseDot, f, flash);
                numHex = ColorUtility.ToHtmlStringRGB(Color.Lerp(baseNum, f, flash));
                return;
            }
            dotOut = baseDot;
            numHex = empty ? ColorUtility.ToHtmlStringRGB(L.PotionPopEmptyNumber) : null;
        }

        internal void PotionPopResetForTest() { _redSeen = _blueSeen = -1; _redT = _blueT = -1f; RedFlashNow = BlueFlashNow = 0f; }
    }
}
