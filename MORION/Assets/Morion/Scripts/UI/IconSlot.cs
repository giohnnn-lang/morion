using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Data;

namespace Morion
{
    // Icon lookup: the asset's Icon field first, then Resources/MorionIcons/<Items|Skills>/<id>.
    public static class IconLibrary
    {
        static readonly Dictionary<string, Texture2D> Cache = new();

        // The item itself (cut out of its card art) when LookProfile.CutoutItemIcons is on, else the card icon.
        public static Texture2D Item(ItemData d)
        {
            if (d == null) return null;
            if (UseCutouts) { var cut = Load("MorionIcons/ItemsCut/" + d.Id); if (cut != null) return cut; }
            return ItemCard(d);
        }
        // The original framed card art.
        public static Texture2D ItemCard(ItemData d) => d == null ? null : d.Icon != null ? d.Icon : Load("MorionIcons/Items/" + d.Id);

        static LookProfile _look;
        static bool UseCutouts
        {
            get
            {
                var dir = Morion.Systems.LookDirector.Instance;
                if (dir != null && dir.Data != null) return dir.Data.CutoutItemIcons;
                if (_look == null) _look = LookProfile.LoadOrDefault();
                return _look.CutoutItemIcons;
            }
        }
        public static Texture2D Skill(SkillData s) => s == null ? null : s.Icon != null ? s.Icon : Load("MorionIcons/Skills/" + s.Id);

        static Texture2D Load(string path)
        {
            if (!Cache.TryGetValue(path, out var t)) { t = Resources.Load<Texture2D>(path); Cache[path] = t; }
            return t;
        }

        public static Color RarityColor(Rarity r) => r switch
        {
            Rarity.Common => new Color(0.78f, 0.80f, 0.84f),
            Rarity.Fine => new Color(0.45f, 0.88f, 0.45f),
            Rarity.Rare => new Color(0.40f, 0.70f, 1.00f),
            Rarity.Epic => new Color(0.80f, 0.52f, 1.00f),
            Rarity.Legendary => new Color(1.00f, 0.70f, 0.28f),
            _ => new Color(1.00f, 0.44f, 0.44f)
        };
    }

    // One square slot: frame, icon, bottom-up shade (cooldown), and three corner labels.
    public class IconSlot
    {
        public RectTransform Root;
        public Image Frame;
        public Image Back;
        public RawImage Icon;
        public RectTransform Shade;
        public Text TopLeft, TopRight, Bottom;

        static Font _font;
        public static Font UIFont => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        static RectTransform Fill(string name, Transform parent, float inset)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Text Label(string name, Transform parent, int size, TextAnchor align, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(4, 2); rt.offsetMax = new Vector2(-4, -2);
            var t = go.GetComponent<Text>();
            t.font = UIFont; t.fontSize = size; t.alignment = align; t.color = Color.white;
            t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            go.GetComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            UiSkin.Text(t);
            return t;
        }

        public static IconSlot Create(string name, Transform parent, Vector2 anchor, Vector2 pos, float size)
        {
            var s = new IconSlot();
            s.Root = Rect(name, parent, anchor, pos, new Vector2(size, size));
            s.Frame = s.Root.gameObject.AddComponent<Image>();
            s.Frame.raycastTarget = false;
            bool skin = UiSkin.On;
            s.Back = Fill("Back", s.Root, skin ? 3f : 2f).gameObject.AddComponent<Image>();
            s.Back.color = new Color(0.06f, 0.05f, 0.10f, 0.95f); s.Back.raycastTarget = false;
            s.Icon = Fill("Icon", s.Root, skin ? Mathf.Max(4f, size * 0.07f) : 3f).gameObject.AddComponent<RawImage>();
            s.Icon.raycastTarget = false;
            s.Shade = Fill("Shade", s.Root, 3f);
            s.Shade.anchorMax = new Vector2(1, 0); // height set by SetShade
            var shadeImg = s.Shade.gameObject.AddComponent<Image>();
            shadeImg.color = skin ? new Color(0.16f, 0.09f, 0.08f, 0.62f) : new Color(0.02f, 0.02f, 0.06f, 0.72f); shadeImg.raycastTarget = false;
            UiSkin.Slot(s.Frame, s.Back, shadeImg);
            int fs = Mathf.Max(11, Mathf.RoundToInt(size * 0.2f));
            s.TopLeft = Label("TL", s.Root, fs, TextAnchor.UpperLeft, Vector2.zero, Vector2.one);
            s.TopRight = Label("TR", s.Root, fs, TextAnchor.UpperRight, Vector2.zero, Vector2.one);
            s.Bottom = Label("B", s.Root, fs, TextAnchor.LowerCenter, Vector2.zero, Vector2.one);
            return s;
        }

        // 0 = no shade, 1 = fully covered (from the bottom up).
        public void SetShade(float frac) => Shade.anchorMax = new Vector2(1, Mathf.Clamp01(frac));

        // Skill art is painted on a square tile with its own dark border: show only the inner picture.
        public bool CardCrop;
        const float CropInset = 0.085f;

        public void Set(Texture2D icon, Color frame, Color tint)
        {
            Icon.texture = icon; Icon.enabled = icon != null; Icon.color = tint;
            Icon.uvRect = CardCrop && UiSkin.On ? new Rect(CropInset, CropInset, 1f - 2f * CropInset, 1f - 2f * CropInset) : new Rect(0, 0, 1, 1);
            Frame.color = UiSkin.SoftFrame(frame);
        }
    }
}
