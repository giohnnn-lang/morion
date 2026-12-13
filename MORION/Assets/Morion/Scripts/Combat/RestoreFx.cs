using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Data;
using Morion.Player;

namespace Morion.Combat
{
    // A drink or a heal you can see: a potion sends a fountain of sparkles up around the heroine in its colour
    // and a soft ring spreads out at her feet; any HP she regains shows a green "+N" over her head, mana from
    // the blue potion a blue "+N MP". Listens to PlayerController.PotionUsed and Combatant.AnyHealed.
    // The ring is a procedural mesh drawn with the additive spark material. Tunables: LookProfile.Restore*.
    public partial class RestoreFx : MonoBehaviour
    {
        public static RestoreFx Instance { get; private set; }

        class Ring { public Transform Follow; public Vector3 At; public float T; public Color C; }
        readonly List<Ring> _rings = new();
        Mesh _ring;
        Material _ringMat;

        // read-outs for the self-test
        public int Fountains { get; private set; }
        public int Numbers { get; private set; }
        public int LastSparkles { get; private set; }
        public string LastText { get; private set; } = "";
        public DamageNumber.NumberKind LastKind { get; private set; }
        public int ActiveRings => _rings.Count;
        public float RingRadius(int i) => i < _rings.Count ? RadiusAt(_rings[i].T) : 0f;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("RestoreFx").AddComponent<RestoreFx>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _ring = RingMesh(48, Mathf.Clamp(Look.RestoreRingWidth, 0.02f, 0.6f));
        }

        void OnEnable() { PlayerController.PotionUsed += OnPotion; Combatant.AnyHealed += OnHealed; }
        void OnDisable() { PlayerController.PotionUsed -= OnPotion; Combatant.AnyHealed -= OnHealed; }
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_ring != null) Destroy(_ring);
            if (_ringMat != null) Destroy(_ringMat);
        }

        // flat ring in XZ at radius 1, the band `half` wide either side; vertex alpha is 0 at both edges and 1 in
        // the middle, so it reads as a soft glowing line. Drawn scaled to the ring's radius (the band grows with it).
        static Mesh RingMesh(int seg, float half)
        {
            var v = new List<Vector3>(); var col = new List<Color>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(d * (1f - half)); v.Add(d); v.Add(d * (1f + half));
                col.Add(new Color(1f, 1f, 1f, 0f)); col.Add(Color.white); col.Add(new Color(1f, 1f, 1f, 0f));
            }
            for (int i = 0; i < seg; i++)
            {
                int a0 = i * 3, b0 = (i + 1) * 3;
                for (int k = 0; k < 2; k++)
                {
                    // wound so the face points up (+y) and survives back-face culling seen from above
                    t.Add(a0 + k); t.Add(b0 + k); t.Add(a0 + k + 1);
                    t.Add(a0 + k + 1); t.Add(b0 + k); t.Add(b0 + k + 1);
                }
            }
            var m = new Mesh { name = "RestoreRing" };
            m.SetVertices(v); m.SetColors(col); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        float RadiusAt(float t)
        {
            var L = Look;
            float u = Mathf.Clamp01(t / Mathf.Max(0.05f, L.RestoreRingSeconds));
            return Mathf.Lerp(L.RestoreRingStart, L.RestoreRingEnd, 1f - Mathf.Pow(1f - u, 3f));
        }

        internal void OnPotion(PlayerController who, bool red, float restored)
        {
            var L = Look;
            if (!L.RestoreFxEnabled || who == null) return;
            Fountain(who.transform, red ? L.RestoreRedSparkle : L.RestoreBlueSparkle);
            Scent(who.transform, red);   // RestoreFx.PotionScent: the smell drifting out (FX_POTIONSCENT)
            // HP numbers come from AnyHealed; mana has no heal event, so the blue potion shows its own
            if (!red && restored >= L.RestoreMinShown) Number(who.transform.position, "+" + Mathf.RoundToInt(restored) + " MP", DamageNumber.NumberKind.Mana);
        }

        internal void OnHealed(Combatant c, float amount)
        {
            var L = Look;
            if (!L.RestoreFxEnabled || c == null || !c.IsPlayer || amount < L.RestoreMinShown) return;
            Number(c.transform.position, "+" + Mathf.RoundToInt(amount), DamageNumber.NumberKind.Heal);
        }

        void Number(Vector3 feet, string text, DamageNumber.NumberKind kind)
        {
            Numbers++; LastText = text; LastKind = kind;
            DamageNumber.Show(feet + Vector3.up * Look.RestoreNumberHeight, text, kind);
        }

        public void Fountain(Transform who, Color c)
        {
            var L = Look;
            Fountains++;
            Vector3 feet = who.position;
            _rings.Add(new Ring { Follow = who, At = feet, T = 0f, C = c });
            var hf = HitFeedback.Instance;
            var ps = hf != null ? hf.Sparks : null;
            LastSparkles = 0;
            if (ps == null) return;
            if (!ps.isPlaying) ps.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            int n = Mathf.Max(0, L.RestoreSparkles);
            for (int i = 0; i < n; i++)
            {
                // spread evenly round her, at a few heights, rising and turning a little round her
                float a = (i / (float)Mathf.Max(1, n) + Random.Range(-0.03f, 0.03f)) * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var tangent = new Vector3(-d.z, 0f, d.x);
                ep.position = feet + d * L.RestoreRadius * Random.Range(0.8f, 1.1f) + Vector3.up * Random.Range(0.1f, 0.9f);
                ep.velocity = Vector3.up * L.RestoreRise * Random.Range(0.7f, 1.15f) + tangent * Random.Range(0.4f, 0.9f) - d * 0.15f;
                ep.startLifetime = L.RestoreSparkleLife * Random.Range(0.75f, 1.2f);
                ep.startSize = L.RestoreSparkleSize * Random.Range(0.7f, 1.3f);
                ep.startColor = Color.Lerp(c, Color.white, Random.Range(0f, 0.35f));
                ps.Emit(ep, 1);
                LastSparkles++;
            }
        }

        Material RingMat()
        {
            if (_ringMat != null) return _ringMat;
            var hf = HitFeedback.Instance;
            var src = hf != null && hf.Data != null ? hf.Data.SparkMaterial : null;
            if (src == null) return null;
            _ringMat = new Material(src) { name = "RestoreRing" };
            return _ringMat;
        }

        void Update()
        {
            var L = Look;
            float dt = Time.unscaledDeltaTime;
            var mat = _rings.Count > 0 ? RingMat() : null;
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                var r = _rings[i];
                r.T += dt;
                if (r.T >= L.RestoreRingSeconds) { _rings.RemoveAt(i); continue; }
                if (r.Follow != null) r.At = r.Follow.position;
                if (mat == null) continue;
                float u = r.T / Mathf.Max(0.05f, L.RestoreRingSeconds);
                float alpha = L.RestoreRingAlpha * Mathf.Clamp01(r.T / 0.06f) * (1f - u * u);
                var c = r.C; c.a = alpha;
                // the spark material is additive and vertex-coloured: tint by colour, fade by alpha
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", c);
                float rad = RadiusAt(r.T);
                var rp = new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, matProps = mpb };
                Graphics.RenderMesh(rp, _ring, 0, Matrix4x4.TRS(r.At + Vector3.up * 0.04f, Quaternion.identity, new Vector3(rad, 1f, rad)));
            }
        }

        internal void ClearForTest() { _rings.Clear(); }
    }
}
