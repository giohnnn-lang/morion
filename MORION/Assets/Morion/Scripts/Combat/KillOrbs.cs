using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Combat
{
    // Kill reward motes: when a monster falls, a little burst of gold and pale-blue experience orbs pops out of
    // it, hangs for a beat, then each orb accelerates into the heroine's chest and is absorbed with a tiny
    // chime that climbs in pitch as they stream in. One particle system (one draw call) whose particles are
    // steered every frame; unscaled time so hit-stop doesn't freeze them. Rewards themselves are granted by
    // GameLoop as before: this is presentation only. Tunables: LookProfile.Orb*.
    public class KillOrbs : MonoBehaviour
    {
        public static KillOrbs Instance { get; private set; }
        public int Spawned { get; private set; }
        public int Arrived { get; private set; }
        public int TimedOut { get; private set; }
        public int Flying => _ps != null ? _ps.particleCount : 0;

        ParticleSystem _ps;
        ParticleSystem.Particle[] _buf = new ParticleSystem.Particle[64];
        PlayerController _player;
        float _scan;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("KillOrbs").AddComponent<KillOrbs>();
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

        void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (!killed || c == null || c.IsPlayer || !Look.KillOrbsEnabled) return;
            var data = c.GetComponent<MonsterAI>()?.Data;
            var L = Look;
            int n = L.OrbBase;
            if (data != null)
            {
                n += Mathf.RoundToInt(data.XPReward / Mathf.Max(1f, L.OrbXpPerOrb));
                if (data.XPReward >= 100) n = L.OrbMax;   // the boss
            }
            Burst(HitFeedback.HitPoint(c), Mathf.Clamp(n, 1, Mathf.Max(1, L.OrbMax)));
        }

        bool EnsureSystem()
        {
            if (_ps != null) return true;
            var go = new GameObject("KillOrbParticles");
            go.transform.SetParent(transform, false);
            _ps = go.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.loop = false; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.maxParticles = 256;
            main.gravityModifier = 0f;
            var emission = _ps.emission; emission.enabled = false;
            var shape = _ps.shape; shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            // Same glowing soft-dot material as the hit sparks, so the look matches and it can share batches.
            var sparks = HitFeedback.Instance != null ? HitFeedback.Instance.Sparks : null;
            var sr = sparks != null ? sparks.GetComponent<ParticleSystemRenderer>() : null;
            if (sr != null && sr.sharedMaterial != null) r.sharedMaterial = sr.sharedMaterial;
            return true;
        }

        public void Burst(Vector3 from, int count)
        {
            if (count <= 0 || !EnsureSystem()) return;
            var L = Look;
            if (!_ps.isPlaying) _ps.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                Vector2 flat = Random.insideUnitCircle.normalized * Random.Range(0.4f, 1f);
                ep.position = from + new Vector3(flat.x, 0f, flat.y) * 0.15f;
                ep.velocity = new Vector3(flat.x, 0f, flat.y) * L.OrbBurst + Vector3.up * L.OrbBurstUp * Random.Range(0.7f, 1.15f);
                ep.startLifetime = Mathf.Max(0.5f, L.OrbMaxSeconds) + 1f;   // steered and absorbed long before this
                ep.startSize = L.OrbSize * Random.Range(0.8f, 1.15f);
                ep.startColor = (i % 2 == 0) ? L.OrbGold : L.OrbXp;
                _ps.Emit(ep, 1);
            }
            Spawned += count;
        }

        Vector3? Target()
        {
            if (_player == null)
            {
                if ((_scan -= Time.unscaledDeltaTime) > 0f) return null;
                _scan = 0.5f;
                _player = FindAnyObjectByType<PlayerController>();
                if (_player == null) return null;
            }
            return _player.transform.position + Vector3.up * Look.OrbChest;
        }

        void LateUpdate()
        {
            if (_ps == null || _ps.particleCount == 0) return;
            var L = Look;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            int n = _ps.particleCount;
            if (_buf.Length < n) _buf = new ParticleSystem.Particle[Mathf.NextPowerOfTwo(n)];
            n = _ps.GetParticles(_buf, n);
            var target = Target();
            float maxAge = Mathf.Max(0.5f, L.OrbMaxSeconds);
            for (int i = 0; i < n; i++)
            {
                var p = _buf[i];
                if (p.remainingLifetime <= 0f) continue;   // already absorbed, removed on the next simulation step
                float age = p.startLifetime - p.remainingLifetime;
                var v = p.velocity;
                if (age < L.OrbHang || target == null)
                {
                    // burst out and up, then slow to a hover
                    v.y -= 9f * dt;
                    v *= Mathf.Exp(-4.5f * dt);
                }
                else
                {
                    Vector3 to = target.Value - p.position;
                    float dist = to.magnitude;
                    if (dist < L.OrbArrive) { p.remainingLifetime = 0f; _buf[i] = p; Absorb(); continue; }
                    // steer: pull the velocity toward the target direction, harder the longer it has been flying
                    float pull = L.OrbHomeAccel * (1f + (age - L.OrbHang) * 2f);
                    v += to / dist * pull * dt;
                    v -= Vector3.ProjectOnPlane(v, to / dist) * Mathf.Min(1f, 6f * dt);   // trim sideways drift
                    if (v.magnitude > L.OrbHomeSpeed) v = v.normalized * L.OrbHomeSpeed;
                    // don't overshoot this frame
                    if (v.magnitude * dt > dist) { p.remainingLifetime = 0f; _buf[i] = p; Absorb(); continue; }
                    p.startSize = L.OrbSize * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(dist / 2f));
                }
                if (age > maxAge) { p.remainingLifetime = 0f; _buf[i] = p; TimedOut++; continue; }
                p.velocity = v;
                _buf[i] = p;
            }
            _ps.SetParticles(_buf, n);
        }

        void Absorb()
        {
            Arrived++;
            Morion.Systems.Sfx.PlayOrb();
        }
    }
}
