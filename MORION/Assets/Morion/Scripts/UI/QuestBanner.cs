using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    // Quest moments get a beat of their own instead of only a log line:
    //  - accept / goal reached / turn-in: a warm ribbon banner drops in under the level-up banner, holds, fades
    //    (label + quest title, reward line on turn-in), with a chime;
    //  - each counted kill: the quest tracker line pops and flashes gold, with a soft tick that climbs in pitch;
    //  - goal reached: the tracker keeps a gentle gold glow until the quest is turned in.
    // Banners that arrive while one is showing wait their turn. Unscaled time (hit-stop does not freeze it).
    // Tunables: LookProfile.Quest*.
    public class QuestBanner : MonoBehaviour
    {
        public static QuestBanner Instance { get; private set; }

        public struct Entry { public QuestGiver.QuestNote Note; public string Label, Title, Reward; }

        // read-outs for the self-test
        public static int Shown { get; private set; }
        public static int TrackerPops { get; private set; }
        public Entry Current => _current;
        public bool Showing => _root != null && _root.gameObject.activeSelf;
        public int Queued => _queue.Count;
        public float BannerAlpha => _group != null ? _group.alpha : 0f;
        public float BannerScale => _root != null ? _root.localScale.x : 0f;
        public string TitleText => _title != null ? _title.text : "";
        public string LabelText => _label != null ? _label.text : "";
        public string RewardText => _reward != null ? _reward.text : "";
        public float TrackerScale => _tracker != null ? _tracker.rectTransform.localScale.x : 1f;
        public bool TrackerGlowing => _glowing;
        public Text Tracker => _tracker;

        static LookProfile Look => UiSkin.Look;

        readonly Queue<Entry> _queue = new();
        Entry _current;
        RectTransform _root;
        CanvasGroup _group;
        Image _back, _rim;
        Text _label, _title, _reward;
        float _t = -1f, _scale = 1f, _scaleVel;

        Text _tracker;
        Color _trackerBase;
        float _tScale = 1f, _tVel, _flash;
        bool _glowing;
        QuestGiver _readyGiver;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("QuestBanner").AddComponent<QuestBanner>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            QuestGiver.Noted += OnNoted;
        }

        void OnDestroy()
        {
            QuestGiver.Noted -= OnNoted;
            if (Instance == this) Instance = null;
        }

        void OnNoted(QuestGiver g, QuestGiver.QuestNote n)
        {
            if (g == null || !Look.QuestFxEnabled) return;
            HookTracker(g.QuestText);
            var q = g.Quest;
            string title = q != null ? q.Title : "";
            switch (n)
            {
                case QuestGiver.QuestNote.Accepted:
                    _readyGiver = null;
                    Enqueue(new Entry { Note = n, Label = "새 퀘스트", Title = title, Reward = Goal(q) });
                    PopTracker(false);
                    break;
                case QuestGiver.QuestNote.Progress:
                    PopTracker(true);
                    Sfx.PlayQuestTick(q != null && q.RequiredKills > 0 ? g.NotedProgress / (float)q.RequiredKills : 0f);
                    break;
                case QuestGiver.QuestNote.Ready:
                    _readyGiver = g;
                    PopTracker(true);
                    Enqueue(new Entry { Note = n, Label = "목표 달성", Title = title, Reward = $"{g.NpcName}에게 보고하세요" });
                    break;
                case QuestGiver.QuestNote.Completed:
                    if (_readyGiver == g) _readyGiver = null;
                    Enqueue(new Entry { Note = n, Label = "퀘스트 완료", Title = title, Reward = RewardLine(q) });
                    break;
            }
        }

        static string Goal(QuestData q)
        {
            if (q == null) return "";
            string who = !string.IsNullOrEmpty(q.TargetName) ? q.TargetName : "몬스터";
            return $"{who} {q.RequiredKills}마리 처치";
        }

        static string RewardLine(QuestData q)
        {
            if (q == null) return "";
            string line = q.RewardGold > 0 ? $"+{q.RewardGold} 골드" : "";
            if (!string.IsNullOrEmpty(q.RewardItemId)) line += (line.Length > 0 ? "  ·  " : "") + "보상 아이템";
            return line;
        }

        // Public so other systems (and the self-test) can show a banner without a quest event.
        public void Enqueue(Entry e)
        {
            Shown++;
            if (Showing && _t >= 0f) { _queue.Enqueue(e); return; }
            Begin(e);
        }

        void Begin(Entry e)
        {
            EnsureBanner();
            var L = Look;
            _current = e;
            _label.text = e.Label ?? "";
            _title.text = e.Title ?? "";
            _reward.text = e.Reward ?? "";
            _label.color = e.Note == QuestGiver.QuestNote.Accepted ? L.QuestLabelNew : e.Note == QuestGiver.QuestNote.Ready ? L.QuestLabelReady : L.QuestLabelDone;
            _back.color = L.QuestBannerBack; _rim.color = L.QuestBannerRim;
            _title.color = L.QuestBannerTitle; _reward.color = L.QuestRewardColor;
            _root.sizeDelta = new Vector2(Mathf.Max(260f, L.QuestBannerWidth), string.IsNullOrEmpty(e.Reward) ? 96f : 122f);
            _root.gameObject.SetActive(true);
            _t = 0f; _scale = Mathf.Max(1f, L.QuestBannerPop); _scaleVel = 0f;
            _group.alpha = 0f;
            if (e.Note == QuestGiver.QuestNote.Accepted) Sfx.PlayUiOpen();
            else Sfx.PlayQuestChime(e.Note == QuestGiver.QuestNote.Completed);
        }

        void EnsureBanner()
        {
            if (_root != null) return;
            var L = Look;
            var canvas = GameObject.Find("HUDCanvas");
            var go = new GameObject("QuestBanner", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            if (canvas != null) go.transform.SetParent(canvas.transform, false);
            else
            {
                // no HUD canvas (tests in an empty scene): an overlay canvas of our own
                var c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 5;
                var scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1f;
                go.transform.SetParent(transform, false);
            }
            _root = (RectTransform)go.transform;
            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 1f); _root.pivot = new Vector2(0.5f, 0.5f);
            _root.anchoredPosition = new Vector2(0f, L.QuestBannerY);
            _group = go.GetComponent<CanvasGroup>(); _group.blocksRaycasts = false; _group.interactable = false;
            _back = go.GetComponent<Image>(); _back.raycastTarget = false;
            _back.sprite = UiSkin.Rounded(22f, 0f, true, 0.07f); _back.type = Image.Type.Sliced;

            var rimGo = new GameObject("Rim", typeof(RectTransform), typeof(Image));
            rimGo.transform.SetParent(go.transform, false);
            var rrt = (RectTransform)rimGo.transform;
            rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one; rrt.offsetMin = new Vector2(5f, 5f); rrt.offsetMax = new Vector2(-5f, -5f);
            _rim = rimGo.GetComponent<Image>(); _rim.raycastTarget = false;
            _rim.sprite = UiSkin.Rounded(18f, 2.5f, false, 0f); _rim.type = Image.Type.Sliced;

            var hud = FindAnyObjectByType<HudController>();
            Font font = hud != null && hud.LogText != null && hud.LogText.font != null ? hud.LogText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label = Label(go.transform, "Label", font, L.QuestBannerLabelSize, new Vector2(0f, -10f), true);
            _title = Label(go.transform, "Title", font, L.QuestBannerTitleSize, new Vector2(0f, -36f), true);
            _title.fontStyle = FontStyle.Bold;
            _reward = Label(go.transform, "Reward", font, L.QuestBannerLabelSize, new Vector2(0f, -84f), true);
            go.SetActive(false);
        }

        static Text Label(Transform parent, string name, Font font, int size, Vector2 top, bool center)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = top; rt.sizeDelta = new Vector2(-40f, size + 12f);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;   // dark ink on the cream ribbon: no drop shadow
        }

        // ---- tracker ----
        void HookTracker(Text t)
        {
            if (t == null || t == _tracker) return;
            if (_tracker != null) { _tracker.rectTransform.localScale = Vector3.one; _tracker.color = _trackerBase; }
            _tracker = t;
            _trackerBase = t.color;
            // pop from its top-right corner (it is right-aligned at the top right) without moving it
            var rt = t.rectTransform;
            var want = new Vector2(1f, 1f);
            var size = rt.rect.size;
            var delta = want - rt.pivot;
            rt.pivot = want;
            rt.anchoredPosition += new Vector2(delta.x * size.x, delta.y * size.y);
            _tScale = 1f; _tVel = 0f; _flash = 0f;
        }

        void PopTracker(bool flash)
        {
            if (_tracker == null) return;
            TrackerPops++;
            _tScale = Mathf.Max(_tScale, Look.QuestTrackerPop); _tVel = 0f;
            if (flash) _flash = 1f;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            var L = Look;
            AnimateBanner(L, dt);
            AnimateTracker(L, dt);
        }

        void AnimateBanner(LookProfile L, float dt)
        {
            if (_root == null || !_root.gameObject.activeSelf || _t < 0f) return;
            _t += dt;
            float life = Mathf.Max(0.6f, L.QuestBannerSeconds);
            _scaleVel += (-L.QuestBannerSpring * (_scale - 1f) - L.QuestBannerDamping * _scaleVel) * dt;
            _scale += _scaleVel * dt;
            _root.localScale = new Vector3(_scale, _scale, 1f);
            float into = Mathf.Clamp01(_t / 0.18f);
            float ease = 1f - (1f - into) * (1f - into) * (1f - into);
            _root.anchoredPosition = new Vector2(0f, L.QuestBannerY + L.QuestBannerDrop * (1f - ease));
            float outK = Mathf.Clamp01((life - _t) / 0.35f);
            _group.alpha = Mathf.Min(ease, outK);
            if (_t >= life)
            {
                _t = -1f;
                _root.gameObject.SetActive(false);
                if (_queue.Count > 0) Begin(_queue.Dequeue());
            }
        }

        void AnimateTracker(LookProfile L, float dt)
        {
            if (_tracker == null) return;
            _tVel += (-L.QuestTrackerSpring * (_tScale - 1f) - L.QuestTrackerDamping * _tVel) * dt;
            _tScale += _tVel * dt;
            _tracker.rectTransform.localScale = new Vector3(_tScale, _tScale, 1f);
            _glowing = _readyGiver != null && _readyGiver.QuestState == "Ready";
            if (!_glowing && _readyGiver != null && _readyGiver.QuestState != "Ready") _readyGiver = null;
            Color c = _trackerBase;
            if (_glowing)
            {
                float w = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f * Mathf.Max(0.05f, L.QuestTrackerReadyPulse));
                c = Color.Lerp(_trackerBase, L.QuestTrackerReady, 0.35f + 0.5f * w);
            }
            if (_flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - dt / Mathf.Max(0.05f, L.QuestTrackerFlashTime));
                c = Color.Lerp(c, L.QuestTrackerFlash, _flash * _flash);
            }
            if (_tracker.color != c) _tracker.color = c;
        }

        // self-test helpers
        internal void ResetForTest()
        {
            _queue.Clear(); _t = -1f; _readyGiver = null;
            if (_root != null) _root.gameObject.SetActive(false);
            if (_tracker != null) { _tracker.rectTransform.localScale = Vector3.one; _tracker.color = _trackerBase; }
            _tScale = 1f; _tVel = 0f; _flash = 0f;
        }
    }
}
