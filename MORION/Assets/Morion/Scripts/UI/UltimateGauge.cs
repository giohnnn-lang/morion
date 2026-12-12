using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Player;

namespace Morion
{
    // The ultimate's gauge on screen: a round gauge beside the skill hotbar (under the same HUD canvas, so it scales
    // with it) that fills clockwise as the ultimate charges. The shown fill eases up and drains at once on a cast.
    // When full it pops, turns brighter and breathes with a warm glow around it. Key letter in the middle, a small
    // caption under it. Tunables: LookProfile.UltHud (UltHud*). Boots itself; waits until the hotbar exists.
    public class UltimateGauge : MonoBehaviour
    {
        public static UltimateGauge Instance { get; private set; }

        public bool Attached => _root != null;
        public float FillShown { get; private set; }
        public float GlowShown => _glow != null ? _glow.color.a : 0f;
        public float ScaleShown => _root != null ? _root.localScale.x : 1f;
        public int Pops { get; private set; }

        RectTransform _root;
        Image _back, _fill, _ring, _glow;
        Text _key, _caption;
        float _scale = 1f, _vel, _seek, _pulseT;
        bool _wasFull;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("UltimateGauge").AddComponent<UltimateGauge>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---- pure rules ---------------------------------------------------------------------------------------
        // The shown fill: eases up toward the gauge, drops to it at once when the gauge falls (a cast).
        public static float FillFollow(float shown, float target, float dt, float rate)
        {
            if (target <= shown) return target;
            return Mathf.MoveTowards(shown, target, Mathf.Max(0.01f, rate) * Mathf.Max(0f, dt) * Mathf.Max(0.05f, target - shown + 0.1f));
        }

        // Scale while full: breathes between 1 and 1 + pulse; 1 when not full.
        public static float Breath(float t, bool full, float pulse, float hz)
            => full ? 1f + Mathf.Max(0f, pulse) * (0.5f - 0.5f * Mathf.Cos(t * Mathf.Max(0f, hz) * 2f * Mathf.PI)) : 1f;

        // ---- build ----------------------------------------------------------------------------------------------
        void Build(RectTransform row)
        {
            var L = Look;
            float s = Mathf.Max(24f, L.UltHudSize);
            Vector2 at = new Vector2(row.rect.width * 0.5f + L.UltHudOffset.x + s * 0.5f, L.UltHudOffset.y);
            _root = IconSlot.Rect("UltimateGauge", row, new Vector2(0.5f, 0.5f), at, new Vector2(s, s));
            _root.pivot = new Vector2(0.5f, 0.5f);
            _root.anchoredPosition = at;
            var circle = UiSkin.Rounded(s * 0.5f, 0f, true, 0.18f);

            _glow = Img("Glow", circle, Color.clear, -10f);
            _back = Img("Back", circle, L.HudBarBack, 0f);
            _fill = Img("Fill", circle, L.UltHudFill, 4f);
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Radial360;
            _fill.fillOrigin = (int)Image.Origin360.Top;
            _fill.fillClockwise = true;
            _fill.fillAmount = 0f;
            _ring = Img("Ring", UiSkin.Rounded(s * 0.5f, 3f, false, 0f), new Color(1f, 0.97f, 0.88f, 0.95f), 0f);
            _ring.type = Image.Type.Simple;

            _key = IconSlot.Label("Key", _root, Mathf.RoundToInt(s * 0.36f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            _key.text = L.UltHudKey;
            _caption = IconSlot.Label("Caption", _root, 12, TextAnchor.UpperCenter, new Vector2(0f, 0f), new Vector2(1f, 0f));
            var cr = _caption.rectTransform;
            cr.offsetMin = new Vector2(-20f, -20f); cr.offsetMax = new Vector2(20f, -2f);
            _caption.text = L.UltHudCaption;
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

        // ---- update ---------------------------------------------------------------------------------------------
        void Update()
        {
            var L = Look;
            var u = UltimateStrike.Instance;
            if (_root == null)
            {
                _seek -= Time.unscaledDeltaTime;
                if (_seek > 0f || !L.UltHudEnabled || u == null) return;
                _seek = 1f;
                var rowGo = GameObject.Find("SkillHotbarRow");
                if (rowGo == null) return;
                Build((RectTransform)rowGo.transform);
            }
            bool show = L.UltHudEnabled && u != null && !MenuState.AnyOpen;
            if (_root.gameObject.activeSelf != show) _root.gameObject.SetActive(show);
            if (!show) return;

            // follow the hotbar's width (it can gain slots later)
            var row = _root.parent as RectTransform;
            if (row != null) _root.anchoredPosition = new Vector2(row.rect.width * 0.5f + L.UltHudOffset.x + _root.sizeDelta.x * 0.5f, L.UltHudOffset.y);

            float dt = Time.unscaledDeltaTime;
            float target = u.Now == UltimateStrike.Phase.Ready ? u.Gauge : 0f;
            FillShown = FillFollow(FillShown, target, dt, L.UltHudRise);
            _fill.fillAmount = FillShown;
            bool full = u.Full && u.Now == UltimateStrike.Phase.Ready && FillShown >= 0.999f;
            _fill.color = full ? L.UltHudFullFill : L.UltHudFill;
            if (full && !_wasFull) { Pops++; _scale = Mathf.Max(_scale, L.UltHudPop); _pulseT = 0f; }
            _wasFull = full;

            // spring back from a pop, then breathe while full
            _pulseT += dt;
            float rest = Breath(_pulseT, full, L.UltHudPulse, L.UltHudPulseHz);
            float acc = (rest - _scale) * 220f - _vel * 18f;
            _vel += acc * dt; _scale += _vel * dt;
            _root.localScale = new Vector3(_scale, _scale, 1f);

            var g = L.UltHudGlow;
            float glowA = full ? g.a * (0.55f + 0.45f * (0.5f - 0.5f * Mathf.Cos(_pulseT * Mathf.Max(0f, L.UltHudPulseHz) * 2f * Mathf.PI))) : 0f;
            _glow.color = new Color(g.r, g.g, g.b, Mathf.Clamp01(glowA));
            _key.color = full ? new Color(1f, 0.98f, 0.9f) : new Color(1f, 0.93f, 0.8f, 0.75f);
        }
    }
}
