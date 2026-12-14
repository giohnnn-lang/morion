using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    // While the heroine keeps landing hits, a counter at the right of the screen counts them: the number pops on
    // each hit, its colour warms as the chain grows, a short cheer shows at milestones, and a thin bar drains
    // toward the end of the chain. The chain ends after ComboWindow without a hit, or when she is hit herself;
    // then the counter slides out. Listens to Combatant.AnyDamaged. Tunables: LookProfile.Combo*.
    public class ComboCounter : MonoBehaviour
    {
        public static ComboCounter Instance { get; private set; }

        // read-outs for the self-test
        public int Count { get; private set; }
        public int Best { get; private set; }
        public float Alpha => _group != null ? _group.alpha : 0f;
        public float NumberScale => _num != null ? _num.rectTransform.localScale.x : 1f;
        public string NumberText => _num != null ? _num.text : "";
        public string CheerText => _cheer != null && _cheerT > 0f ? _cheer.text : "";
        public Color NumberColor => _num != null ? _num.color : Color.clear;
        // the chain as it stands now (0 once it has run out, even before Update clears it)
        public int ActiveCount => _since <= Look.ComboWindow ? Count : 0;
        public string LabelText => _label != null ? _label.text : "";
        public float TimeLeft01 => Count > 0 ? Mathf.Clamp01(1f - _since / Mathf.Max(0.1f, Look.ComboWindow)) : 0f;

        CanvasGroup _group;
        RectTransform _root, _bar;
        Text _num, _label, _cheer;
        float _since = 999f, _scale = 1f, _scaleVel, _show, _cheerT;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("ComboCounter").AddComponent<ComboCounter>();
            else Instance.End();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 2;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            Build();
        }

        void OnEnable() { Combatant.AnyDamaged += OnAnyDamaged; }
        void OnDisable() { Combatant.AnyDamaged -= OnAnyDamaged; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Build()
        {
            var L = Look;
            var go = new GameObject("Combo", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            _root = (RectTransform)go.transform;
            _root.anchorMin = _root.anchorMax = new Vector2(1f, 0.5f); _root.pivot = new Vector2(0.5f, 0.5f);
            _root.sizeDelta = new Vector2(260f, 140f);
            _group = go.GetComponent<CanvasGroup>(); _group.alpha = 0f; _group.blocksRaycasts = false; _group.interactable = false;
            var hud = FindAnyObjectByType<HudController>();
            Font font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // Slanted dark ink brush ribbon behind the gold combo label (JungleSilicon style).
            var ribGo = new GameObject("Ribbon", typeof(RectTransform), typeof(Image));
            ribGo.transform.SetParent(_root, false);
            var rrt = (RectTransform)ribGo.transform;
            rrt.anchorMin = rrt.anchorMax = rrt.pivot = new Vector2(0.5f, 0.5f);
            rrt.anchoredPosition = new Vector2(0f, -18f);
            rrt.sizeDelta = new Vector2(186f, 36f);
            rrt.localRotation = Quaternion.Euler(0f, 0f, -3.5f);
            var rimg = ribGo.GetComponent<Image>();
            rimg.sprite = UiSkin.Rounded(6f, 0f, false, 0f);
            rimg.type = Image.Type.Sliced;
            rimg.color = new Color(0.06f, 0.08f, 0.12f, 0.86f);
            rimg.raycastTarget = false;
            _num = MakeText("Number", font, L.ComboNumberSize, new Vector2(0f, 22f), TextAnchor.MiddleCenter);
            _num.fontStyle = FontStyle.Bold;
            _num.rectTransform.pivot = new Vector2(0.5f, 0.35f);
            _label = MakeText("Label", font, L.ComboLabelSize, new Vector2(0f, -18f), TextAnchor.MiddleCenter);
            _label.text = "COMBO";
            _label.fontStyle = FontStyle.Bold;
            _cheer = MakeText("Cheer", font, L.ComboLabelSize, new Vector2(0f, -58f), TextAnchor.MiddleCenter);
            var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(_root, false);
            _bar = (RectTransform)bar.transform;
            _bar.anchorMin = _bar.anchorMax = new Vector2(0.5f, 0.5f); _bar.pivot = new Vector2(0.5f, 0.5f);
            _bar.anchoredPosition = new Vector2(0f, -36f); _bar.sizeDelta = new Vector2(L.ComboBarWidth, 3f);
            bar.GetComponent<Image>().raycastTarget = false;
        }

        Text MakeText(string name, Font font, int size, Vector2 pos, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(260f, size + 14f);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = go.AddComponent<Outline>(); sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        internal void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (c == null || !Look.ComboEnabled) return;
            if (c.GetComponent<Morion.Player.PlayerController>() != null) { if (dmg > 0f) End(); return; }
            if (dmg <= 0f) return;
            Hit(crit);
        }

        public void Hit(bool crit)
        {
            var L = Look;
            if (_since > L.ComboWindow) Count = 0;
            Count++; _since = 0f;
            if (Count > Best) Best = Count;
            _scaleVel += (L.ComboPop - 1f) * (crit ? 1.4f : 1f) * 30f;
            _num.text = Count.ToString();
            if (L.ComboMilestones != null)
                for (int i = 0; i < L.ComboMilestones.Length; i++)
                    if (L.ComboMilestones[i] == Count)
                    {
                        _cheer.text = L.ComboCheers != null && i < L.ComboCheers.Length ? L.ComboCheers[i] : "";
                        _cheerT = L.ComboCheerSeconds;
                        _scaleVel += (L.ComboPop - 1f) * 30f;
                        if (L.ComboMilestoneSfx) Sfx.PlayQuestTick(Mathf.Clamp01((i + 1f) / L.ComboMilestones.Length));
                    }
        }

        public void End() { _since = 999f; Count = 0; }

        int _powerShown = -1;
        void ShowPower()
        {
            var hf = HitFeedback.Instance;
            int pct = Combatant.ComboPowerLive ? Mathf.RoundToInt((Combatant.ComboPowerMul(hf != null ? hf.Data : null, ActiveCount) - 1f) * 100f) : 0;
            if (pct == _powerShown) return;
            _powerShown = pct;
            string fmt = hf != null && hf.Data != null ? hf.Data.ComboPowerLabel : null;
            string line = "";
            if (pct > 0 && !string.IsNullOrEmpty(fmt)) { try { line = string.Format(fmt, pct); } catch (System.FormatException) { line = "+" + pct + "%"; } }
            _label.text = pct > 0 ? $"COMBO  <size={Mathf.Max(8, Look.ComboLabelSize - 4)}>{line}</size>" : "COMBO";
        }

        void Update()
        {
            var L = Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _since += dt;
            if (Count > 0 && _since > L.ComboWindow) Count = 0;
            bool visible = L.ComboEnabled && Count >= Mathf.Max(1, L.ComboShowFrom) && !MenuState.AnyOpen;
            _show = Mathf.MoveTowards(_show, visible ? 1f : 0f, dt / (visible ? 0.12f : 0.35f));
            float e = _show * _show * (3f - 2f * _show);
            _group.alpha = e;
            _root.anchoredPosition = L.ComboPosition + new Vector2((1f - e) * 60f, 0f);

            // spring back from each pop (semi-implicit, stable for any dt here)
            _scaleVel += (-(_scale - 1f) * L.ComboSpring - _scaleVel * L.ComboDamping) * dt;
            _scale = Mathf.Clamp(_scale + _scaleVel * dt, 0.6f, 2.2f);
            _num.rectTransform.localScale = Vector3.one * _scale;

            ShowPower();   // COMBO_POWER: the damage bonus under the count
            Color col = Count >= L.ComboTier2 ? L.ComboColor2 : Count >= L.ComboTier1 ? L.ComboColor1 : L.ComboColor;
            _num.color = col; _label.color = Color.Lerp(col, Color.white, 0.35f);
            foreach (var o in new[] { _num.GetComponent<Outline>(), _label.GetComponent<Outline>(), _cheer.GetComponent<Outline>() })
                if (o != null) o.effectColor = L.ComboShadow;

            _cheerT -= dt;
            float ca = Mathf.Clamp01(_cheerT / 0.3f);
            _cheer.color = new Color(col.r, col.g, col.b, ca);
            _cheer.rectTransform.anchoredPosition = new Vector2(0f, -58f + (1f - Mathf.Clamp01((L.ComboCheerSeconds - _cheerT) / 0.2f)) * -10f);

            var img = _bar.GetComponent<Image>();
            img.color = L.ComboBarColor;
            _bar.sizeDelta = new Vector2(L.ComboBarWidth * TimeLeft01, 3f);
        }

        internal void ResetForTest() { End(); Best = 0; _show = 0f; _group.alpha = 0f; _cheerT = 0f; _scale = 1f; _scaleVel = 0f; }
    }
}
