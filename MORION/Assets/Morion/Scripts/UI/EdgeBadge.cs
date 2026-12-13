using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Player;

namespace Morion
{
    // UI_EDGEBADGE: while her blade is frosted after an ice nova (PlayerController.FrostEdge) or keeps the fire after a
    // fireball (PlayerController.EmberEdge), a small round badge sits over the parry slot, filled in that element's
    // colour and running down clockwise with the time left, with a one-word caption; it pops in when an edge starts
    // or changes and is hidden otherwise. Tunables: LookProfile.EdgeBadge*. Boots itself; waits for the hotbar.
    public class EdgeBadge : MonoBehaviour
    {
        public const int None = 0, Frost = 1, Ember = 2;
        public static EdgeBadge Instance { get; private set; }

        public bool Attached => _root != null;
        public int Shown { get; private set; }
        public float FillShown { get; private set; }
        public int Pops { get; private set; }

        RectTransform _root;
        Image _back, _fill;
        Text _caption;
        PlayerController _ctl;
        float _scale = 1f, _vel, _seek;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("EdgeBadge").AddComponent<EdgeBadge>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // Rules.
        // Which edge to show: the one with time left (the longer, if somehow both).
        public static int EdgeKind(float frostLeft, float emberLeft)
        {
            if (frostLeft <= 0f && emberLeft <= 0f) return None;
            return emberLeft >= frostLeft ? Ember : Frost;
        }
        // Where its centre sits above the parry slot's centre (y, px).
        public static float BadgeY(float slotY, float slotSize, float gap, float size) => slotY + slotSize * 0.5f + Mathf.Max(0f, gap) + size * 0.5f;

        void Build(RectTransform row)
        {
            var L = Look;
            float s = Mathf.Max(12f, L.EdgeBadgeSize);
            _root = IconSlot.Rect("EdgeBadge", row, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s, s));
            _root.pivot = new Vector2(0.5f, 0.5f);
            var circle = UiSkin.Rounded(s * 0.5f, 0f, true, 0.18f);
            _back = Img("Back", circle, L.HudBarBack, 0f);
            _fill = Img("Fill", circle, L.EdgeBadgeFrost, 2.5f);
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Radial360;
            _fill.fillOrigin = (int)Image.Origin360.Top;
            _fill.fillClockwise = true;
            _caption = IconSlot.Label("Caption", _root, 11, TextAnchor.LowerCenter, new Vector2(0f, 1f), new Vector2(1f, 1f));
            var cr = _caption.rectTransform;
            cr.offsetMin = new Vector2(-16f, 1f); cr.offsetMax = new Vector2(16f, 16f);
            _root.gameObject.SetActive(false);
        }

        Image Img(string name, Sprite sprite, Color color, float inset)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.type = Image.Type.Simple; img.preserveAspect = true;
            img.color = color; img.raycastTarget = false;
            return img;
        }

        void Update()
        {
            var L = Look;
            if (_ctl == null)
            {
                _seek -= Time.unscaledDeltaTime;
                if (_seek > 0f) return;
                _seek = 1f;
                _ctl = FindAnyObjectByType<PlayerController>();
                if (_ctl == null) return;
            }
            if (_root == null)
            {
                if (!L.EdgeBadgeEnabled) return;
                var rowGo = GameObject.Find("SkillHotbarRow");
                if (rowGo == null) return;
                Build((RectTransform)rowGo.transform);
            }
            float frost = _ctl.FrostEdgeLeft, ember = _ctl.EmberEdgeLeft;
            int kind = L.EdgeBadgeEnabled ? EdgeKind(frost, ember) : None;
            bool show = kind != None && !MenuState.AnyOpen;
            if (kind != Shown)
            {
                if (kind != None) { Pops++; _scale = Mathf.Max(_scale, L.EdgeBadgePop); }
                Shown = kind;
            }
            if (_root.gameObject.activeSelf != show) _root.gameObject.SetActive(show);
            if (!show) { FillShown = 0f; return; }

            var row = _root.parent as RectTransform;
            float slot = Mathf.Max(20f, L.ParryHudSize), s = _root.sizeDelta.x;
            if (row != null)
                _root.anchoredPosition = new Vector2(ParryGauge.SlotX(row.rect.width, L.ParryHudOffset.x, slot), BadgeY(L.ParryHudOffset.y, slot, L.EdgeBadgeGap, s));
            float left = kind == Ember ? ember : frost;
            float len = kind == Ember ? _ctl.EmberEdgeLength : _ctl.FrostEdgeLength;
            FillShown = Mathf.Clamp01(left / Mathf.Max(0.01f, len));
            _fill.fillAmount = FillShown;
            _fill.color = kind == Ember ? L.EdgeBadgeEmber : L.EdgeBadgeFrost;
            _caption.text = kind == Ember ? L.EdgeBadgeEmberCaption : L.EdgeBadgeFrostCaption;

            float dt = Time.unscaledDeltaTime;
            float acc = (1f - _scale) * 220f - _vel * 18f;
            _vel += acc * dt; _scale += _vel * dt;
            _root.localScale = new Vector3(_scale, _scale, 1f);
        }
    }
}
