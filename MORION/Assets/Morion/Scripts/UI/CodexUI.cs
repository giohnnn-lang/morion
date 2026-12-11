using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // Monster codex (C): species discovered from the scene's MonsterAI data, kill counts from GameState.
    // Undiscovered species show as ???. While open, MenuState blocks gameplay input.
    public class CodexUI : MonoBehaviour
    {
        public static CodexUI Instance { get; private set; }
        public static bool IsOpen { get; private set; }
        // Frame on which Esc closed the codex, so GameLoop does not toggle PauseMenu on the same Esc press.
        public static int LastCloseFrame = -1;

        public bool PanelActive => _panel != null && _panel.activeSelf;
        public string BodyText => _body != null ? _body.text : "";
        public int SpeciesCount => Species().Count;

        GameObject _panel;
        Text _title, _body, _footer;
        PlayerController _player;
        GameState _preview; // editor capture / self-test only
        List<MonsterData> _species;

        GameState State => _preview ?? (_player != null ? _player.State : null);

        public static CodexUI Ensure()
        {
            if (Instance != null) return Instance;
            var canvas = GameObject.Find("HUDCanvas");
            var go = new GameObject("CodexUI", typeof(RectTransform));
            if (canvas != null) go.transform.SetParent(canvas.transform, false);
            return go.AddComponent<CodexUI>();
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; IsOpen = false; }
        void Start() { _player = FindFirstObjectByType<PlayerController>(); }

        // Distinct monster species in the scene, weakest first (boss last).
        public List<MonsterData> Species()
        {
            if (_species != null) return _species;
            _species = new List<MonsterData>();
            var seen = new HashSet<string>();
            foreach (var ai in FindObjectsByType<MonsterAI>(FindObjectsInactive.Include))
                if (ai.Data != null && seen.Add(ai.Data.Id)) _species.Add(ai.Data);
            _species.Sort((a, b) => a.XPReward.CompareTo(b.XPReward));
            return _species;
        }

        public void Open(GameState previewState = null)
        {
            if (previewState != null) _preview = previewState;
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            Build();
            _panel.SetActive(true);
            IsOpen = true;
            Redraw();
        }

        public void Close()
        {
            IsOpen = false;
            LastCloseFrame = Time.frameCount;
            if (_panel != null) _panel.SetActive(false);
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.C))
            {
                if (IsOpen) Close();
                else if (!ShopUI.IsOpen && !InventoryUI.IsOpen && !PauseMenu.IsOpen) Open();
            }
            if (!IsOpen) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            Redraw(); // live kill counts while open
        }

        public void Redraw()
        {
            var st = State;
            if (st == null || _body == null) return;
            var species = Species();
            int known = 0;
            var sb = new StringBuilder();
            foreach (var m in species)
            {
                int kills = st.GetKills(m.Id);
                if (kills > 0)
                {
                    known++;
                    sb.Append($"<b><color=#FFE9A8>{m.DisplayName}</color></b>   처치 {kills}회 · XP {m.XPReward} · 골드 {m.GoldReward}G\n");
                }
                else sb.Append("<color=#8A86A0>??? — 아직 보지 못한 몬스터</color>\n");
            }
            if (_title != null) _title.text = $"<b>몬스터 도감</b>   <color=#FFD966>발견 {known}/{species.Count} · 총 처치 {st.TotalKills}회</color>";
            _body.text = sb.ToString();
            if (_footer != null) _footer.text = "C / Esc 닫기";
        }

        void Build()
        {
            if (_panel != null) return;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) { try { font = Font.CreateDynamicFontFromOSFont("Arial", 20); } catch { } }

            _panel = new GameObject("CodexPanel", typeof(RectTransform), typeof(Image));
            _panel.transform.SetParent(transform, false);
            var rt = (RectTransform)_panel.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(640f, 460f);
            rt.anchoredPosition = Vector2.zero;
            _panel.GetComponent<Image>().color = new Color(0.10f, 0.09f, 0.16f, 0.94f);

            _title = MakeText("Title", _panel.transform, font, new Vector2(28, -18), new Vector2(584, 38), 24, TextAnchor.UpperLeft);
            _body = MakeText("Body", _panel.transform, font, new Vector2(28, -70), new Vector2(584, 320), 19, TextAnchor.UpperLeft);
            _footer = MakeText("Footer", _panel.transform, font, new Vector2(28, -420), new Vector2(584, 28), 15, TextAnchor.LowerLeft);
            _panel.SetActive(false);
        }

        static Text MakeText(string name, Transform parent, Font font, Vector2 pos, Vector2 size, int fontSize, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.text = ""; t.font = font; t.fontSize = fontSize; t.color = Color.white;
            t.supportRichText = true; t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.sizeDelta = size;
            r.anchoredPosition = pos;
            return t;
        }
    }
}
