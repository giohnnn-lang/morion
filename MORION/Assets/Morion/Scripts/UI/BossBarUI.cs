using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Player;

namespace Morion
{
    // Boss HP bar: appears top-center when the player is near the boss (XPReward>=100 heuristic).
    public class BossBarUI : MonoBehaviour
    {
        public static BossBarUI Instance { get; private set; }
        public bool BarVisible => _panel != null && _panel.activeSelf;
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
            _panel.SetActive(false);
        }

        void Update()
        {
            if (_boss == null || _body == null || _player == null) return;
            bool alive = !_body.IsDead;
            float dist = Vector3.Distance(_player.transform.position, _boss.transform.position);
            bool show = alive && dist < 20f;
            if (_panel.activeSelf != show) _panel.SetActive(show);
            if (show && _fill != null)
                _fill.fillAmount = _body.MaxHP > 0f ? Mathf.Clamp01(_body.HP / _body.MaxHP) : 0f;
        }
    }
}
