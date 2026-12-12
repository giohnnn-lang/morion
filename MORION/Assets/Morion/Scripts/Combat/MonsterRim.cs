using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // A soft rim light on every creature (not the heroine): one extra material (Art/Shaders/MorionRim,
    // Resources/MorionFeel/Rim) on each of its renderers re-draws the mesh additively so only the silhouette
    // edge glows. Creatures read against the grass and at night; while one winds up an attack the rim warms and
    // pulses, so the threat reads from its body as well as from the ground telegraph. Dead creatures lose it.
    // Hit flashes (HitFeedback) add and remove their own extra material; the rim is put back on the next scan.
    // Cost: one extra draw per creature renderer. Tunables: LookProfile.MonsterRim*. Boots itself; no scene edit.
    public class MonsterRim : MonoBehaviour
    {
        public static MonsterRim Instance { get; private set; }
        static readonly int ColorId = Shader.PropertyToID("_RimColor");
        static readonly int PowerId = Shader.PropertyToID("_RimPower");

        class Entry { public MonsterAI AI; public Combatant Body; public Renderer[] Renderers; public float Warm; }

        readonly List<Entry> _entries = new List<Entry>();
        readonly List<Material> _tmp = new List<Material>();
        MaterialPropertyBlock _mpb;
        Material _mat;
        float _scan;

        public Material RimMaterial => _mat;
        public int Tracked => _entries.Count;
        public int RimmedRenderers { get; private set; }
        public Color LastColorOf(MonsterAI ai) { var e = Find(ai); return e != null ? ColorFor(Look, e.AI.WindingUp ? 1f : 0f, Night(), e.Body != null && e.Body.IsDead, e.AI.WindupProgress) : Color.clear; }

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("MonsterRim").AddComponent<MonsterRim>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _mpb = new MaterialPropertyBlock();
            var asset = Resources.Load<Material>("MorionFeel/Rim");
            if (asset != null) _mat = new Material(asset) { name = "Rim (runtime)" };
            else { var sh = Shader.Find("Morion/Rim"); if (sh != null) _mat = new Material(sh) { name = "Rim (runtime)" }; }
        }

        void OnDestroy()
        {
            foreach (var e in _entries) Strip(e);
            if (Instance == this) Instance = null;
            if (_mat != null) Destroy(_mat);
        }

        static float Night()
        {
            var day = DayNightCycle.Instance;
            return day != null ? AmbientMotes.NightWeight(day.Time01) : 0f;
        }

        // The rim colour (rgb) and strength (a) for a creature. warm: 0..1 how far toward the wind-up colour;
        // windup01: progress through the wind-up (drives the pulse).
        public static Color ColorFor(LookProfile L, float warm, float night, bool dead, float windup01)
        {
            if (!L.MonsterRimEnabled || dead) return new Color(0f, 0f, 0f, 0f);
            Color c = L.MonsterRimColor;
            float a = L.MonsterRimStrength * (1f + L.MonsterRimNightBoost * Mathf.Clamp01(night));
            if (warm > 0f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(windup01 * Mathf.PI * 2f * Mathf.Max(0f, L.MonsterRimWindPulses));
                c = Color.Lerp(c, L.MonsterRimWindColor, Mathf.Clamp01(warm));
                a = Mathf.Lerp(a, L.MonsterRimWindStrength * (0.7f + 0.3f * pulse), Mathf.Clamp01(warm));
            }
            c.a = a;
            return c;
        }

        Entry Find(MonsterAI ai) { foreach (var e in _entries) if (e.AI == ai) return e; return null; }

        void Scan()
        {
            for (int i = _entries.Count - 1; i >= 0; i--) if (_entries[i].AI == null) _entries.RemoveAt(i);
            foreach (var ai in FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
            {
                if (Find(ai) != null) continue;
                var body = ai.GetComponent<Combatant>();
                if (body != null && body.IsPlayer) continue;
                var list = new List<Renderer>();
                foreach (var r in ai.GetComponentsInChildren<Renderer>(true))
                    if (r is MeshRenderer || r is SkinnedMeshRenderer) list.Add(r);
                _entries.Add(new Entry { AI = ai, Body = body, Renderers = list.ToArray() });
            }
        }

        int RimIndex(Renderer r)
        {
            r.GetSharedMaterials(_tmp);
            for (int i = 0; i < _tmp.Count; i++) if (_tmp[i] == _mat) return i;
            return -1;
        }

        int Attach(Renderer r)
        {
            int at = RimIndex(r);
            if (at >= 0) return at;
            var mats = new Material[_tmp.Count + 1];
            for (int i = 0; i < _tmp.Count; i++) mats[i] = _tmp[i];
            mats[_tmp.Count] = _mat;   // extra material: re-draws the last submesh with the rim shader
            r.sharedMaterials = mats;
            return _tmp.Count;
        }

        void Strip(Entry e)
        {
            if (e.Renderers == null || _mat == null) return;
            foreach (var r in e.Renderers)
            {
                if (r == null) continue;
                int at = RimIndex(r);
                if (at < 0) continue;
                _tmp.RemoveAt(at);
                r.sharedMaterials = _tmp.ToArray();
            }
        }

        void LateUpdate()
        {
            if (_mat == null) return;
            var L = Look;
            _scan -= Time.unscaledDeltaTime;
            bool rescan = _scan <= 0f;
            if (rescan) { _scan = Mathf.Max(0.1f, L.MonsterRimScan); Scan(); }
            float night = Night();
            float dt = Time.deltaTime;
            int rimmed = 0;
            foreach (var e in _entries)
            {
                if (e.AI == null) continue;
                bool dead = e.Body != null && e.Body.IsDead;
                bool want = L.MonsterRimEnabled && !dead;
                e.Warm = Mathf.MoveTowards(e.Warm, e.AI.WindingUp ? 1f : 0f, dt * Mathf.Max(0.1f, L.MonsterRimWarmRate));
                if (!want)
                {
                    // dead or switched off: take the material away. A dead one is checked every frame: the killing
                    // blow's hit flash puts back the material list it saved (rim included) when it ends.
                    if (rescan || dead) Strip(e);
                    continue;
                }
                var col = ColorFor(L, e.Warm, night, false, e.AI.WindupProgress);
                float chill = e.AI.ChillShare;   // MonsterAI.Chill: frozen by the ice nova, the rim turns icy
                if (chill > 0f) { var F = MonsterAI.Feel; col = MonsterAI.ChillRim(col, F.ChillRimColor, F.ChillRimStrength, chill); }
                foreach (var r in e.Renderers)
                {
                    if (r == null || !r.enabled) continue;
                    int at = rescan ? Attach(r) : RimIndex(r);
                    if (at < 0) continue;   // a hit flash swapped the materials; back on the next scan
                    r.GetPropertyBlock(_mpb, at);
                    _mpb.SetColor(ColorId, col);
                    _mpb.SetFloat(PowerId, L.MonsterRimPower);
                    r.SetPropertyBlock(_mpb, at);
                    rimmed++;
                }
            }
            RimmedRenderers = rimmed;
        }

        // Self-test helper: scan now and attach at once.
        public void RescanForTest() { _scan = 0f; LateUpdate(); }
    }
}
