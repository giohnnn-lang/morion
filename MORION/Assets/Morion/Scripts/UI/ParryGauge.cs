using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Player;

namespace Morion
{
    // UI_PARRYGAUGE: her parry (PlayerController.Parry, key L) on screen: a small round slot on the left of the
    // skill hotbar, matching the ultimate's gauge on the right. It is full and lit when the parry is ready, empties
    // on a press and refills clockwise through the cooldown, and pops with a cool flash each time a bite is caught.
    // Key letter in the middle, a small caption under it. Tunables: LookProfile.ParryHud*. Boots itself; waits for
    // the hotbar.
    public class ParryGauge : MonoBehaviour
    {
        public static ParryGauge Instance { get; private set; }

        public bool Attached => _root != null;
        public float FillShown { get; private set; }
        public float ScaleShown => _root != null ? _root.localScale.x : 1f;
        public int Pops { get; private set; }

        RectTransform _root;
        Image _back, _fill, _ring, _flash;
        Text _key, _caption;
        PlayerController _ctl;
        float _scale = 1f, _vel, _seek, _flashA;
        int _parriesSeen = -1;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("ParryGauge").AddComponent<ParryGauge>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // Rule: where the slot sits on the hotbar row (x of its centre): just left of the row's left edge.
        public static float SlotX(float rowWidth, float gap, float size) => -(rowWidth * 0.5f + Mathf.Max(0f, gap) + size * 0.5f);

        void Build(RectTransform row)
        {
            var L = Look;
            float s = Mathf.Max(20f, L.ParryHudSize);
            Vector2 at = new Vector2(SlotX(row.rect.width, L.ParryHudOffset.x, s), L.ParryHudOffset.y);
            _root = IconSlot.Rect("ParryGauge", row, new Vector2(0.5f, 0.5f), at, new Vector2(s, s));
            _root.pivot = new Vector2(0.5f, 0.5f);
            _root.anchoredPosition = at;
            var circle = UiSkin.Rounded(s * 0.5f, 0f, true, 0.18f);
            _flash = Img("Flash", circle, Color.clear, -8f);
            _back = Img("Back", circle, L.HudBarBack, 0f);
            _fill = Img("Fill", circle, L.ParryHudFill, 3f);
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Radial360;
            _fill.fillOrigin = (int)Image.Origin360.Top;
            _fill.fillClockwise = true;
            _fill.fillAmount = 1f;
            _ring = Img("Ring", UiSkin.Rounded(s * 0.5f, 2.5f, false, 0f), new Color(0.92f, 0.97f, 1f, 0.9f), 0f);
            _key = IconSlot.Label("Key", _root, Mathf.RoundToInt(s * 0.38f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            _key.text = L.ParryHudKey;
            _caption = IconSlot.Label("Caption", _root, 12, TextAnchor.UpperCenter, new Vector2(0f, 0f), new Vector2(1f, 0f));
            var cr = _caption.rectTransform;
            cr.offsetMin = new Vector2(-20f, -20f); cr.offsetMax = new Vector2(20f, -2f);
            _caption.text = L.ParryHudCaption;
            FillShown = 1f;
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
                _parriesSeen = _ctl.Parries;
            }
            if (_root == null)
            {
                if (!L.ParryHudEnabled) return;
                var rowGo = GameObject.Find("SkillHotbarRow");
                if (rowGo == null) return;
                Build((RectTransform)rowGo.transform);
            }
            bool show = L.ParryHudEnabled && !MenuState.AnyOpen;
            if (_root.gameObject.activeSelf != show) _root.gameObject.SetActive(show);
            if (!show) return;

            var row = _root.parent as RectTransform;
            if (row != null) _root.anchoredPosition = new Vector2(SlotX(row.rect.width, L.ParryHudOffset.x, _root.sizeDelta.x), L.ParryHudOffset.y);

            float dt = Time.unscaledDeltaTime;
            FillShown = _ctl.ParryReadyShare;
            _fill.fillAmount = FillShown;
            bool ready = FillShown >= 0.999f;
            _fill.color = ready ? L.ParryHudReadyFill : L.ParryHudFill;
            _key.color = ready ? Color.white : new Color(0.9f, 0.95f, 1f, 0.6f);

            if (_ctl.Parries != _parriesSeen)
            {
                _parriesSeen = _ctl.Parries;
                Pops++;
                _scale = Mathf.Max(_scale, L.ParryHudPop);
                _flashA = 1f;
            }
            float acc = (1f - _scale) * 220f - _vel * 18f;
            _vel += acc * dt; _scale += _vel * dt;
            _root.localScale = new Vector3(_scale, _scale, 1f);
            _flashA = Mathf.Max(0f, _flashA - dt / Mathf.Max(0.05f, L.ParryHudFlashSeconds));
            var g = L.ParryHudFlash;
            _flash.color = new Color(g.r, g.g, g.b, g.a * _flashA);
        }
    }
}
