using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Player;

namespace Morion
{
    // The top-left status card: a round level badge, HP / MP bars with their numbers, a thin XP bar, and a row
    // with gold, potions and bag count. Built from code on the HUD canvas next to the old stats text, which is
    // hidden while this is on (its text keeps updating for anything that reads it). Small touches that make
    // the numbers feel alive: bars glide to their value, a lost chunk of HP stays as a pale trail for a moment
    // before it slides away, HP pulses when low, the badge pops on level up and gold counts to its new value.
    // All colours and timings come from LookProfile.Hud*. HudSkinEnabled=false = the old text box.
    public partial class HudPanel : MonoBehaviour
    {
        public RectTransform Root { get; private set; }
        public float HpShown { get; private set; }      // 0..1 drawn
        public float HpTrailShown { get; private set; } // 0..1 drawn
        public float MpShown { get; private set; }
        public float XpShown { get; private set; }
        public int LevelPops { get; private set; }
        public int GoldShown => Mathf.RoundToInt(_goldValue);

        Image _hpFill, _hpTrail, _mpFill, _xpFill, _badge;
        Text _lv, _job, _hpText, _mpText, _goldText, _items;
        RectTransform _hpArea, _mpArea, _xpArea, _badgeRt;
        float _hpTarget = 1f, _trailWait, _badgeScale = 1f, _badgeVel, _goldFrom, _goldTo, _goldT = 1f, _goldValue;
        int _level = -1;
        bool _built;

        static LookProfile Look => UiSkin.Look;

        public static HudPanel Ensure(HudController hud)
        {
            if (hud == null || hud.StatsText == null) return null;
            var p = hud.GetComponent<HudPanel>();
            if (p == null) p = hud.gameObject.AddComponent<HudPanel>();   // (Unity's fake null defeats ??)
            if (!p._built) p.Build(hud.StatsText);
            return p;
        }

        void Build(Text stats)
        {
            var L = Look;
            var font = stats.font;
            var parent = stats.transform.parent;
            var go = new GameObject("HudCard", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(stats.transform.GetSiblingIndex());
            Root = (RectTransform)go.transform;
            Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(0f, 1f);
            Root.anchoredPosition = L.HudOffset; Root.sizeDelta = L.HudSize;
            var bg = go.GetComponent<Image>(); bg.raycastTarget = false;
            UiSkin.Panel(bg);

            float h = L.HudSize.y;
            // level badge (round)
            float bd = Mathf.Min(70f, h - 40f);
            var badgeGo = Child("Badge", Root, new Vector2(12f, -12f), new Vector2(bd, bd));
            _badgeRt = (RectTransform)badgeGo.transform;
            _badgeRt.pivot = new Vector2(0.5f, 0.5f); _badgeRt.anchoredPosition = new Vector2(12f + bd * 0.5f, -12f - bd * 0.5f);
            _badge = badgeGo.AddComponent<Image>(); _badge.raycastTarget = false;
            _badge.sprite = UiSkin.Rounded(48f, 0f, true, 0.2f); _badge.type = Image.Type.Sliced; _badge.color = L.HudBadge;
            var ring = Child("Ring", _badgeRt, Vector2.zero, Vector2.zero).AddComponent<Image>();
            Stretch(ring.rectTransform, 3f); ring.raycastTarget = false;
            ring.sprite = UiSkin.Rounded(46f, 3f, false, 0f); ring.type = Image.Type.Sliced; ring.color = new Color(1f, 0.97f, 0.88f, 0.95f);
            _lv = Label("Lv", _badgeRt, font, 26, TextAnchor.MiddleCenter, new Color(0.36f, 0.2f, 0.12f));
            Stretch(_lv.rectTransform, 0f); _lv.rectTransform.offsetMin = new Vector2(0f, -4f);
            var lvCap = Label("LvCap", _badgeRt, font, 11, TextAnchor.UpperCenter, new Color(0.45f, 0.27f, 0.16f));
            Stretch(lvCap.rectTransform, 0f); lvCap.rectTransform.offsetMax = new Vector2(0f, -6f); lvCap.text = "Lv";

            float x0 = 12f + bd + 12f, w = L.HudSize.x - x0 - 14f;
            _job = Label("Job", Root, font, 15, TextAnchor.UpperLeft, new Color(1f, 0.93f, 0.8f));
            Place(_job.rectTransform, new Vector2(x0, -9f), new Vector2(w, 20f));
            _hpArea = Bar("Hp", new Vector2(x0, -31f), new Vector2(w, 20f), L.HudHp, out _hpFill, out _hpTrail, L);
            _hpText = Label("HpText", _hpArea, font, 13, TextAnchor.MiddleCenter, Color.white);
            Stretch(_hpText.rectTransform, 0f);
            _mpArea = Bar("Mp", new Vector2(x0, -55f), new Vector2(w, 14f), L.HudMp, out _mpFill, out _, L);
            _mpText = Label("MpText", _mpArea, font, 11, TextAnchor.MiddleCenter, Color.white);
            Stretch(_mpText.rectTransform, 0f);
            _xpArea = Bar("Xp", new Vector2(x0, -73f), new Vector2(w, 6f), L.HudXp, out _xpFill, out _, L);

            // bottom row: gold coin + amount, potions, bag
            float rowY = -(h - 30f);
            var coin = Child("Coin", Root, new Vector2(16f, rowY - 2f), new Vector2(16f, 16f)).AddComponent<Image>();
            coin.sprite = UiSkin.Rounded(8f, 0f, true, 0.25f); coin.type = Image.Type.Sliced; coin.color = new Color(1f, 0.83f, 0.32f); coin.raycastTarget = false;
            _goldText = Label("Gold", Root, font, 15, TextAnchor.MiddleLeft, new Color(1f, 0.9f, 0.6f));
            Place(_goldText.rectTransform, new Vector2(38f, rowY), new Vector2(90f, 20f));
            _items = Label("Items", Root, font, 14, TextAnchor.MiddleLeft, new Color(1f, 0.93f, 0.8f));
            _items.supportRichText = true;
            Place(_items.rectTransform, new Vector2(128f, rowY), new Vector2(L.HudSize.x - 140f, 20f));

            stats.enabled = false;
            var oldBg = parent != null ? parent.Find("StatsBg") : null;
            if (oldBg != null) oldBg.gameObject.SetActive(false);
            _built = true;
        }

        RectTransform Bar(string name, Vector2 pos, Vector2 size, Color fill, out Image fillImg, out Image trailImg, LookProfile L)
        {
            float r = Mathf.Max(3f, size.y * 0.5f);
            var back = Child(name, Root, pos, size).AddComponent<Image>();
            back.sprite = UiSkin.Rounded(r, 0f, true, 0f); back.type = Image.Type.Sliced; back.color = L.HudBarBack; back.raycastTarget = false;
            trailImg = Child(name + "Trail", back.rectTransform, Vector2.zero, Vector2.zero).AddComponent<Image>();
            trailImg.sprite = UiSkin.Rounded(r, 0f, true, 0f); trailImg.type = Image.Type.Sliced; trailImg.color = L.HudTrail; trailImg.raycastTarget = false;
            fillImg = Child(name + "Fill", back.rectTransform, Vector2.zero, Vector2.zero).AddComponent<Image>();
            fillImg.sprite = UiSkin.Rounded(r, 0f, true, 0.3f); fillImg.type = Image.Type.Sliced; fillImg.color = fill; fillImg.raycastTarget = false;
            Span(trailImg.rectTransform, 0f); Span(fillImg.rectTransform, 0f);
            return back.rectTransform;
        }

        // values from HudController.Refresh, every frame
        public void Show(PlayerController player, float hp, float maxHp, float mp, float maxMp)
        {
            if (!_built || player == null || player.State == null) return;
            var L = Look;
            var st = player.State;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float follow = 1f - Mathf.Exp(-Mathf.Max(1f, L.HudFillSharpness) * dt);
            bool first = _level < 0;   // first frame: draw values as they are, no animation

            float hpFrac = maxHp > 0f ? Mathf.Clamp01(hp / maxHp) : 0f;
            if (hpFrac < _hpTarget - 0.001f) _trailWait = Mathf.Max(0.01f, L.HudTrailDelay);   // took a hit: hold the trail
            _hpTarget = hpFrac;
            if (first) { HpShown = HpTrailShown = hpFrac; }
            HpShown = Mathf.Lerp(HpShown, hpFrac, follow);
            if (Mathf.Abs(HpShown - hpFrac) < 0.002f) HpShown = hpFrac;
            if (HpTrailShown < HpShown) HpTrailShown = HpShown;
            else if ((_trailWait -= dt) <= 0f) HpTrailShown = Mathf.Max(HpShown, HpTrailShown - Mathf.Max(0.05f, L.HudTrailSpeed) * dt);

            float mpFrac = maxMp > 0f ? Mathf.Clamp01(mp / maxMp) : 0f;
            MpShown = first ? mpFrac : Mathf.Lerp(MpShown, mpFrac, follow);
            int need = Mathf.Max(1, Morion.Core.LevelCurve.XPToNext(st.Level));
            float xpFrac = Mathf.Clamp01(st.XP / (float)need);
            XpShown = first || xpFrac < XpShown - 0.5f ? xpFrac : Mathf.Lerp(XpShown, xpFrac, follow);

            Fill(_hpFill, HpShown); Fill(_hpTrail, HpTrailShown); Fill(_mpFill, MpShown); Fill(_xpFill, XpShown);
            bool low = hpFrac > 0f && hpFrac <= L.HudLowHp;
            float pulse = low ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f) : 0f;
            _hpFill.color = low ? Color.Lerp(L.HudHpLow, Color.white, pulse * 0.25f) : L.HudHp;
            _mpFill.color = L.HudMp; _xpFill.color = L.HudXp;
            StepHealGlow(hpFrac, dt, first);   // HudPanel.HealGlow: HP she gets back glows green on the bar
            _hpText.text = $"{Mathf.CeilToInt(hp)} / {Mathf.RoundToInt(maxHp)}";
            _mpText.text = $"{Mathf.RoundToInt(mp)} / {Mathf.RoundToInt(maxMp)}";
            StepMpShort(maxMp, dt);   // HudPanel.MpShort: a skill turned down for want of mana: bar shakes, the missing part blinks

            // level badge pops on level up (spring back to 1)
            if (!first && st.Level > _level) { _badgeScale = Mathf.Max(1f, L.HudLevelPop); _badgeVel = 0f; LevelPops++; }
            _level = st.Level;
            _badgeVel += (-180f * (_badgeScale - 1f) - 16f * _badgeVel) * dt;
            _badgeScale += _badgeVel * dt;
            _badgeRt.localScale = new Vector3(_badgeScale, _badgeScale, 1f);
            _lv.text = st.Level.ToString();
            _job.text = st.CurrentJob != null ? st.CurrentJob.DisplayName : "모험가";

            // gold counts to its new value
            if (first) { _goldValue = _goldFrom = _goldTo = st.Gold; _goldT = 1f; }
            else if (st.Gold != Mathf.RoundToInt(_goldTo)) { _goldFrom = _goldValue; _goldTo = st.Gold; _goldT = 0f; }
            _goldT = Mathf.Min(1f, _goldT + dt / Mathf.Max(0.05f, L.HudGoldCountSeconds));
            _goldValue = Mathf.Lerp(_goldFrom, _goldTo, 1f - (1f - _goldT) * (1f - _goldT));
            _goldText.text = $"{Mathf.RoundToInt(_goldValue):N0}G";
            StepGoldPop(st, dt, first);   // HudPanel.GoldPop: "+N G" rises from the count, the coin bounces
            string line = $"<color=#F08070>●</color> {st.RedPotions} <size=11>R</size>   <color=#78B4F0>●</color> {st.BluePotions} <size=11>F</size>   가방 {st.Inventory.Count}";
            PotionLine(st, dt, first, ref line);   // HudPanel.PotionPop: a potion count that changes flashes, an empty one greys
            _items.text = line;

            StepXpGain(st, dt, first);   // HudPanel.XpGain: "+N XP" rises from the bar, its edge flashes
        }

        partial void StepXpGain(Morion.Systems.GameState st, float dt, bool first);
        partial void StepHealGlow(float hpFrac, float dt, bool first);
        partial void StepMpShort(float maxMp, float dt);
        partial void StepGoldPop(Morion.Systems.GameState st, float dt, bool first);
        partial void PotionLine(Morion.Systems.GameState st, float dt, bool first, ref string line);

        static void Fill(Image img, float frac)
        {
            if (img == null) return;
            var rt = img.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(frac), 1f);
            img.enabled = frac > 0.005f;
        }

        static GameObject Child(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, pos, size);
            return go;
        }

        static void Place(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        }

        // fill from the left edge; width set by anchorMax.x
        static void Span(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        }

        static Text Label(string name, Transform parent, Font font, int size, TextAnchor anchor, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = anchor; t.color = c; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            UiSkin.Text(t);
            return t;
        }
    }
}
