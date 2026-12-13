using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;
using Morion.Player;

namespace Morion
{
    // Which way the blow came from: when the heroine is hurt, a soft red arc shows around her on the screen, on
    // the side of the attacker. The arc keeps the blow's world direction, so it turns with the camera while it
    // fades. A second blow from about the same side refreshes the arc instead of stacking. Watches the global
    // damage feed from outside, so combat is unchanged. Unscaled time: hit stop does not freeze it.
    // Tunables: LookProfile.HurtDir*.
    public class HurtCompass : MonoBehaviour
    {
        public static HurtCompass Instance { get; private set; }

        class Arc { public RectTransform Rt; public Image Img; public Vector3 Toward; public float T; }

        readonly List<Arc> _arcs = new();
        readonly Stack<Arc> _free = new();
        Canvas _canvas;
        Transform _player;
        float _scan;
        Vector3? _centerForTest;

        // read-outs for the self-test
        public int Shown { get; private set; }
        public int Merged { get; private set; }
        public int Count => _arcs.Count;
        public float NewestAngle { get; private set; }
        public float NewestAlpha { get; private set; }
        public float NewestScale { get; private set; }

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("HurtCompass").AddComponent<HurtCompass>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = -3;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            Combatant.AnyDamaged += OnAnyDamaged;
        }

        void OnDestroy()
        {
            Combatant.AnyDamaged -= OnAnyDamaged;
            if (Instance == this) Instance = null;
        }

        // ---- rules (pure) ----

        // Screen angle (deg, 0 = up, counter-clockwise positive) from one screen point toward another.
        public static float ScreenAngle(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            if (d.sqrMagnitude < 1e-6f) return 0f;
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
        }

        // Strength of an arc at age t: quick rise, hold, ease out over the last half of its life.
        public static float AlphaAt(float t, float life, float fadeIn)
        {
            life = Mathf.Max(0.05f, life);
            if (t < 0f || t >= life) return 0f;
            float rise = fadeIn > 1e-4f ? Mathf.Clamp01(t / fadeIn) : 1f;
            float k = t / life;
            float fall = k < 0.5f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (k - 0.5f) / 0.5f);
            return rise * fall;
        }

        // Pop-in scale: starts at `pop`, settles to 1 by the end of the rise and a little after.
        public static float ScaleAt(float t, float fadeIn, float pop)
        {
            float d = Mathf.Max(0.02f, fadeIn * 2.5f);
            float k = Mathf.Clamp01(t / d);
            return Mathf.Lerp(Mathf.Max(1f, pop), 1f, 1f - (1f - k) * (1f - k));
        }

        // Two flat world directions close enough to share one arc.
        public static bool SameSide(Vector3 a, Vector3 b, float deg)
        {
            a.y = 0f; b.y = 0f;
            if (a.sqrMagnitude < 1e-6f || b.sqrMagnitude < 1e-6f) return false;
            return Vector3.Angle(a, b) <= Mathf.Max(0f, deg);
        }

        // ---- feed ----

        void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (c == null || !c.IsPlayer || c.IsDead || dmg < Look.HurtDirMinDamage) return;
            Vector3 d = c.LastHitDirection;   // attacker -> her
            if (d.sqrMagnitude < 1e-4f) return;
            _player = c.transform;
            Add(-d);
        }

        void Add(Vector3 toward)
        {
            var L = Look;
            if (!L.HurtDirEnabled) return;
            toward.y = 0f;
            if (toward.sqrMagnitude < 1e-6f) return;
            toward.Normalize();
            foreach (var a in _arcs)
                if (SameSide(a.Toward, toward, L.HurtDirMergeDeg))
                {
                    a.Toward = toward; a.T = Mathf.Min(a.T, Mathf.Max(0f, L.HurtDirFadeIn));   // keep it lit, no second pop
                    Merged++;
                    return;
                }
            while (_arcs.Count >= Mathf.Max(1, L.HurtDirMax)) Release(_arcs[0]);
            var arc = _free.Count > 0 ? _free.Pop() : MakeArc();
            arc.Toward = toward; arc.T = 0f;
            arc.Rt.gameObject.SetActive(true);
            arc.Rt.SetAsLastSibling();
            _arcs.Add(arc);
            Shown++;
        }

        void Release(Arc a)
        {
            _arcs.Remove(a);
            if (a.Rt != null) a.Rt.gameObject.SetActive(false);
            _free.Push(a);
        }

        Arc MakeArc()
        {
            var go = new GameObject("HurtArc", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>(); img.sprite = ArcSprite(); img.raycastTarget = false;
            return new Arc { Rt = rt, Img = img };
        }

        // A soft crescent opening toward the centre, bulging up (+y): the outer edge of a ring, faded at its tips.
        static Sprite _arc;
        static Sprite ArcSprite()
        {
            if (_arc != null) return _arc;
            const int N = 96;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // ring centred below the sprite, so its top edge crosses the sprite as a gentle arc
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float cx = 0f, cy = -1.6f;
                    float r = Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy));
                    float band = 1f - Mathf.Clamp01(Mathf.Abs(r - 2.05f) / 0.28f);
                    band = band * band * (3f - 2f * band);
                    float side = 1f - Mathf.Clamp01((Mathf.Abs(u) - 0.45f) / 0.5f);   // tips fade
                    float inner = Mathf.Clamp01((r - 1.8f) / 0.25f);                 // a brighter rim on the outside
                    float a = band * side * Mathf.Lerp(0.55f, 1f, inner);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            _arc = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
            return _arc;
        }

        void LateUpdate()
        {
            var L = Look;
            float dt = Time.unscaledDeltaTime;
            if (_player == null && _centerForTest == null)
            {
                _scan -= dt;
                if (_scan <= 0f) { _scan = 1f; var p = FindAnyObjectByType<PlayerController>(); if (p != null) _player = p.transform; }
            }
            var cam = UnityEngine.Camera.main;
            bool hide = !L.HurtDirEnabled || cam == null || MenuState.AnyOpen || (_player == null && _centerForTest == null);
            float scale = _canvas != null && _canvas.transform.localScale.x > 1e-4f ? _canvas.transform.localScale.x : 1f;
            Vector3 center = _centerForTest ?? (_player != null ? _player.position + Vector3.up * L.HurtDirChest : Vector3.zero);
            Vector3 sp0 = hide ? Vector3.zero : cam.WorldToScreenPoint(center);
            if (sp0.z <= 0f) hide = true;
            for (int i = _arcs.Count - 1; i >= 0; i--)
            {
                var a = _arcs[i];
                a.T += dt;
                if (a.T >= Mathf.Max(0.05f, L.HurtDirLife)) { Release(a); continue; }
                if (hide) { a.Img.color = Color.clear; continue; }
                Vector3 sp1 = cam.WorldToScreenPoint(center + a.Toward * 2f);
                float ang = ScreenAngle(sp0, sp1);
                Vector2 dir = new Vector2(-Mathf.Sin(ang * Mathf.Deg2Rad), Mathf.Cos(ang * Mathf.Deg2Rad));
                Vector2 at = new Vector2(sp0.x, sp0.y) + dir * L.HurtDirRadius * scale;
                a.Rt.anchoredPosition = at / scale;
                a.Rt.localEulerAngles = new Vector3(0f, 0f, ang);
                float s = ScaleAt(a.T, L.HurtDirFadeIn, L.HurtDirPop);
                a.Rt.sizeDelta = Vector2.one * L.HurtDirSize * s;
                var col = L.HurtDirColor;
                float alpha = AlphaAt(a.T, L.HurtDirLife, L.HurtDirFadeIn);
                a.Img.color = new Color(col.r, col.g, col.b, col.a * alpha);
                if (i == _arcs.Count - 1) { NewestAngle = ang; NewestAlpha = alpha; NewestScale = s; }
            }
            if (_arcs.Count == 0) { NewestAlpha = 0f; }
        }

        // ---- test hooks ----
        internal void CenterForTest(Vector3? at) { _centerForTest = at; }
        internal void HitForTest(Vector3 attackerToHer) { Add(-attackerToHer); }
        internal void ClearForTest() { for (int i = _arcs.Count - 1; i >= 0; i--) Release(_arcs[i]); }
        internal static HurtCompass EnsureForTest()
        {
            if (Instance == null) new GameObject("HurtCompass").AddComponent<HurtCompass>();
            return Instance;
        }
    }
}
