using UnityEngine;
using UnityEngine.UI;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // Esc pause menu: freezes time (timeScale 0), blocks gameplay input via MenuState.
    // Resume / Save (F5 equivalent) / Quit. ↑↓ + Enter or click. Opened via GameLoop Esc poll.
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static PauseMenu Instance { get; private set; }
        public Slider VolumeSlider { get; private set; }

        private GameObject _panel;
        private Button[] _buttons;
        private GameObject[] _highlights;
        private Text[] _btnLabels;
        private int _cursor;
        private PlayerController _player;
        private GameLoop _loop;
        private int _resIndex = 2;
        private bool _fullscreen;
        static readonly (int w, int h)[] Resolutions = { (1920, 1080), (1600, 900), (1280, 720), (960, 540) };

        public string ResolutionText => _btnLabels != null && _btnLabels.Length > 2 ? _btnLabels[2].text : "";
        public string FullscreenText => _btnLabels != null && _btnLabels.Length > 3 ? _btnLabels[3].text : "";
        public string QualityText => _btnLabels != null && _btnLabels.Length > 4 ? _btnLabels[4].text : "";

        public static PauseMenu Ensure()
        {
            if (Instance != null) return Instance;
            var canvas = GameObject.Find("HUDCanvas");
            var go = new GameObject("PauseMenu", typeof(RectTransform));
            if (canvas != null) go.transform.SetParent(canvas.transform, false);
            var pm = go.AddComponent<PauseMenu>();
            int savedQ = PlayerPrefs.GetInt("morion_quality", -1);
            if (savedQ >= 0 && savedQ < QualitySettings.names.Length) QualitySettings.SetQualityLevel(savedQ, true);
            return pm;
        }

        void Awake() { Instance = this; }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                if (IsOpen) { IsOpen = false; Time.timeScale = 1f; }
            }
        }

        public bool TogglePause()
        {
            if (IsOpen) { Close(); return false; }
            Open();
            return true;
        }

        public void Open()
        {
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            if (_loop == null && _player != null) _loop = _player.GetComponent<GameLoop>();
            Build();
            _panel.SetActive(true);
            IsOpen = true;
            Time.timeScale = 0f;
            _cursor = 0;
            Redraw();
        }

        public void Close()
        {
            IsOpen = false;
            Time.timeScale = 1f;
            if (_panel != null) _panel.SetActive(false);
        }

        void Update()
        {
            if (!IsOpen) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) _cursor--;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) _cursor++;
            _cursor = Mathf.Clamp(_cursor, 0, 5);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                Activate(_cursor);
            Redraw();
        }

        public void Activate(int i)
        {
            if (i == 0) Close();
            else if (i == 1) { _loop?.SaveNow(); Redraw(); }
            else if (i == 2)
            {
                _resIndex = (_resIndex + 1) % Resolutions.Length;
                var (w, h) = Resolutions[_resIndex];
                Screen.SetResolution(w, h, _fullscreen);
                PlayerPrefs.SetInt("morion_res", _resIndex);
                PlayerPrefs.Save();
                RefreshSettingLabels();
            }
            else if (i == 3)
            {
                _fullscreen = !_fullscreen;
                Screen.fullScreen = _fullscreen;
                RefreshSettingLabels();
            }
            else if (i == 4)
            {
                int next = (QualitySettings.GetQualityLevel() + 1) % QualitySettings.names.Length;
                QualitySettings.SetQualityLevel(next, true);
                PlayerPrefs.SetInt("morion_quality", next);
                PlayerPrefs.Save();
                RefreshSettingLabels();
            }
            else Application.Quit();
        }

        public void RefreshSettingLabels()
        {
            if (_btnLabels == null) return;
            var (w, h) = Resolutions[_resIndex];
            if (_btnLabels.Length > 2) _btnLabels[2].text = $"해상도: {w}x{h}";
            if (_btnLabels.Length > 3) _btnLabels[3].text = $"전체화면: {(_fullscreen ? "켜짐" : "꺼짐")}";
            if (_btnLabels.Length > 4) _btnLabels[4].text = $"품질: {QualitySettings.names[QualitySettings.GetQualityLevel()]}";
        }

        void Redraw()
        {
            if (_highlights == null) return;
            for (int i = 0; i < _highlights.Length; i++)
                _highlights[i].SetActive(i == _cursor);
        }

        static Font UiFont()
        {
            var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f != null) return f;
            try { return Font.CreateDynamicFontFromOSFont("Arial", 24); } catch { return null; }
        }

        void Build()
        {
            if (_panel != null) return;
            var font = UiFont();
            _panel = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
            _panel.transform.SetParent(transform, false);
            var rt = (RectTransform)_panel.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(440f, 620f);
            rt.anchoredPosition = Vector2.zero;
            var img = _panel.GetComponent<Image>();
            img.color = new Color(0.08f, 0.08f, 0.12f, 0.88f);
            UiSkin.Panel(img);

            void Text(string name, string s, float size, Vector2 pos, Color col)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Text));
                go.transform.SetParent(_panel.transform, false);
                var t = go.GetComponent<Text>();
                t.text = s; t.font = font; t.fontSize = Mathf.RoundToInt(size); t.color = col;
                UiSkin.Text(t);
                t.alignment = TextAnchor.MiddleCenter;
                var r = (RectTransform)go.transform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                r.sizeDelta = new Vector2(400f, size + 14f);
                r.anchoredPosition = pos;
            }

            Text("Title", "일시정지", 34f, new Vector2(0f, 262f), Color.white);
            Text("Hint", "Esc 계속 · ↑↓ 선택 · Enter 확인", 16f, new Vector2(0f, -280f), UiSkin.On ? new Color(0.93f, 0.85f, 0.74f) : new Color(0.8f, 0.8f, 0.85f));
            Text("VolLabel", "볼륨", 20f, new Vector2(-168f, -232f), Color.white);

            _resIndex = Mathf.Clamp(PlayerPrefs.GetInt("morion_res", 2), 0, Resolutions.Length - 1);
            _fullscreen = Screen.fullScreen;
            _buttons = new Button[6];
            _highlights = new GameObject[6];
            _btnLabels = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var go = new GameObject("Btn" + idx, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(_panel.transform, false);
                var r = (RectTransform)go.transform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                r.sizeDelta = new Vector2(280f, 52f);
                r.anchoredPosition = new Vector2(0f, 192f - idx * 64f);
                go.GetComponent<Image>().color = new Color(0.16f, 0.18f, 0.24f, 0.95f);
                UiSkin.Button(go.GetComponent<Image>());
                var btn = go.GetComponent<Button>();
                btn.onClick.AddListener(() => { _cursor = idx; Activate(idx); });
                _buttons[idx] = btn;

                var hl = new GameObject("Hi" + idx, typeof(RectTransform), typeof(Image));
                hl.transform.SetParent(go.transform, false);
                var hr = (RectTransform)hl.transform;
                hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one;
                hr.offsetMin = hr.offsetMax = Vector2.zero;
                hl.GetComponent<Image>().color = new Color(1f, 0.85f, 0.3f, 0.35f);
                UiSkin.Highlight(hl.GetComponent<Image>(), new Color(1f, 0.86f, 0.55f, 0.42f));
                _highlights[idx] = hl;

                var tgo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                tgo.transform.SetParent(go.transform, false);
                var t = tgo.GetComponent<Text>();
                t.text = idx == 0 ? "계속하기" : idx == 1 ? "저장하기" : idx == 5 ? "종료하기" : "…";
                t.font = font; t.fontSize = 24; t.color = Color.white;
                _btnLabels[idx] = t;
                t.alignment = TextAnchor.MiddleCenter;
                var tr = (RectTransform)tgo.transform;
                tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
                tr.offsetMin = tr.offsetMax = Vector2.zero;
            }
            // Volume slider (master AudioListener volume, persisted via Bgm.SavedVolume)
            var sgo = new GameObject("Volume", typeof(RectTransform), typeof(Image), typeof(Slider));
            sgo.transform.SetParent(_panel.transform, false);
            var sr = (RectTransform)sgo.transform;
            sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
            sr.sizeDelta = new Vector2(240f, 24f);
            sr.anchoredPosition = new Vector2(40f, -232f);
            sgo.GetComponent<Image>().color = new Color(0.25f, 0.27f, 0.34f, 1f);
            var slider = sgo.GetComponent<Slider>();
            slider.minValue = 0f; slider.maxValue = 1f; slider.wholeNumbers = false;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(sgo.transform, false);
            var fr = (RectTransform)fillGo.transform;
            fr.anchorMin = new Vector2(0f, 0.25f); fr.anchorMax = new Vector2(1f, 0.75f);
            fr.offsetMin = fr.offsetMax = Vector2.zero;
            fillGo.GetComponent<Image>().color = new Color(1f, 0.85f, 0.3f, 1f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(sgo.transform, false);
            var hr2 = (RectTransform)handleGo.transform;
            hr2.anchorMin = hr2.anchorMax = new Vector2(0f, 0.5f);
            hr2.sizeDelta = new Vector2(22f, 22f);
            handleGo.GetComponent<Image>().color = Color.white;

            slider.fillRect = fr;
            slider.handleRect = hr2;
            slider.targetGraphic = handleGo.GetComponent<Image>();
            VolumeSlider = slider;
            slider.SetValueWithoutNotify(Bgm.SavedVolume);
            slider.onValueChanged.AddListener(v => Bgm.SavedVolume = v);

            RefreshSettingLabels();
            _panel.SetActive(false);
        }
    }
}
