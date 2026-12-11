using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // A living layer of small things in the air around the heroine, on top of Atmosphere's older motes:
    // blinking fireflies over the grass at night, twinkling sun dust by day, and leaves letting go of the
    // nearby trees and tumbling down in the breeze. Three particle systems built in code with the
    // Art/Shaders/MorionMote shader (Resources/MorionFeel/MoteGlow, MoteLeaf). Kept at a target count
    // around her (no emission bursts), unscaled time so hit-stop doesn't freeze the air.
    // Tunables: LookProfile (Firefly*, SunDust*, Leaf*). Boots itself; no scene edit.
    public partial class AmbientMotes : MonoBehaviour
    {
        public static AmbientMotes Instance { get; private set; }

        struct Tree { public Transform T; public Vector3 Center, Extents; public float GroundY; }

        ParticleSystem _fireflies, _dust, _leaves;
        readonly List<Tree> _trees = new List<Tree>();
        Scene _scene; bool _sceneSeen;
        Transform _player;
        float _playerScan, _leafAcc, _fireflyTidy;
        float? _previewNight;
        ParticleSystem.Particle[] _buf;

        public int FireflyAlive => _fireflies != null ? _fireflies.particleCount : 0;
        public int SunDustAlive => _dust != null ? _dust.particleCount : 0;
        public int LeafAlive => _leaves != null ? _leaves.particleCount : 0;
        public int TreeCount => _trees.Count;
        public float Night { get; private set; }
        public int FirefliesEmitted { get; private set; }
        public int DustEmitted { get; private set; }
        public int NearTrees { get; private set; }
        public Transform Player => _player;

        LookProfile Data => LookDirector.Instance != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());
        LookProfile _fallback;

        partial void SeasonLeafColors(ref Color a, ref Color b);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("AmbientMotes").AddComponent<AmbientMotes>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var glow = Resources.Load<Material>("MorionFeel/MoteGlow");
            var leaf = Resources.Load<Material>("MorionFeel/MoteLeaf");
            if (glow == null || leaf == null)
            {
                Debug.LogWarning("[MORION] AmbientMotes: MoteGlow/MoteLeaf materials missing; ambient motes off.");
                return;
            }
            var D = Data;
            _fireflies = MakeSystem("Fireflies", glow, Mathf.Max(8, D.FireflyCount * 2));
            _dust = MakeSystem("SunDust", glow, Mathf.Max(8, D.SunDustCount * 2));
            _leaves = MakeSystem("Leaves", leaf, Mathf.Max(8, D.LeafMax));
            SetupFireflies(D); SetupDust(D); SetupLeaves(D);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // Self-tests / captures: hold night at a value (1 = full night); null = follow the clock.
        public void PreviewNight(float? n) => _previewNight = n;

        ParticleSystem MakeSystem(string name, Material mat, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = false; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.startSpeed = 0f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortMode = ParticleSystemSortMode.Distance;
            ps.Play();
            return ps;
        }

        static Gradient Blinks(int blinks, float low)
        {
            // up to 8 alpha keys: start dark, then on/off per blink
            var keys = new List<GradientAlphaKey> { new GradientAlphaKey(0f, 0f) };
            blinks = Mathf.Clamp(blinks, 1, 3);
            float span = 0.95f / blinks;
            for (int i = 0; i < blinks; i++)
            {
                float s = 0.04f + i * span;
                keys.Add(new GradientAlphaKey(1f, s + span * 0.35f));
                keys.Add(new GradientAlphaKey(low, s + span * 0.85f));
            }
            keys.Add(new GradientAlphaKey(0f, 1f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, keys.ToArray());
            return g;
        }

        void SetupFireflies(LookProfile D)
        {
            var noise = _fireflies.noise; noise.enabled = true; noise.strength = D.FireflyWander; noise.frequency = 0.35f;
            noise.scrollSpeed = 0.25f; noise.damping = true; noise.quality = ParticleSystemNoiseQuality.Medium;
            var col = _fireflies.colorOverLifetime; col.enabled = true; col.color = Blinks(D.FireflyBlinks, 0.12f);
        }

        void SetupDust(LookProfile D)
        {
            var noise = _dust.noise; noise.enabled = true; noise.strength = 0.12f; noise.frequency = 0.25f; noise.damping = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.45f, 0.45f),
                              new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0.6f, 0.8f), new GradientAlphaKey(0f, 1f) });
            var col = _dust.colorOverLifetime; col.enabled = true; col.color = g;
        }

        void SetupLeaves(LookProfile D)
        {
            var noise = _leaves.noise; noise.enabled = true; noise.strength = D.LeafSway; noise.frequency = 0.6f; noise.damping = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            var rot = _leaves.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-3.5f, 3.5f);
            // flutter: the leaf narrows and widens as it turns over
            var size = _leaves.sizeOverLifetime; size.enabled = true; size.separateAxes = true;
            var flip = new AnimationCurve();
            for (int i = 0; i <= 8; i++) flip.AddKey(i / 8f, (i % 2 == 0) ? 1f : 0.25f);
            size.x = new ParticleSystem.MinMaxCurve(1f, flip);
            size.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0f, 1f, 1f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
            var col = _leaves.colorOverLifetime; col.enabled = true; col.color = g;
        }

        void ScanScene()
        {
            _trees.Clear();
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("TreeHD_")) continue;
                bool any = false; Bounds b = default;
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled || r is ParticleSystemRenderer) continue;
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
                if (any) _trees.Add(new Tree { T = t, Center = b.center, Extents = b.extents, GroundY = b.min.y });
            }
        }

        public static float NightWeight(float t01) => Mathf.Clamp01(-Mathf.Sin(t01 * Mathf.PI * 2f) * 2f + 0.25f);

        void Update()
        {
            if (_fireflies == null) return;
            var scene = SceneManager.GetActiveScene();
            if (!_sceneSeen || scene != _scene) { _sceneSeen = true; _scene = scene; _player = null; _playerScan = 0f; ScanScene(); }
            float dt = Time.unscaledDeltaTime;
            _playerScan -= dt;
            if (_player == null && _playerScan <= 0f)
            {
                _playerScan = 1f;
                foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { _player = c.transform; break; }
            }
            if (_player == null) return;

            var D = Data;
            var day = DayNightCycle.Instance;
            Night = _previewNight ?? (day != null ? NightWeight(day.Time01) : 0f);
            float dayW = 1f - Night;
            Vector3 p = _player.position;

            // fireflies: retire the ones that wandered off or were left behind, then top up around her
            _fireflyTidy -= Time.unscaledDeltaTime;
            if (_fireflyTidy <= 0f) { _fireflyTidy = 0.25f; RetireStrayFireflies(p, D); }

            // fireflies: keep about FireflyCount * night alive
            int wantF = D.FirefliesEnabled ? Mathf.RoundToInt(D.FireflyCount * Mathf.SmoothStep(0f, 1f, (Night - 0.3f) / 0.5f)) : 0;
            for (int i = 0; i < 3 && _fireflies.particleCount < wantF; i++)
            {
                Vector2 c = Random.insideUnitCircle * D.FireflyRadius;
                _fireflies.Emit(new ParticleSystem.EmitParams
                {
                    position = p + new Vector3(c.x, Random.Range(D.FireflyHeight.x, D.FireflyHeight.y), c.y),
                    velocity = Random.insideUnitSphere * 0.15f,
                    startLifetime = Random.Range(5f, 9f),
                    startSize = Random.Range(D.FireflySize.x, D.FireflySize.y),
                    startColor = D.FireflyColor,
                }, 1);
                FirefliesEmitted++;
            }

            // sun dust: about SunDustCount * day
            int wantD = D.SunDustEnabled ? Mathf.RoundToInt(D.SunDustCount * Mathf.SmoothStep(0f, 1f, (dayW - 0.4f) / 0.5f)) : 0;
            for (int i = 0; i < 2 && _dust.particleCount < wantD; i++)
            {
                Vector2 c = Random.insideUnitCircle * D.SunDustRadius;
                var col = D.SunDustColor; col.a = D.SunDustStrength;
                _dust.Emit(new ParticleSystem.EmitParams
                {
                    position = p + new Vector3(c.x, Random.Range(0.4f, 3.2f), c.y),
                    velocity = new Vector3(Random.Range(-0.05f, 0.08f), Random.Range(0.01f, 0.06f), Random.Range(-0.05f, 0.05f)),
                    startLifetime = Random.Range(4f, 7f),
                    startSize = Random.Range(D.SunDustSize.x, D.SunDustSize.y),
                    startColor = col,
                }, 1);
                DustEmitted++;
            }

            // leaves from the trees near her (fewer at night)
            NearTrees = 0;
            float leafWind = ApplyLeafWind(D);
            if (D.LeavesEnabled && _trees.Count > 0)
            {
                Color ca = D.LeafColorA, cb = D.LeafColorB;
                SeasonLeafColors(ref ca, ref cb);
                float light = 0.35f + 0.65f * dayW;
                foreach (var tr in _trees)
                {
                    if (tr.T == null) continue;
                    float dx = tr.Center.x - p.x, dz = tr.Center.z - p.z;
                    if (dx * dx + dz * dz > D.LeafTreeRadius * D.LeafTreeRadius) continue;
                    NearTrees++;
                    _leafAcc += D.LeavesPerTree * SeasonLeafRateMul * dt * (0.3f + 0.7f * dayW);
                    while (_leafAcc >= 1f && _leaves.particleCount < D.LeafMax)
                    {
                        _leafAcc -= 1f;
                        var at = tr.Center + new Vector3(Random.Range(-0.7f, 0.7f) * tr.Extents.x, Random.Range(0.05f, 0.75f) * tr.Extents.y, Random.Range(-0.7f, 0.7f) * tr.Extents.z);
                        float fall = Mathf.Max(0.1f, D.LeafFallSpeed * Random.Range(0.8f, 1.2f));
                        float life = Mathf.Clamp((at.y - tr.GroundY) / fall, 1.5f, 14f);
                        var col = Color.Lerp(ca, cb, Random.value) * light; col.a = 1f;
                        _leaves.Emit(new ParticleSystem.EmitParams
                        {
                            position = at,
                            velocity = new Vector3(leafWind * Random.Range(0.6f, 1.3f), -fall, leafWind * Random.Range(-0.3f, 0.4f)),
                            startLifetime = life,
                            startSize = Random.Range(D.LeafSize.x, D.LeafSize.y),
                            rotation = Random.Range(0f, 360f),
                            startColor = col,
                        }, 1);
                    }
                }
                if (_leafAcc > 1f) _leafAcc = 1f;   // all leaves taken: don't bank a burst
            }
        }

        public int FirefliesRetired { get; private set; }

        void RetireStrayFireflies(Vector3 p, LookProfile D)
        {
            int n = _fireflies.particleCount;
            if (n == 0) return;
            if (_buf == null || _buf.Length < _fireflies.main.maxParticles) _buf = new ParticleSystem.Particle[_fireflies.main.maxParticles];
            n = _fireflies.GetParticles(_buf);
            float slack = Mathf.Max(0f, D.FireflyRecycleSlack);
            float r = D.FireflyRadius + slack, r2 = r * r;
            float lo = D.FireflyHeight.x - slack, hi = D.FireflyHeight.y + slack;
            bool changed = false;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = _buf[i].position - p;
                if (d.x * d.x + d.z * d.z > r2 || d.y < lo || d.y > hi)
                {
                    _buf[i].remainingLifetime = 0f;   // tiny and far away: gone between two blinks
                    changed = true; FirefliesRetired++;
                }
            }
            if (changed) _fireflies.SetParticles(_buf, n);
        }

        // Positions of the live particles of one layer (tests). which: 0 fireflies, 1 dust, 2 leaves.
        public List<Vector3> Positions(int which)
        {
            var ps = which == 0 ? _fireflies : which == 1 ? _dust : _leaves;
            var list = new List<Vector3>();
            if (ps == null) return list;
            if (_buf == null || _buf.Length < ps.main.maxParticles) _buf = new ParticleSystem.Particle[ps.main.maxParticles];
            int n = ps.GetParticles(_buf);
            for (int i = 0; i < n; i++) list.Add(_buf[i].position);
            return list;
        }
    }
}
