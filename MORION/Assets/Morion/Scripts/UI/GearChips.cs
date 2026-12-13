using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;
using Morion.Player;

namespace Morion
{
    // UI_GEARCHIPS: her worn gear's effects on screen. A row of small round chips sits over the parry slot, one for
    // each effect at work right now, packed from the left: the moon blade awake at night (filled by how dark it is),
    // the fox charm's burst after a dodge (emptying as it fades), the leaf circlet gathering mana (full), and the
    // spore ring resting after it healed her (emptying until it is ready). Each pops in as it appears. A letter in
    // the middle names it. Tunables: LookProfile.GearChip*. Boots itself; waits for the hotbar.
    public class GearChips : MonoBehaviour
    {
        public enum Kind { Moon, Fox, Leaf, Spore, Ward, Glow, Heat, Road, Luck }
        public const int KindCount = 9;
        public static GearChips Instance { get; private set; }

        public bool Attached => _root != null;
        public int ShownCount { get; private set; }
        public bool Shown(Kind k) => _chips != null && _chips[(int)k].Root != null && _chips[(int)k].Root.gameObject.activeSelf;
        public float FillOf(Kind k) => _chips != null && _chips[(int)k].Fill != null ? _chips[(int)k].Fill.fillAmount : 0f;

        struct Chip { public RectTransform Root; public Image Back, Fill; public Text Glyph; public float Scale, Vel; public bool Was; }
        RectTransform _root;
        Chip[] _chips;
        PlayerController _ctl;
        float _seek;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("GearChips").AddComponent<GearChips>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // Rule: each kind's fill now (0 = not shown).
        public static float FillFor(Kind k, float moonShare, float foxShare, bool leafOn, float sporeRest)
            => FillFor(k, moonShare, foxShare, leafOn, sporeRest, 0f);

        // UI_WARDCHIP: the guardian shield's ward too (its share left, emptying as it runs out).
        public static float FillFor(Kind k, float moonShare, float foxShare, bool leafOn, float sporeRest, float wardShare)
            => FillFor(k, moonShare, foxShare, leafOn, sporeRest, wardShare, 0f);

        // UI_GLOWCHIP: the dawn light lingering on her blade after her ultimate too (its share left).
        public static float FillFor(Kind k, float moonShare, float foxShare, bool leafOn, float sporeRest, float wardShare, float glowShare)
            => FillFor(k, moonShare, foxShare, leafOn, sporeRest, wardShare, glowShare, 0f);

        // UI_HEATCHIP: the iron longsword's heat too (its steps over the most it can hold).
        public static float FillFor(Kind k, float moonShare, float foxShare, bool leafOn, float sporeRest, float wardShare, float glowShare, float heatShare)
            => FillFor(k, moonShare, foxShare, leafOn, sporeRest, wardShare, glowShare, heatShare, 0f);

        // UI_ROADCHIP: the traveler's tunic's walking rhythm too (its share).
        public static float FillFor(Kind k, float moonShare, float foxShare, bool leafOn, float sporeRest, float wardShare, float glowShare, float heatShare, float roadShare)
            => FillFor(k, moonShare, foxShare, leafOn, sporeRest, wardShare, glowShare, heatShare, roadShare, 0f);

        // UI_LUCKCHIP: the wooden sword's count toward its next lucky blow too (full when the next one is lucky).
        public static float FillFor(Kind k, float moonShare, float foxShare, bool leafOn, float sporeRest, float wardShare, float glowShare, float heatShare, float roadShare, float luckShare)
        {
            switch (k)
            {
                case Kind.Moon: return Mathf.Clamp01(moonShare);
                case Kind.Fox: return Mathf.Clamp01(foxShare);
                case Kind.Leaf: return leafOn ? 1f : 0f;
                case Kind.Spore: return Mathf.Clamp01(sporeRest);
                case Kind.Ward: return Mathf.Clamp01(wardShare);
                case Kind.Glow: return Mathf.Clamp01(glowShare);
                case Kind.Heat: return Mathf.Clamp01(heatShare);
                case Kind.Road: return Mathf.Clamp01(roadShare);
                default: return Mathf.Clamp01(luckShare);
            }
        }

        // Rule: x of the i-th shown chip's centre, the row starting at `startX`.
        public static float ChipX(int i, float startX, float size, float gap) => startX + i * (Mathf.Max(0f, size) + Mathf.Max(0f, gap));

        void Build(RectTransform row)
        {
            var L = Look;
            float s = Mathf.Max(12f, L.GearChipSize);
            _root = IconSlot.Rect("GearChips", row, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s, s));
            _root.pivot = new Vector2(0.5f, 0.5f);
            _chips = new Chip[KindCount];
            var circle = UiSkin.Rounded(s * 0.5f, 0f, true, 0.18f);
            for (int i = 0; i < KindCount; i++)
            {
                var k = (Kind)i;
                var r = IconSlot.Rect("Chip" + k, _root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s, s));
                r.pivot = new Vector2(0.5f, 0.5f);
                var c = new Chip { Root = r, Scale = 1f };
                c.Back = Img(r, "Back", circle, L.HudBarBack, 0f);
                c.Fill = Img(r, "Fill", circle, ColorOf(L, k), 2f);
                c.Fill.type = Image.Type.Filled;
                c.Fill.fillMethod = Image.FillMethod.Radial360;
                c.Fill.fillOrigin = (int)Image.Origin360.Top;
                c.Fill.fillClockwise = true;
                c.Glyph = IconSlot.Label("Glyph", r, Mathf.RoundToInt(s * 0.46f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
                c.Glyph.text = GlyphOf(L, k);
                r.gameObject.SetActive(false);
                _chips[i] = c;
            }
        }

        static string GlyphOf(LookProfile L, Kind k) => k == Kind.Moon ? L.GearChipMoonGlyph : k == Kind.Fox ? L.GearChipFoxGlyph : k == Kind.Leaf ? L.GearChipLeafGlyph : k == Kind.Spore ? L.GearChipSporeGlyph : k == Kind.Ward ? L.GearChipWardGlyph : k == Kind.Glow ? L.GearChipGlowGlyph : k == Kind.Heat ? L.GearChipHeatGlyph : k == Kind.Road ? L.GearChipRoadGlyph : L.GearChipLuckGlyph;
        static Color ColorOf(LookProfile L, Kind k) => k == Kind.Moon ? L.GearChipMoonColor : k == Kind.Fox ? L.GearChipFoxColor : k == Kind.Leaf ? L.GearChipLeafColor : k == Kind.Spore ? L.GearChipSporeColor : k == Kind.Ward ? L.GearChipWardColor : k == Kind.Glow ? L.GearChipGlowColor : k == Kind.Heat ? L.GearChipHeatColor : k == Kind.Road ? L.GearChipRoadColor : L.GearChipLuckColor;

        static Image Img(RectTransform parent, string name, Sprite sprite, Color color, float inset)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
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
                if (!L.GearChipsEnabled) return;
                var rowGo = GameObject.Find("SkillHotbarRow");
                if (rowGo == null) return;
                Build((RectTransform)rowGo.transform);
            }
            bool show = L.GearChipsEnabled && !MenuState.AnyOpen;
            if (_root.gameObject.activeSelf != show) _root.gameObject.SetActive(show);
            if (!show) { ShownCount = 0; return; }

            var row = _root.parent as RectTransform;
            float s = _root.sizeDelta.x;
            float parryX = row != null ? ParryGauge.SlotX(row.rect.width, L.ParryHudOffset.x, Mathf.Max(20f, L.ParryHudSize)) : 0f;
            _root.anchoredPosition = new Vector2(parryX + L.GearChipOffset.x, L.ParryHudOffset.y + L.GearChipOffset.y);

            float moon = WeaponSlash.MoonShare(L, WeaponSlash.WeaponOf(_ctl.transform), WeaponSlash.NightNow);
            float dt = Time.unscaledDeltaTime;
            int n = 0;
            for (int i = 0; i < KindCount; i++)
            {
                ref var c = ref _chips[i];
                float f = FillFor((Kind)i, moon, _ctl.FoxShare, _ctl.LeafGathering, _ctl.SporeRestShare, _ctl.WardShare, UltimateStrike.Instance != null ? UltimateStrike.Instance.AfterglowShare : 0f, _ctl.TemperShare, _ctl.WayfarerShareNow, _ctl.NoviceLuckShare);
                bool on = f > 0.001f;
                if (c.Root.gameObject.activeSelf != on) c.Root.gameObject.SetActive(on);
                if (!on) { c.Was = false; continue; }
                if (!c.Was) { c.Was = true; c.Scale = Mathf.Max(c.Scale, L.GearChipPop); }
                c.Fill.fillAmount = f;
                c.Root.anchoredPosition = new Vector2(ChipX(n, 0f, s, L.GearChipGap), 0f);
                float acc = (1f - c.Scale) * 220f - c.Vel * 18f;
                c.Vel += acc * dt; c.Scale += c.Vel * dt;
                c.Root.localScale = new Vector3(c.Scale, c.Scale, 1f);
                n++;
            }
            ShownCount = n;
        }
    }
}
