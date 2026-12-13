using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;

namespace Morion
{
    // Small HP bars over monsters: one appears above a monster when it is hit (never at full health, never for
    // the heroine or the boss, who has its own bar), follows it on screen, pops a little on each hit, keeps the
    // lost part as a pale trail for a moment, and fades out MonsterBarHold s after the last hit or soon after
    // the monster falls. One overlay canvas, pooled bars, so the cost stays a couple of UI batches.
    public partial class MonsterBars : MonoBehaviour
    {
        public static MonsterBars Instance { get; private set; }

        partial class Bar
        {
            public Combatant Target; public Renderer[] Rends;
            public RectTransform Rt; public CanvasGroup Group; public Image Fill, Trail;
            public float LastHit, Shown, TrailShown, TrailWait, Pop = 1f, PopVel, DiedAt = -1f;
            public bool Visible;
        }

        readonly List<Bar> _bars = new();
        readonly Stack<Bar> _pool = new();
        RectTransform _root;
        Canvas _canvas;

        static LookProfile Look => UiSkin.Look;

        public int ShownCount { get { int n = 0; foreach (var b in _bars) if (b.Visible && b.Group.alpha > 0.01f) n++; return n; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("MonsterBars").AddComponent<MonsterBars>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = -5;   // under the HUD and menus
            _root = (RectTransform)transform;
            Combatant.AnyDamaged += OnAnyDamaged;
            HookRiposte(true);       // MonsterBars.Riposte: a parried creature's bar comes up with its open window
        }

        void OnDestroy()
        {
            Combatant.AnyDamaged -= OnAnyDamaged;
            HookRiposte(false);
            if (Instance == this) Instance = null;
        }

        void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (c == null || c.IsPlayer || !Look.MonsterBarsEnabled) return;
            var ai = c.GetComponent<MonsterAI>();
            if (ai == null || (ai.Data != null && ai.Data.XPReward >= 100)) return;   // boss: top bar instead
            var b = Find(c);
            if (b == null)
            {
                if (killed) return;   // one-shot kills need no bar
                b = Take(c, dmg);
            }
            b.LastHit = Time.unscaledTime;
            b.Pop = Mathf.Max(b.Pop, Mathf.Max(1f, Look.MonsterBarHitPop)); b.PopVel = 0f;
            b.TrailWait = Mathf.Max(0.01f, Look.HudTrailDelay * 0.75f);
            if (killed) b.DiedAt = Time.unscaledTime;
        }

        Bar Find(Combatant c)
        {
            foreach (var b in _bars) if (b.Target == c) return b;
            return null;
        }

        Bar Take(Combatant c, float dmg)
        {
            var L = Look;
            int max = Mathf.Max(1, L.MonsterBarMax);
            if (_bars.Count >= max)
            {
                // reuse the bar hit longest ago
                Bar oldest = _bars[0];
                foreach (var x in _bars) if (x.LastHit < oldest.LastHit) oldest = x;
                Release(oldest);
            }
            var b = _pool.Count > 0 ? _pool.Pop() : Make();
            b.Target = c; b.Rends = c.GetComponentsInChildren<Renderer>();
            // start from the health it had just before this hit, so the first hit already reads as a drop
            b.Shown = b.TrailShown = c.MaxHP > 0f ? Mathf.Clamp01((c.HP + Mathf.Max(0f, dmg)) / c.MaxHP) : 0f;
            b.DiedAt = -1f; b.Pop = 1f; b.PopVel = 0f;
            b.Rt.gameObject.SetActive(true);
            _bars.Add(b);
            return b;
        }

        void Release(Bar b)
        {
            _bars.Remove(b);
            b.Target = null; b.Rends = null; b.Visible = false;
            if (b.Rt != null) b.Rt.gameObject.SetActive(false);
            _pool.Push(b);
        }

        Bar Make()
        {
            var L = Look;
            var go = new GameObject("MonsterBar", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            go.transform.SetParent(_root, false);
            var b = new Bar { Rt = (RectTransform)go.transform, Group = go.GetComponent<CanvasGroup>() };
            b.Rt.anchorMin = b.Rt.anchorMax = Vector2.zero; b.Rt.pivot = new Vector2(0.5f, 0f);
            b.Group.blocksRaycasts = false; b.Group.interactable = false;
            var back = go.GetComponent<Image>();
            back.sprite = UiSkin.Rounded(6f, 0f, true, 0f); back.type = Image.Type.Sliced; back.color = L.MonsterBarBack; back.raycastTarget = false;
            b.Trail = Part("Trail", b.Rt, L.MonsterBarTrail);
            b.Fill = Part("Fill", b.Rt, L.MonsterBarFill);
            MakeEliteTag(b, back);   // MonsterBars.Elite: an elite's name over its bar
            MakeBreakStrip(b);       // MonsterBars.EliteBreak: an elite's break gauge under its bar
            MakeStatus(b);           // MonsterBars.Status: burn / chill / frozen pips beside its bar
            MakeRiposteStrip(b);     // MonsterBars.Riposte: the parry's open window under its bar
            return b;
        }

        static Image Part(string name, RectTransform parent, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = new Vector2(1.5f, 1.5f); rt.offsetMax = new Vector2(-1.5f, -1.5f);
            var img = go.GetComponent<Image>();
            img.sprite = UiSkin.Rounded(5f, 0f, true, 0.25f); img.type = Image.Type.Sliced; img.color = c; img.raycastTarget = false;
            return img;
        }

        void LateUpdate()
        {
            var L = Look;
            var cam = UnityEngine.Camera.main;
            float now = Time.unscaledTime, dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float follow = 1f - Mathf.Exp(-Mathf.Max(1f, L.HudFillSharpness) * dt);
            float scale = Screen.height / 1080f;
            for (int i = _bars.Count - 1; i >= 0; i--)
            {
                var b = _bars[i];
                var c = b.Target;
                if (c == null || !c.gameObject.activeInHierarchy || !L.MonsterBarsEnabled) { Release(b); continue; }
                if (c.IsDead && b.DiedAt < 0f) b.DiedAt = now;
                KeepForStatus(b, c, now);   // MonsterBars.Status: a burning or chilled monster keeps its bar up
                KeepForRiposte(b, now);     // MonsterBars.Riposte: an open creature keeps its bar up
                float since = now - b.LastHit;
                float fadeLen = Mathf.Max(0.05f, L.MonsterBarFade);
                float alpha = b.DiedAt >= 0f
                    ? 1f - Mathf.Clamp01((now - b.DiedAt - 0.25f) / fadeLen)
                    : 1f - Mathf.Clamp01((since - L.MonsterBarHold) / fadeLen);
                if (alpha <= 0f) { Release(b); continue; }

                // position: just above the top of the monster's bounds
                Vector3 top = c.transform.position + Vector3.up * 1.2f;
                if (b.Rends != null && b.Rends.Length > 0)
                {
                    bool any = false; Bounds bb = default;
                    foreach (var r in b.Rends)
                    {
                        if (r == null || !r.enabled || r is ParticleSystemRenderer) continue;
                        if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds);
                    }
                    if (any) top = new Vector3(bb.center.x, bb.max.y, bb.center.z);
                }
                top += Vector3.up * L.MonsterBarHeadroom;
                Vector3 sp = cam != null ? cam.WorldToScreenPoint(top) : new Vector3(-999f, -999f, -1f);
                StepEliteTag(b, c);   // MonsterBars.Elite
                b.Visible = sp.z > 0.1f;
                b.Rt.gameObject.SetActive(b.Visible);
                if (!b.Visible) continue;
                b.Rt.anchoredPosition = new Vector2(Mathf.Round(sp.x), Mathf.Round(sp.y));
                b.Rt.sizeDelta = L.MonsterBarSize * scale;

                float frac = c.MaxHP > 0f ? Mathf.Clamp01(c.HP / c.MaxHP) : 0f;
                b.Shown = Mathf.Lerp(b.Shown, frac, follow);
                if (Mathf.Abs(b.Shown - frac) < 0.002f) b.Shown = frac;
                if (b.TrailShown < b.Shown) b.TrailShown = b.Shown;
                else if ((b.TrailWait -= dt) <= 0f) b.TrailShown = Mathf.Max(b.Shown, b.TrailShown - Mathf.Max(0.05f, L.HudTrailSpeed) * dt);
                Set(b.Fill, b.Shown); Set(b.Trail, b.TrailShown);
                b.Fill.color = L.MonsterBarFill; b.Trail.color = L.MonsterBarTrail;

                b.PopVel += (-260f * (b.Pop - 1f) - 20f * b.PopVel) * dt;
                b.Pop += b.PopVel * dt;
                b.Rt.localScale = new Vector3(b.Pop, b.Pop, 1f);
                b.Group.alpha = alpha;
                StepBreakStrip(b, scale, now);   // MonsterBars.EliteBreak
                StepStatus(b, scale, now);       // MonsterBars.Status
                StepRiposteStrip(b, scale, now); // MonsterBars.Riposte
            }
        }

        partial void MakeEliteTag(Bar b, Image back);
        partial void StepEliteTag(Bar b, Combatant c);
        partial void MakeBreakStrip(Bar b);
        partial void StepBreakStrip(Bar b, float scale, float now);
        partial void MakeStatus(Bar b);
        partial void KeepForStatus(Bar b, Combatant c, float now);
        partial void StepStatus(Bar b, float scale, float now);
        partial void HookRiposte(bool on);
        partial void MakeRiposteStrip(Bar b);
        partial void KeepForRiposte(Bar b, float now);
        partial void StepRiposteStrip(Bar b, float scale, float now);

        static void Set(Image img, float frac)
        {
            img.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(frac), 1f);
            img.enabled = frac > 0.01f;
        }

        // for tests: the bar over a monster, if one is up
        public bool TryGet(Combatant c, out Vector2 screenPos, out float alpha, out float shown)
        {
            var b = Find(c);
            screenPos = b != null && b.Rt != null ? b.Rt.anchoredPosition : Vector2.zero;
            alpha = b != null && b.Visible ? b.Group.alpha : 0f;
            shown = b != null ? b.Shown : 0f;
            return b != null;
        }
    }
}
