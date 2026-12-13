using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Morion.Data;
using Morion.Player;

namespace Morion.Combat
{
    // Level-up celebration, from code: a warm light column rises at the heroine and thins away, rings sweep
    // out over the ground one after another, sparkles rise in waves, and a "LEVEL UP" banner pops in at the top
    // of the screen with the new level, then fades. It watches the heroine's level, so every source of a level
    // (kills, quests) gets it without wiring. Colours, sizes and times come from LookProfile.LevelUp*.
    public partial class LevelUpFx : MonoBehaviour
    {
        public static LevelUpFx Instance { get; private set; }
        public int Plays { get; private set; }
        public bool BeamActive => _beam != null && _beam.gameObject.activeSelf;
        public bool BannerActive => _banner != null && _banner.gameObject.activeSelf;

        PlayerController _player;
        int _lastLevel = -1;
        float _scan;
        Transform _beam; Material _beamInst; static Mesh _quad;
        RectTransform _banner; CanvasGroup _bannerGroup; Text _title, _sub;
        Coroutine _run;
        int _fromLevel = -1;
        partial void ShowGains(int level, int fromLevel);   // UI_LEVELGAINS: stat gains under the banner

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("LevelUpFx").AddComponent<LevelUpFx>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_beamInst != null) Destroy(_beamInst);
        }

        void LateUpdate()
        {
            if (_player == null)
            {
                if ((_scan -= Time.unscaledDeltaTime) > 0f) return;
                _scan = 1f;
                _player = FindAnyObjectByType<PlayerController>();
                _lastLevel = _player != null && _player.State != null ? _player.State.Level : -1;
                return;
            }
            var st = _player.State;
            if (st == null) return;
            if (_lastLevel >= 0 && st.Level > _lastLevel && Look.LevelUpFxEnabled) { _fromLevel = _lastLevel; Play(st.Level); }
            _lastLevel = st.Level;
        }

        public void Play(int level)
        {
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();
            if (_player == null) return;
            Plays++;
            MonsterAI.LevelAwe(_player.transform.position);   // MMOTION_LEVELAWE: creatures close by are dazzled
            if (_run != null) StopCoroutine(_run);
            _run = StartCoroutine(Run(level));
        }

        IEnumerator Run(int level)
        {
            var L = Look;
            var who = _player.transform;
            EnsureBeam(); EnsureBanner();
            var col = L.LevelUpColor;
            _title.text = "LEVEL UP!";
            _sub.text = $"Lv.{level}";
            ShowGains(level, _fromLevel > 0 && _fromLevel < level ? _fromLevel : level - 1);
            _fromLevel = -1;
            _banner.gameObject.SetActive(_banner.parent != null);
            if (_beam != null) _beam.gameObject.SetActive(true);

            float life = Mathf.Max(0.3f, L.LevelUpSeconds), bannerLife = Mathf.Max(0.5f, L.LevelUpBannerSeconds);
            float end = Mathf.Max(life, bannerLife);
            int rings = Mathf.Max(0, L.LevelUpRings), ringsDone = 0, waves = 0;
            var hf = HitFeedback.Instance;
            float pop = 0f, popVel = 0f;
            for (float t = 0f; t < end; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                Vector3 feet = who != null ? who.position : Vector3.zero;
                // rings, one after another
                while (ringsDone < rings && t >= ringsDone * Mathf.Max(0.02f, L.LevelUpRingGap))
                {
                    CombatFx.Ring(feet, col, L.LevelUpRingRadius * (1f + 0.3f * ringsDone));
                    ringsDone++;
                }
                // sparkles in three waves, higher each time
                while (hf != null && waves < 3 && t >= waves * life * 0.22f)
                {
                    hf.Burst(feet + Vector3.up * (0.4f + 0.7f * waves), Mathf.Max(1, L.LevelUpSparkles / 3), Color.Lerp(col, Color.white, 0.35f));
                    waves++;
                }
                // column: shoots up fast, then thins out and fades
                float k = Mathf.Clamp01(t / life);
                if (_beam != null)
                {
                    bool on = k < 1f;
                    if (_beam.gameObject.activeSelf != on) _beam.gameObject.SetActive(on);
                    if (on)
                    {
                        float rise = 1f - Mathf.Pow(1f - Mathf.Clamp01(k / 0.2f), 3f);
                        float h = L.LevelUpBeamHeight * rise;
                        float w = L.LevelUpBeamWidth * Mathf.Lerp(1f, 0.25f, k) * (0.9f + 0.1f * Mathf.Sin(t * 30f));
                        _beam.position = feet + Vector3.up * (h * 0.5f);
                        _beam.localScale = new Vector3(w, Mathf.Max(0.01f, h), 1f);
                        var cam = UnityEngine.Camera.main;
                        if (cam != null)
                        {
                            var flat = cam.transform.forward; flat.y = 0f;
                            if (flat.sqrMagnitude > 1e-4f) _beam.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
                        }
                        float a = (1f - k) * (1f - k) * Mathf.Clamp01(k / 0.06f);
                        _beamInst.SetColor("_BaseColor", col * (1.6f * a));
                    }
                }
                // banner: springs in from big, holds, fades
                if (_banner.gameObject.activeSelf)
                {
                    float b = t / bannerLife;
                    if (t == 0f) { pop = Mathf.Max(1f, L.LevelUpBannerPop); popVel = 0f; }
                    popVel += (-220f * (pop - 1f) - 18f * popVel) * Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    pop += popVel * Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    _banner.localScale = new Vector3(pop, pop, 1f);
                    _bannerGroup.alpha = b < 0.75f ? Mathf.Clamp01(t / 0.08f) : Mathf.Clamp01((1f - b) / 0.25f);
                    if (b >= 1f) _banner.gameObject.SetActive(false);
                }
                yield return null;
            }
            if (_beam != null) _beam.gameObject.SetActive(false);
            if (_banner != null) _banner.gameObject.SetActive(false);
            _run = null;
        }

        void EnsureBeam()
        {
            if (_beam != null) return;
            var mat = Resources.Load<Material>("MorionLoot/LootBeam");
            if (mat == null) return;
            if (_quad == null)
            {
                _quad = new Mesh { name = "LevelUpQuad" };
                _quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
                _quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
                _quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                _quad.RecalculateBounds();
            }
            var go = new GameObject("LevelUpBeam");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            var r = go.AddComponent<MeshRenderer>();
            _beamInst = new Material(mat);
            r.sharedMaterial = _beamInst;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            _beam = go.transform;
            go.SetActive(false);
        }

        void EnsureBanner()
        {
            if (_banner != null) return;
            var canvas = GameObject.Find("HUDCanvas");
            var go = new GameObject("LevelUpBanner", typeof(RectTransform), typeof(CanvasGroup));
            if (canvas != null) go.transform.SetParent(canvas.transform, false);
            else go.transform.SetParent(transform, false);
            _banner = (RectTransform)go.transform;
            _banner.anchorMin = _banner.anchorMax = new Vector2(0.5f, 1f); _banner.pivot = new Vector2(0.5f, 0.5f);
            _banner.anchoredPosition = new Vector2(0f, Look.LevelUpBannerY); _banner.sizeDelta = new Vector2(520f, 110f);
            _bannerGroup = go.GetComponent<CanvasGroup>(); _bannerGroup.blocksRaycasts = false; _bannerGroup.interactable = false;
            var hud = FindAnyObjectByType<Morion.HudController>();
            Font font = hud != null && hud.StatsText != null ? hud.StatsText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _title = Label("Title", font, 50, new Vector2(0f, 18f), new Color(1f, 0.88f, 0.5f));
            _title.fontStyle = FontStyle.Bold;
            _sub = Label("Level", font, 26, new Vector2(0f, -30f), new Color(1f, 0.96f, 0.88f));
            go.SetActive(false);
        }

        Text Label(string name, Font font, int size, Vector2 pos, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_banner, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(520f, size + 16f);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = TextAnchor.MiddleCenter; t.color = c; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            var o = go.AddComponent<Outline>(); o.effectColor = new Color(0.45f, 0.22f, 0.08f, 0.85f); o.effectDistance = new Vector2(2f, -2f);
            Morion.UiSkin.Text(t);
            return t;
        }
    }
}
