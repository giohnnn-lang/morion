using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // ULT_READYAURA: while her ultimate gauge is full and ready, a warm glow gathers around the heroine: motes of
    // light rise from a ring at her feet, a soft ring pulses on the ground now and then, and a small light breathes
    // at her side, so the ultimate being ready reads on her and not only on the gauge. The moment it fills, a burst
    // of sparks and a flash mark it. It fades out as soon as she casts or goes down. Her model is untouched; motes
    // go through the shared hit-spark system. Tunables: LookProfile.UltReady*.
    public class UltReadyAura : MonoBehaviour
    {
        public static UltReadyAura Instance { get; private set; }

        PlayerController _player;
        Combatant _body;
        Light _light;
        float _scan, _k, _moteCarry, _pulseT, _breathT;
        bool _wasReady;
        bool? _readyForTest;
        Vector3? _atForTest;

        // read-outs for the self-test
        public bool Ready { get; private set; }
        public float K => _k;
        public int MotesEmitted { get; private set; }
        public int Pulses { get; private set; }
        public int Bursts { get; private set; }
        public float LightIntensity => _light != null && _light.enabled ? _light.intensity : 0f;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("UltReadyAura").AddComponent<UltReadyAura>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---- pure rules ----
        public static bool IsReady(LookProfile L, bool full, bool idle, bool alive) => L != null && L.UltReadyEnabled && full && idle && alive;

        // Fade toward 1 when ready, toward 0 when not.
        public static float Step(float k, bool ready, float dt, float fadeIn, float fadeOut)
        {
            float rate = ready ? 1f / Mathf.Max(0.01f, fadeIn) : 1f / Mathf.Max(0.01f, fadeOut);
            return Mathf.MoveTowards(k, ready ? 1f : 0f, rate * Mathf.Max(0f, dt));
        }

        // The breathing light at phase t (s).
        public static float Breath(float t, float period) => 0.75f + 0.25f * Mathf.Sin(t / Mathf.Max(0.1f, period) * Mathf.PI * 2f);

        void LateUpdate()
        {
            var L = Look;
            float dt = Time.unscaledDeltaTime;
            if (_player == null)
            {
                _scan -= dt;
                if (_scan <= 0f) { _scan = 1f; _player = FindAnyObjectByType<PlayerController>(); _body = _player != null ? _player.GetComponent<Combatant>() : null; }
            }
            var u = UltimateStrike.Instance;
            bool ready = _readyForTest ?? IsReady(L, u != null && u.Full, u != null && u.Now == UltimateStrike.Phase.Ready,
                                                  _player != null && (_body == null || !_body.IsDead));
            if (Morion.MenuState.AnyOpen && _readyForTest == null) ready = false;
            Ready = ready;
            Vector3 feet = _atForTest ?? (_player != null ? _player.transform.position : Vector3.zero);

            if (ready && !_wasReady) FirstReady(feet);
            _wasReady = ready;
            _k = Step(_k, ready, dt, L.UltReadyFadeIn, L.UltReadyFadeOut);

            if (_k <= 0.001f || (_player == null && _atForTest == null))
            {
                if (_light != null) _light.enabled = false;
                _moteCarry = 0f; _pulseT = 0f;
                return;
            }

            // rising motes
            _moteCarry += Mathf.Max(0f, L.UltReadyMotes) * _k * dt;
            int n = Mathf.FloorToInt(_moteCarry);
            _moteCarry -= n;
            if (n > 0) EmitMotes(feet, n);

            // ground pulse (only at full strength, so a fading aura does not pulse)
            if (ready && L.UltReadyPulseEvery > 0f)
            {
                _pulseT -= dt;
                if (_pulseT <= 0f)
                {
                    _pulseT = L.UltReadyPulseEvery;
                    try { CombatFx.Ring(feet, L.UltReadyColor * Mathf.Max(0f, L.UltReadyPulseBright), Mathf.Max(0.1f, L.UltReadyPulseRadius)); }
                    catch (System.Exception e) { Debug.LogException(e); }
                    Pulses++;
                }
            }

            // breathing light
            _breathT += dt;
            if (L.UltReadyLight > 0f)
            {
                if (_light == null)
                {
                    var go = new GameObject("UltReadyLight");
                    go.transform.SetParent(transform, false);
                    _light = go.AddComponent<Light>();
                    _light.type = LightType.Point; _light.shadows = LightShadows.None;
                }
                _light.enabled = true;
                _light.color = L.UltReadyColor;
                _light.range = Mathf.Max(0.5f, L.UltReadyLightRange);
                _light.intensity = L.UltReadyLight * _k * Breath(_breathT, L.UltReadyBreath);
                _light.transform.position = feet + Vector3.up * 1.1f;
            }
            else if (_light != null) _light.enabled = false;
        }

        void EmitMotes(Vector3 feet, int n)
        {
            var hf = HitFeedback.Instance;
            if (hf == null) return;
            var L = Look;
            hf.Burst(Vector3.zero, 0, Color.clear);   // the spark system exists and plays
            var ps = hf.Sparks;
            if (ps == null) return;
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                Vector3 ring = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * L.UltReadyMoteRing * Random.Range(0.8f, 1.1f);
                ep.position = feet + ring + Vector3.up * Random.Range(0.05f, 0.3f);
                ep.velocity = Vector3.up * L.UltReadyMoteRise * Random.Range(0.8f, 1.2f) - ring * 0.15f;
                ep.startLifetime = Mathf.Max(0.1f, L.UltReadyMoteLife) * Random.Range(0.8f, 1.2f);
                ep.startSize = L.UltReadyMoteSize * Random.Range(0.7f, 1.3f);
                var c = L.UltReadyColor; c.a *= 0.85f;
                ep.startColor = c;
                ps.Emit(ep, 1);
            }
            MotesEmitted += n;
        }

        void FirstReady(Vector3 feet)
        {
            var L = Look;
            var hf = HitFeedback.Instance;
            try
            {
                if (hf != null && L.UltReadyBurst > 0) hf.Burst(feet + Vector3.up * 0.9f, L.UltReadyBurst, L.UltReadyColor);
                if (L.UltReadyFlash > 0f) CombatFx.ImpactLight(feet + Vector3.up * 0.9f, L.UltReadyColor, L.UltReadyFlash);
            }
            catch (System.Exception e) { Debug.LogException(e); }
            Bursts++;
            _pulseT = 0f;
        }

        // ---- test hooks ----
        internal void ForceForTest(bool? ready, Vector3? at) { _readyForTest = ready; _atForTest = at; }
        internal static UltReadyAura EnsureForTest()
        {
            if (Instance == null) new GameObject("UltReadyAura").AddComponent<UltReadyAura>();
            return Instance;
        }
    }
}
