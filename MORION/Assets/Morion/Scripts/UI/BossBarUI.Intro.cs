using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    // The boss bar no longer pops on and off: it fades and slides in, and the first time in a while its HP fill
    // sweeps up from empty while the boss's name is shown large under it with a deep drum hit; leaving, it fades
    // out. Tunables: LookProfile.BossBar* / BossIntro*, SfxProfile.BossIntro.
    public partial class BossBarUI
    {
        bool _wantShow;
        float _alpha;
        CanvasGroup _group;
        float _introT = -1f, _lastAway = -999f;
        bool _everShown;
        RectTransform _card;
        Text _cardName, _cardSub;
        CanvasGroup _cardGroup;
        Vector2 _panelPos;
        bool _posTaken;

        internal bool ForceShowForTest;

        // read-outs for the self-test
        public float BarAlpha => _alpha;
        public bool IntroPlaying => _introT >= 0f;
        public int Intros { get; private set; }
        public float CardAlpha => _cardGroup != null ? _cardGroup.alpha : 0f;
        public float ShownFill => _shown;
        public string CardName => _cardName != null ? _cardName.text : "";

        bool IntroSweeping
        {
            get
            {
                var L = UiSkin.Look;
                return _introT >= 0f && _introT < L.BossIntroSweepDelay + L.BossIntroSweep;
            }
        }

        float IntroFill(float frac)
        {
            var L = UiSkin.Look;
            float u = Mathf.Clamp01((_introT - L.BossIntroSweepDelay) / Mathf.Max(0.05f, L.BossIntroSweep));
            return frac * (1f - Mathf.Pow(1f - u, 3f));
        }

        // Fade/slide the bar and run the intro; returns whether the bar is up and its fill should update.
        bool StepShow(bool show, float frac)
        {
            var L = UiSkin.Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_group == null) { _group = _panel.GetComponent<CanvasGroup>(); if (_group == null) _group = _panel.AddComponent<CanvasGroup>(); _group.blocksRaycasts = false; }
            var rt = (RectTransform)_panel.transform;
            if (!_posTaken) { _panelPos = rt.anchoredPosition; _posTaken = true; }

            if (show && !_wantShow)
            {
                bool fresh = !_everShown || Time.unscaledTime - _lastAway >= L.BossIntroRepeatGap;
                _everShown = true;
                if (L.BossIntroEnabled && fresh) StartIntro(frac);
            }
            if (!show && _wantShow) _lastAway = Time.unscaledTime;
            _wantShow = show;

            if (!L.BossIntroEnabled)
            {
                _alpha = show ? 1f : 0f;
                if (_panel.activeSelf != show) _panel.SetActive(show);
                _group.alpha = 1f; rt.anchoredPosition = _panelPos;
                return show;
            }

            _alpha = Mathf.MoveTowards(_alpha, show ? 1f : 0f, dt / Mathf.Max(0.05f, L.BossBarFade));
            bool up = _alpha > 0f;
            if (_panel.activeSelf != up) _panel.SetActive(up);
            float e = _alpha * _alpha * (3f - 2f * _alpha);
            _group.alpha = e;
            rt.anchoredPosition = _panelPos + new Vector2(0f, (1f - e) * L.BossBarSlide);

            StepCard(L, dt);
            if (_introT >= 0f) _introT += dt;
            if (_introT > Mathf.Max(L.BossIntroSeconds, L.BossIntroSweepDelay + L.BossIntroSweep)) _introT = -1f;
            return up;
        }

        void StartIntro(float frac)
        {
            var L = UiSkin.Look;
            Intros++;
            _introT = 0f;
            _shown = 0f; _trailShown = 0f;
            if (_card == null) BuildCard();
            _cardName.text = _boss != null && _boss.Data != null ? _boss.Data.DisplayName : (_name != null ? _name.text : "");
            _cardSub.text = L.BossIntroSubtitle ?? "";
            Sfx.PlayBossIntro();
        }

        void BuildCard()
        {
            var L = UiSkin.Look;
            var go = new GameObject("BossIntro", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            _card = (RectTransform)go.transform;
            _card.anchorMin = _card.anchorMax = new Vector2(0.5f, 1f); _card.pivot = new Vector2(0.5f, 0.5f);
            _card.sizeDelta = new Vector2(900f, 110f);
            _cardGroup = go.GetComponent<CanvasGroup>(); _cardGroup.alpha = 0f; _cardGroup.blocksRaycasts = false; _cardGroup.interactable = false;
            Font font = _name != null && _name.font != null ? _name.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _cardName = CardText("Name", font, L.BossIntroNameSize, new Vector2(0f, 12f));
            _cardName.fontStyle = FontStyle.Bold;
            _cardSub = CardText("Sub", font, L.BossIntroSubSize, new Vector2(0f, -28f));
        }

        Text CardText(string n, Font font, int size, Vector2 pos)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_card, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(900f, size + 16f);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var o = go.AddComponent<Outline>(); o.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        void StepCard(LookProfile L, float dt)
        {
            if (_card == null) return;
            float life = Mathf.Max(0.5f, L.BossIntroSeconds);
            float a = 0f, s = 1f;
            if (_introT >= 0f && _introT < life)
            {
                a = Mathf.Min(Mathf.Clamp01(_introT / 0.3f), Mathf.Clamp01((life - _introT) / 0.5f));
                // the name lands: starts a little large and settles
                s = Mathf.Lerp(1.25f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(_introT / 0.35f), 3f));
            }
            if (MenuState.AnyOpen) a = 0f;
            _cardGroup.alpha = a * a * (3f - 2f * a);
            _card.anchoredPosition = new Vector2(0f, L.BossIntroY);
            _cardName.rectTransform.localScale = new Vector3(s, s, 1f);
            _cardName.fontSize = L.BossIntroNameSize; _cardSub.fontSize = L.BossIntroSubSize;
            _cardName.color = L.BossIntroNameColor; _cardSub.color = L.BossIntroSubColor;
            foreach (var t in new[] { _cardName, _cardSub }) { var o = t.GetComponent<Outline>(); if (o != null) o.effectColor = L.BossIntroShadow; }
        }

        internal void ResetIntroForTest() { _introT = -1f; _everShown = false; _lastAway = -999f; if (_cardGroup != null) _cardGroup.alpha = 0f; }
    }
}
