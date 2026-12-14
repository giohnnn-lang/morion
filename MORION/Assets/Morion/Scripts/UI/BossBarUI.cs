using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Player;

namespace Morion
{
    // Boss HP bar: appears top-center when the player is near the boss (XPReward>=100 heuristic).
    public partial class BossBarUI : MonoBehaviour
    {
        public static BossBarUI Instance { get; private set; }
        // whether the bar is meant to show (it may still be fading in or out; see BossBarUI.Intro)
        public bool BarVisible => _panel != null && _wantShow;
        public float FillAmount => _fill != null ? _fill.fillAmount : 0f;

        GameObject _panel;
        Image _fill;
        Text _name;
        MonsterAI _boss;
        Combatant _body;
        PlayerController _player;

        public static BossBarUI Ensure()
        {
            if (Instance != null) return Instance;
            var canvas = GameObject.Find("HUDCanvas");
            var go = new GameObject("BossBarUI", typeof(RectTransform));
            if (canvas != null) go.transform.SetParent(canvas.transform, false);
            return go.AddComponent<BossBarUI>();
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            _player = FindFirstObjectByType<PlayerController>();
            foreach (var ai in FindObjectsByType<MonsterAI>(FindObjectsInactive.Include))
                if (ai.Data != null && ai.Data.XPReward >= 100) { _boss = ai; break; }
            if (_boss != null)
            {
                _body = _boss.GetComponent<Combatant>();
                Build(_boss.Data.DisplayName);
            }
        }

        void Build(string bossName)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) { try { font = Font.CreateDynamicFontFromOSFont("Arial", 20); } catch { } }
            _panel = new GameObject("BossBar", typeof(RectTransform), typeof(Image));
            _panel.transform.SetParent(transform, false);
            var rt = (RectTransform)_panel.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(540f, 62f);
            rt.anchoredPosition = new Vector2(0f, -48f);
            _panel.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 0.85f);

            var nameGo = new GameObject("Name", typeof(RectTransform), typeof(Text));
            nameGo.transform.SetParent(_panel.transform, false);
            var nt = nameGo.GetComponent<Text>();
            nt.text = bossName; nt.font = font; nt.fontSize = 22; nt.color = Color.white;
            nt.alignment = TextAnchor.MiddleCenter;
            var nr = (RectTransform)nameGo.transform;
            nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 1f);
            nr.sizeDelta = new Vector2(500f, 28f);
            nr.anchoredPosition = new Vector2(0f, -16f);
            _name = nt;

            var bgGo = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(_panel.transform, false);
            var br = (RectTransform)bgGo.transform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 1f);
            br.sizeDelta = new Vector2(500f, 20f);
            br.anchoredPosition = new Vector2(0f, -44f);
            bgGo.GetComponent<Image>().color = new Color(0.25f, 0.08f, 0.08f, 0.95f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(bgGo.transform, false);
            var fr = (RectTransform)fillGo.transform;
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
            fr.offsetMin = fr.offsetMax = Vector2.zero;
            _fill = fillGo.GetComponent<Image>();
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Horizontal;
            _fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _fill.color = new Color(0.85f, 0.25f, 0.2f, 1f);
            _fill.fillAmount = 1f;
            if (UiSkin.On) SkinWarm(bgGo.GetComponent<Image>(), nt);
            BuildBreakStrip();   // thin break gauge under the HP bar (BossBarUI.Break.cs)
            _panel.SetActive(false);
        }

        void Update()
        {
            if (_boss == null || _body == null || _player == null) return;
            bool alive = !_body.IsDead;
            float dist = Vector3.Distance(_player.transform.position, _boss.transform.position);
            bool show = (alive && dist < 20f) || (alive && ForceShowForTest);
            float frac = _body.MaxHP > 0f ? Mathf.Clamp01(_body.HP / _body.MaxHP) : 0f;
            // fade/slide in with an intro the first time in a while, fade out when leaving (BossBarUI.Intro.cs)
            if (!StepShow(show, frac)) return;
            StepBreakStrip();
            StepRage();   // BossBarUI.Rage: an enraged boss's bar burns orange
            StepHitJolt(frac);   // BossBarUI.HitJolt: the bar jolts when the boss is hurt, the lost chunk flashes
            StepNotch(frac);   // BossBarUI.Notch: a mark where the boss will enrage, pulsing as HP nears it
            if (_fill == null) return;
            if (_trail == null) { _fill.fillAmount = frac; return; }
            // skinned: rounded bar glides down and leaves a pale trail (same feel as the HUD card)
            var L = UiSkin.Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (frac < _target - 0.001f) _trailWait = Mathf.Max(0.01f, L.HudTrailDelay);
            _target = frac;
            _shown = Mathf.Lerp(_shown, frac, 1f - Mathf.Exp(-Mathf.Max(1f, L.HudFillSharpness) * dt));
            if (IntroSweeping) { _shown = IntroFill(frac); _trailShown = _shown; _trailWait = 0f; }
            if (_trailShown < _shown) _trailShown = _shown;
            else if ((_trailWait -= dt) <= 0f) _trailShown = Mathf.Max(_shown, _trailShown - Mathf.Max(0.05f, L.HudTrailSpeed) * dt);
            _fill.rectTransform.anchorMax = new Vector2(_shown, 1f); _fill.enabled = _shown > 0.005f;
            _trail.rectTransform.anchorMax = new Vector2(_trailShown, 1f); _trail.enabled = _trailShown > 0.005f;
        }

        partial void BuildBreakStrip();
        partial void StepBreakStrip();
        partial void StepRage();
        partial void StepHitJolt(float frac);
        partial void StepNotch(float frac);

        Image _trail;
        float _shown = 1f, _trailShown = 1f, _target = 1f, _trailWait;

        // Warm rounded panel and bar instead of the dark box (UiSkin on).
        void SkinWarm(Image back, Text title)
        {
            var L = UiSkin.Look;
            UiSkin.Panel(_panel.GetComponent<Image>());
            UiSkin.Text(title);
            title.color = new Color(1f, 0.93f, 0.8f);
            var hudFont = FindFirstObjectByType<HudController>();
            if (hudFont != null && hudFont.StatsText != null && hudFont.StatsText.font != null) title.font = hudFont.StatsText.font;
            back.sprite = UiSkin.Rounded(10f, 0f, true, 0f); back.type = Image.Type.Sliced; back.color = L.HudBarBack;
            var tr = new GameObject("Trail", typeof(RectTransform), typeof(Image));
            tr.transform.SetParent(back.transform, false);
            tr.transform.SetSiblingIndex(0);
            _trail = tr.GetComponent<Image>();
            foreach (var img in new[] { _trail, _fill })
            {
                var rt = img.rectTransform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0f, 0.5f);
                rt.offsetMin = new Vector2(2f, 2f); rt.offsetMax = new Vector2(-2f, -2f);
                img.type = Image.Type.Sliced; img.sprite = UiSkin.Rounded(8f, 0f, true, 0.25f); img.raycastTarget = false;
            }
            _trail.color = L.HudTrail;
            _fill.color = L.HudHp;
        }
    }
}
