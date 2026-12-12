using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Combat
{
    // A lingering cloud of spores a mushroom puffed out (MonsterAI.SporeCloud). Soft pale puffs swell and drift
    // slowly inside its radius, a faint circle on the ground shows its edge, and it thins out over its last
    // SporeCloudFade seconds. While she stands in it she is slowed (PlayerController.SlowFor), and for a moment after
    // she leaves; the first time it catches her a word shows over her. No damage. Game time.
    // Numbers: CreatureMotionProfile.SporeCloud.
    public class SporeCloud : MonoBehaviour
    {
        CreatureMotionProfile _m;
        Transform _her;
        PlayerController _pc;
        ParticleSystem _ps;
        Transform _ring;
        Mesh _ringMesh;
        Color[] _ringCol;
        float _t, _emitCarry;
        bool _caught;

        public static int Clouds { get; private set; }
        public static int Catches { get; private set; }
        public static SporeCloud Last { get; private set; }
        public int Emitted { get; private set; }
        public bool Caught => _caught;
        public float Age => _t;
        public float RingAlphaShown { get; private set; }

        // Thickness 0..1 at age t: full until the fade starts, then down to nothing.
        public static float ThickAt(CreatureMotionProfile M, float t)
        {
            if (M == null || t < 0f) return 0f;
            float life = Mathf.Max(0.1f, M.SporeCloudSeconds), fade = Mathf.Clamp(M.SporeCloudFade, 0.01f, life);
            if (t >= life) return 0f;
            float k = (life - t) / fade;
            return Mathf.Clamp01(k);
        }

        // Does the cloud hold someone standing at `who`? (flat distance; up to about head height above it)
        public static bool Holds(Vector3 centre, Vector3 who, float radius)
        {
            Vector3 d = who - centre;
            float up = d.y; d.y = 0f;
            return d.magnitude <= radius && up > -1f && up < 2.5f;
        }

        public static SporeCloud Puff(CreatureMotionProfile M, Vector3 at, Transform her)
        {
            if (M == null) return null;
            var go = new GameObject("SporeCloud");
            go.transform.position = at;
            var c = go.AddComponent<SporeCloud>();
            c._m = M; c._her = her; c._pc = her != null ? her.GetComponent<PlayerController>() : null;
            c.Build();
            Clouds++; Last = c;
            return c;
        }

        void Build()
        {
            var M = _m;
            var pgo = new GameObject("Puffs");
            pgo.transform.SetParent(transform, false);
            _ps = pgo.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false; main.loop = false; main.maxParticles = 400;
            main.gravityModifier = -0.02f;
            var em = _ps.emission; em.enabled = false;
            var shape = _ps.shape; shape.enabled = false;
            var sol = _ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.5f, 1f), new Keyframe(1f, 1.2f)));
            var col = _ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = pgo.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) r.sharedMaterial = hf.Data.SparkMaterial;
            _ps.Play();

            _ringMesh = JellyGlob.Disc(0.9f, 1f, out _ringCol);
            var rgo = new GameObject("SporeRing");
            rgo.transform.SetParent(transform, false);
            rgo.transform.localPosition = Vector3.up * 0.05f;
            float R = Mathf.Max(0.1f, M.SporeCloudRadius);
            rgo.transform.localScale = new Vector3(R, 1f, R);
            rgo.AddComponent<MeshFilter>().sharedMesh = _ringMesh;
            var rr = rgo.AddComponent<MeshRenderer>();
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rr.receiveShadows = false;
            if (hf != null && hf.Data != null) rr.sharedMaterial = hf.Data.SparkMaterial;
            _ring = rgo.transform;

            // the first burst: a ring of puffs bursting out from the cap
            EmitPuffs(Mathf.RoundToInt(M.SporeCloudRate * 0.4f), true);
            Step(0f);
        }

        void EmitPuffs(int n, bool burst)
        {
            if (_ps == null || n <= 0) return;
            var M = _m;
            float R = Mathf.Max(0.1f, M.SporeCloudRadius);
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < n; i++)
            {
                Vector2 c = burst ? Random.insideUnitCircle * 0.3f : Random.insideUnitCircle * R * 0.92f;
                Vector2 out2 = burst ? Random.insideUnitCircle.normalized * R * 1.1f : Random.insideUnitCircle * 0.15f;
                ep.position = transform.position + new Vector3(c.x, Random.Range(0.3f, 1.4f), c.y);
                ep.velocity = new Vector3(out2.x, Random.Range(0.02f, 0.15f), out2.y);
                ep.startLifetime = Mathf.Max(0.1f, M.SporeCloudPuffLife) * Random.Range(0.75f, 1.25f);
                ep.startSize = Mathf.Max(0.05f, M.SporeCloudPuffSize) * Random.Range(0.7f, 1.4f);
                ep.startColor = M.SporeCloudColor;
                _ps.Emit(ep, 1);
            }
            if (burst) { var d = _ps.limitVelocityOverLifetime; d.enabled = true; d.drag = 2.5f; }
            Emitted += n;
        }

        void Update()
        {
            _t += Time.deltaTime;
            Step(Time.deltaTime);
            float life = Mathf.Max(0.1f, _m.SporeCloudSeconds);
            if (_t >= life + Mathf.Max(0.1f, _m.SporeCloudPuffLife) * 1.3f) Destroy(gameObject);
        }

        void Step(float dt)
        {
            var M = _m;
            float thick = ThickAt(M, _t);
            _emitCarry += Mathf.Max(0f, M.SporeCloudRate) * thick * dt;
            int n = Mathf.FloorToInt(_emitCarry);
            if (n > 0) { _emitCarry -= n; EmitPuffs(n, false); }

            float breathe = 1f + Mathf.Sin(_t * 3f) * 0.15f;
            RingAlphaShown = 0.5f * thick * breathe;
            var rc = M.SporeCloudColor * RingAlphaShown;
            for (int i = 0; i < _ringCol.Length; i++) _ringCol[i] = (i % 2 == 0 ? rc * 0.2f : rc);
            _ringMesh.colors = _ringCol;

            if (thick > 0f && _her != null && Holds(transform.position, _her.position, M.SporeCloudRadius))
            {
                if (_pc != null) _pc.SlowFor(M.SporeSlowShare, Mathf.Max(0.05f, M.SporeSlowLinger));
                if (!_caught)
                {
                    _caught = true; Catches++;
                    if (!string.IsNullOrEmpty(M.SporeSlowText))
                        DamageNumber.Show(_her.position + Vector3.up * 2.1f, M.SporeSlowText, DamageNumber.NumberKind.Guard);
                }
            }
        }

        void OnDestroy()
        {
            if (_ringMesh != null) Destroy(_ringMesh);
            if (Last == this) Last = null;
        }
    }
}
