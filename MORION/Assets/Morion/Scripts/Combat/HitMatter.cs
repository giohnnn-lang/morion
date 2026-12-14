using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // HIT_MATTER: each kind of creature sheds its own bits when struck, on top of the shared sparks: jelly droplets
    // that arc and fall from slimes (bigger and bluer from the slime king), tufts of fur that drift down from
    // foxes, spores that float off mushrooms. Two small particle systems (heavy bits with gravity, light bits that
    // drift and wander) sharing the spark material, unscaled time so hit stop does not freeze them. Watches the
    // global damage feed; presentation only. Tunables: LookProfile.HitMatter*.
    public partial class HitMatter : MonoBehaviour
    {
        public static HitMatter Instance { get; private set; }
        ParticleSystem _heavy, _light;

        // read-outs for the self-test
        public int Emitted { get; private set; }
        public string LastId { get; private set; } = "";
        public int LastCount { get; private set; }
        public bool LastHeavy { get; private set; }

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("HitMatter").AddComponent<HitMatter>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable() { Combatant.AnyDamaged += OnAnyDamaged; }
        void OnDisable() { Combatant.AnyDamaged -= OnAnyDamaged; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---- pure rules ----
        public static HitMatterStyle Find(LookProfile L, string id)
        {
            if (L == null || !L.HitMatterEnabled || L.HitMatterStyles == null || string.IsNullOrEmpty(id)) return null;
            foreach (var s in L.HitMatterStyles) if (s != null && s.Id == id) return s;
            return null;
        }

        public static int CountFor(HitMatterStyle s, bool killed) => s == null ? 0 : Mathf.Max(0, s.Count) * (killed ? 2 : 1);

        // Launch direction of one bit: blended between a random upward direction and the blow.
        public static Vector3 LaunchDir(Vector3 random, Vector3 blow, float along)
        {
            random.y = Mathf.Abs(random.y) * 0.8f + 0.25f;
            blow.y = 0f;
            Vector3 d = blow.sqrMagnitude > 1e-4f ? Vector3.Lerp(random.normalized, (blow.normalized + Vector3.up * 0.35f).normalized, Mathf.Clamp01(along)) : random.normalized;
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.up;
        }

        void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (c == null || c.IsPlayer || dmg <= 0f) return;
            RainSprayOnHit(c, crit, killed);   // HitMatter.RainSpray: in rain, a wet creature flings water off when struck
            var ai = c.GetComponent<MonsterAI>();
            var s = Find(Look, ai != null && ai.Data != null ? ai.Data.Id : null);
            if (s == null) return;
            Emit(s, HitFeedback.HitPoint(c), c.LastHitDirection, CountFor(s, killed));
        }

        ParticleSystem Sys(bool heavy)
        {
            var L = Look;
            var ps = heavy ? _heavy : _light;
            if (ps == null)
            {
                var go = new GameObject(heavy ? "HitMatterHeavy" : "HitMatterLight");
                go.transform.SetParent(transform, false);
                ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.loop = false; main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.useUnscaledTime = true;
                main.maxParticles = 256;
                var emission = ps.emission; emission.enabled = false;
                var shape = ps.shape; shape.enabled = false;
                var size = ps.sizeOverLifetime; size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 0.85f), new Keyframe(1f, 0f)));
                if (!heavy)
                {
                    var noise = ps.noise; noise.enabled = true; noise.frequency = 0.6f; noise.scrollSpeed = 0.4f;
                    var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.limit = 0.6f; drag.dampen = 0.15f;
                }
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Billboard;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                var sparks = HitFeedback.Instance != null ? HitFeedback.Instance.Sparks : null;
                var sr = sparks != null ? sparks.GetComponent<ParticleSystemRenderer>() : null;
                if (sr != null && sr.sharedMaterial != null) r.sharedMaterial = sr.sharedMaterial;
                if (heavy) _heavy = ps; else _light = ps;
            }
            var m = ps.main;
            m.gravityModifier = heavy ? L.HitMatterHeavyGravity : L.HitMatterLightGravity;
            if (!heavy) { var n = ps.noise; n.strength = Mathf.Max(0f, L.HitMatterLightWander); }
            if (!ps.isPlaying) ps.Play();
            return ps;
        }

        void Emit(HitMatterStyle s, Vector3 at, Vector3 blow, int n)
        {
            if (n <= 0) return;
            try
            {
                var hf = HitFeedback.Instance;
                if (hf != null) hf.Burst(Vector3.zero, 0, Color.clear);   // the spark system (and its material) exists first
                var ps = Sys(s.Heavy);
                var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
                for (int i = 0; i < n; i++)
                {
                    ep.position = at + Random.insideUnitSphere * 0.12f;
                    ep.velocity = LaunchDir(Random.onUnitSphere, blow, s.Along) * s.Speed * Random.Range(0.6f, 1.25f);
                    ep.startLifetime = Mathf.Max(0.05f, s.Life) * Random.Range(0.8f, 1.2f);
                    ep.startSize = s.Size * Random.Range(0.7f, 1.3f);
                    ep.startColor = s.Color;
                    ps.Emit(ep, 1);
                }
                Emitted += n; LastId = s.Id; LastCount = n; LastHeavy = s.Heavy;
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the hit
        }

        internal void EmitForTest(string id, Vector3 at, Vector3 blow, bool killed)
        {
            var s = Find(Look, id);
            if (s != null) Emit(s, at, blow, CountFor(s, killed));
        }
        internal int ParticlesForTest(bool heavy) { var ps = heavy ? _heavy : _light; return ps != null ? ps.particleCount : 0; }
        internal static HitMatter EnsureForTest()
        {
            if (Instance == null) new GameObject("HitMatter").AddComponent<HitMatter>();
            return Instance;
        }
    }
}
