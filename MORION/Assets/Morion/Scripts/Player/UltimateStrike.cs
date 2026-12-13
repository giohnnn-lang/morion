using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // The heroine's ultimate, "Dawn Bloom". A gauge fills as she fights (each hit she lands, more for a critical hit
    // or a kill, a little for each hit she takes). When it is full, the ultimate key (V) starts it:
    // - Gather: time eases into slow motion, the view pushes in, a ring of light closes in around her feet while a
    //   thin column of light rises; she cannot be hit meanwhile.
    // - Bloom: time snaps back with a short hit stop, the camera shakes and dips, light bursts from her, and a ring of
    //   light petals blooms outward across the ground; every foe the bloom reaches is struck (her attack x a big
    //   multiplier, crits as usual, thrown back hard) the moment the petals pass it, so near foes are hit first;
    //   a lance of light strikes down onto each one as it is hit (Combat.DawnLance).
    // Built in code (procedural petal and ring meshes, additive glow material); no assets, no scene edit.
    // Tunables: HitFeelData.Ultimate (Ult*). Boots itself.
    public partial class UltimateStrike : MonoBehaviour
    {
        public static UltimateStrike Instance { get; private set; }

        public enum Phase { Ready, Gather, Bloom }

        public float Gauge { get; private set; }
        public bool Full => Gauge >= 0.999f;
        public Phase Now { get; private set; } = Phase.Ready;
        public float GatherShare { get; private set; }   // 0..1 through the gather
        public float BloomShare { get; private set; }    // 0..1 of the wave's way out, then 1
        public float WaveRadiusNow { get; private set; }
        public float Fade { get; private set; } = 1f;     // the bloom's light, 1 .. 0 as it ends
        public Vector3 Center { get; private set; }
        public int Casts { get; private set; }
        public int Refused { get; private set; }
        public int PetalsAlive => _petals.Count;
        public float LastReleaseRealtime { get; private set; } = -100f;
        public IReadOnlyList<Combatant> HitOrder => _hitOrder;
        public IReadOnlyList<float> HitDamage => _hitDamage;

        // Self-tests: cast at this point (no heroine needed, she is not made untouchable), strike only these, use
        // this attack instead of hers.
        internal Vector3? CenterForTest;
        internal List<Combatant> OnlyForTest;
        internal float AttackForTest = 10f;
        internal void SetGaugeForTest(float g) => Gauge = Mathf.Clamp01(g);
        internal bool GatherShownForTest => _ring != null && _pillar != null;

        PlayerController _player;
        Combatant _body;
        float _findPlayer, _gatherT, _bloomT, _attack, _critChance;
        readonly List<Combatant> _targets = new();
        readonly HashSet<Combatant> _hit = new();
        readonly List<Combatant> _hitOrder = new();
        readonly List<float> _hitDamage = new();
        readonly List<Transform> _petals = new();
        readonly List<float> _petalAngles = new();
        readonly Collider[] _overlap = new Collider[64];
        GameObject _ring, _pillar;
        Mesh _petalMesh, _ringMesh;
        Material _petalMat, _ringMat, _pillarMat;

        static HitFeelData _fallback;
        static HitFeelData F
        {
            get
            {
                var hf = HitFeedback.Instance;
                if (hf != null && hf.Data != null) return hf.Data;
                if (_fallback == null) _fallback = Resources.Load<HitFeelData>("MorionFeel/HitFeel");
                if (_fallback == null) _fallback = ScriptableObject.CreateInstance<HitFeelData>();
                return _fallback;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("UltimateStrike").AddComponent<UltimateStrike>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable() { Combatant.AnyDamaged += OnAnyDamaged; }

        void OnDisable()
        {
            Combatant.AnyDamaged -= OnAnyDamaged;
            if (Now == Phase.Gather && !Morion.PauseMenu.IsOpen) Time.timeScale = 1f;
            Cleanup();
            Now = Phase.Ready;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var m in new Object[] { _petalMesh, _ringMesh, _petalMat, _ringMat, _pillarMat }) if (m != null) Destroy(m);
        }

        // ---- pure rules ---------------------------------------------------------------------------------------
        // The gauge after one damage event: hits she lands fill it (more for a crit or a kill), hits she takes a little.
        public static float Gain(float gauge, HitFeelData D, bool hurt, bool crit, bool killed)
        {
            float add = hurt ? D.UltGainHurt : D.UltGainHit + (crit ? D.UltGainCrit : 0f) + (killed ? D.UltGainKill : 0f);
            return Mathf.Clamp01(gauge + Mathf.Max(0f, add));
        }

        // Time scale u = 0..1 into the gather: from 1, eased down to `slow` over the first `ease` share, then held.
        public static float SlowAt(float u, float slow, float ease)
        {
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / Mathf.Max(0.01f, ease)));
            return Mathf.Lerp(1f, Mathf.Clamp(slow, 0.05f, 1f), k);
        }

        // How far the bloom has spread t seconds after the release.
        public static float WaveRadius(float t, float speed, float radius) => Mathf.Clamp(t * Mathf.Max(0.1f, speed), 0f, Mathf.Max(0f, radius));

        // The bloom's light: full while the wave travels, then fading to nothing over `after` seconds.
        public static float BloomFade(float t, float waveTime, float after)
        {
            if (t <= waveTime) return 1f;
            return Mathf.Clamp01(1f - (t - waveTime) / Mathf.Max(0.01f, after));
        }

        // Where a petal at this angle (deg, clockwise from +z) sits when the bloom has spread `wave` metres.
        public static Vector3 PetalPoint(Vector3 center, float angleDeg, float wave)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            return center + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * Mathf.Max(0f, wave);
        }

        // ---- gauge ----------------------------------------------------------------------------------------------
        void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            var D = F;
            if (c == null || dmg <= 0f || !D.UltEnabled || Now != Phase.Ready) return;   // the bloom's own hits never refill it
            if (OnlyForTest != null && !OnlyForTest.Contains(c)) return;   // self-tests: stray hits elsewhere in the scene don't feed it
            Gauge = Gain(Gauge, D, c.IsPlayer, crit, killed);
        }

        // PlayerController.ParryGain: a parry feeds the gauge though no damage was dealt. False when it can't take it.
        public bool Feed(float add)
        {
            if (add <= 0f || !F.UltEnabled || Now != Phase.Ready) return false;
            Gauge = Mathf.Clamp01(Gauge + add);
            return true;
        }

        // ---- cast -----------------------------------------------------------------------------------------------
        public bool TryCast()
        {
            var D = F;
            bool test = CenterForTest.HasValue;
            if (!D.UltEnabled || Now != Phase.Ready || !Full || Morion.PauseMenu.IsOpen
                || (!test && (_player == null || _body == null || _body.IsDead || Morion.MenuState.AnyOpen)))
            {
                Refused++;
                return false;
            }
            Gauge = 0f;
            Now = Phase.Gather; _gatherT = 0f; GatherShare = 0f; BloomShare = 0f; WaveRadiusNow = 0f; Fade = 1f;
            Center = test ? CenterForTest.Value : _player.transform.position;
            Casts++;
            if (!test)
            {
                _body.Evade((D.UltWindup + D.UltGuardAfter) * 1.2f);   // game time runs slow meanwhile, so this covers it
                var anim = _player.GetComponentInChildren<Animator>();
                if (anim != null) anim.SetTrigger("Cast");
                var st = _player.State;
                var stats = st != null ? st.ComputeStats() : default;
                _attack = st != null ? stats.Attack : AttackForTest;
                _critChance = st != null ? stats.CritChance : 0f;
            }
            else { _attack = AttackForTest; _critChance = 0f; }
            Morion.Systems.Sfx.PlaySkill();
            BuildGather(D);
            return true;
        }

        void Update()
        {
            var D = F;
            _findPlayer -= Time.unscaledDeltaTime;
            if ((_player == null || _body == null) && _findPlayer <= 0f)
            {
                _findPlayer = 2f;
                _player = FindAnyObjectByType<PlayerController>();
                _body = _player != null ? _player.GetComponent<Combatant>() : null;
            }
            if (Now == Phase.Ready && !Morion.MenuState.AnyOpen && Input.GetKeyDown(D.UltKey)) TryCast();
            if (Morion.PauseMenu.IsOpen) return;   // paused: hold everything, never touch time
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            if (Now == Phase.Gather)
            {
                if (!CenterForTest.HasValue && _player != null) Center = _player.transform.position;
                _gatherT += udt;
                float u = Mathf.Clamp01(_gatherT / Mathf.Max(0.05f, D.UltWindup));
                GatherShare = u;
                Time.timeScale = SlowAt(u, D.UltSlowScale, D.UltSlowEase);
                var cam = QuarterCam();
                if (cam != null) cam.Punch(D.UltFovPunch * Mathf.SmoothStep(0f, 1f, u));
                StepGather(D, u);
                if (u >= 1f) Release(D);
            }
            else if (Now == Phase.Bloom)
            {
                _bloomT += udt;
                float waveTime = D.UltRadius / Mathf.Max(0.1f, D.UltWaveSpeed);
                WaveRadiusNow = WaveRadius(_bloomT, D.UltWaveSpeed, D.UltRadius);
                BloomShare = D.UltRadius > 1e-3f ? WaveRadiusNow / D.UltRadius : 1f;
                Fade = BloomFade(_bloomT, waveTime, D.UltAfterSeconds);
                StrikeReached(D);
                StepPetals(D);
                if (_bloomT >= waveTime + D.UltAfterSeconds)
                {
                    Cleanup();
                    Now = Phase.Ready;
                    AfterglowBegin(D);   // UltimateStrike.Afterglow: the dawn light lingers on her blade
                }
            }
        }

        static Morion.Camera.QuarterViewCamera QuarterCam()
        {
            var c = UnityEngine.Camera.main;
            return c != null ? c.GetComponent<Morion.Camera.QuarterViewCamera>() : null;
        }

        void Release(HitFeelData D)
        {
            Time.timeScale = 1f;
            Now = Phase.Bloom; _bloomT = 0f; WaveRadiusNow = 0f; BloomShare = 0f; Fade = 1f;
            LastReleaseRealtime = Time.realtimeSinceStartup;
            DestroyGather();

            _targets.Clear(); _hit.Clear(); _hitOrder.Clear(); _hitDamage.Clear();
            int n = Physics.OverlapSphereNonAlloc(Center + Vector3.up * 0.8f, Mathf.Max(0.1f, D.UltRadius) + 0.5f, _overlap, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var c = _overlap[i] != null ? _overlap[i].GetComponentInParent<Combatant>() : null;
                if (c == null || c.IsPlayer || c.IsDead || _targets.Contains(c)) continue;
                if (OnlyForTest != null && !OnlyForTest.Contains(c)) continue;
                if (Flat(c.transform.position - Center) > D.UltRadius) continue;
                _targets.Add(c);
            }

            var hf = HitFeedback.Instance;
            if (hf != null)
            {
                hf.HitStop(D.UltHitStop);
                hf.Burst(Center + Vector3.up * 1f, Mathf.Max(0, D.UltBurst), D.UltColor);
            }
            var cam = QuarterCam();
            if (cam != null) { cam.Shake(D.UltShake, D.UltShakeSeconds); cam.Kick(Vector3.down, D.UltKick); }
            CombatFx.Ring(Center, D.UltCoreColor, D.UltRadius * 0.5f);
            CombatFx.Ring(Center, D.UltColor, D.UltRadius);
            CombatFx.ImpactLight(Center + Vector3.up * 1f, D.UltColor, D.UltLight);
            GroundCrack.Spawn(Center, D.UltRadius * Mathf.Max(0f, UiSkin.Look.CrackUltShare), UiSkin.Look.CrackUltSeam);   // GroundCrack
            Morion.Systems.Sfx.PlayHit(true, true, null);
            SpawnPetals(D);
            try { if (PetalDrift.Spawn(Center, D.UltRadius, D.UltColor, D.UltCoreColor) != null) Drifts++; }   // PetalDrift: light petals settle after the bloom
            catch (System.Exception e) { Debug.LogException(e); }
        }

        void StrikeReached(HitFeelData D)
        {
            for (int i = 0; i < _targets.Count; i++)
            {
                var c = _targets[i];
                if (c == null || _hit.Contains(c)) continue;
                Vector3 d = c.transform.position - Center; d.y = 0f;
                if (d.magnitude > WaveRadiusNow + 0.3f) continue;
                _hit.Add(c);
                if (c.IsDead) continue;
                bool crit = Random.value < _critChance;
                float raw = _attack * Mathf.Max(0f, D.UltDamageMul) * (crit ? 1.8f : 1f);
                float dealt = c.TakeDamage(raw, d.sqrMagnitude > 1e-4f ? d : Vector3.forward, D.UltKnock, crit);
                _hitOrder.Add(c); _hitDamage.Add(dealt);
                DamageNumber.Spawn(c.transform.position + Vector3.up * 1.6f, (crit ? "CRIT " : "") + Mathf.RoundToInt(dealt));
                var hf = HitFeedback.Instance;
                if (hf != null && D.UltBurstPerFoe > 0) hf.Burst(c.transform.position + Vector3.up * 0.9f, D.UltBurstPerFoe, D.UltCoreColor);
                FoeStruck(c, D);
                if (c.IsDead) ChainKill(c, D);   // UltimateStrike.Chain: a foe the bloom fells bursts into a small bloom
            }
        }

        partial void ChainKill(Combatant fell, HitFeelData D);   // UltimateStrike.Chain
        partial void AfterglowBegin(HitFeelData D);               // UltimateStrike.Afterglow

        // The blow on each foe the bloom reaches: a lance of light from the sky and a flower on the ground (DawnLance).
        public int Lances { get; private set; }
        public int Drifts { get; private set; }
        public int Knockdowns { get; private set; }
        void FoeStruck(Combatant c, HitFeelData D)
        {
            try { if (c != null && DawnLance.Spawn(c.transform.position, D.UltColor, D.UltCoreColor) != null) Lances++; }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the ultimate
            // MMOTION_ULTKNOCKDOWN: one that lived through it is knocked flat (MonsterAI.Knockdown)
            var ai = c != null && !c.IsDead ? c.GetComponent<MonsterAI>() : null;
            if (ai != null && ai.TryKnockdown(Center)) Knockdowns++;
        }
        internal void FoeStruckForTest(Combatant c, HitFeelData D) => FoeStruck(c, D);

        static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;

        // ---- look -------------------------------------------------------------------------------------------------
        Material Glow(ref Material m, string name)
        {
            if (m != null) return m;
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) return null;
            m = new Material(sh) { name = name };
            m.SetFloat("_Surface", 1f);   // transparent
            m.SetFloat("_Blend", 2f);     // additive
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.SetFloat("_Cull", 0f);
            m.renderQueue = 3000;
            return m;
        }

        static void SetGlow(Material m, Color c, float glow, float alpha)
        {
            if (m == null) return;
            m.SetColor("_BaseColor", new Color(c.r * glow, c.g * glow, c.b * glow, Mathf.Clamp01(alpha)));
        }

        static GameObject Piece(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        void BuildGather(HitFeelData D)
        {
            DestroyGather();
            if (_ringMesh == null) _ringMesh = BuildRing(48, 0.86f);
            _ring = Piece("UltGatherRing", _ringMesh, Glow(ref _ringMat, "UltRing"));
            _pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _pillar.name = "UltPillar";
            var col = _pillar.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);   // never something to hit or stand on
            var pr = _pillar.GetComponent<MeshRenderer>();
            pr.sharedMaterial = Glow(ref _pillarMat, "UltPillar");
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            StepGather(D, 0f);
        }

        void StepGather(HitFeelData D, float u)
        {
            float e = Mathf.SmoothStep(0f, 1f, u);
            if (_ring != null)
            {
                float r = Mathf.Lerp(Mathf.Max(0.3f, D.UltRadius * D.UltGatherRing), 0.35f, e);
                _ring.transform.position = Center + Vector3.up * 0.06f;
                _ring.transform.rotation = Quaternion.Euler(0f, u * 120f, 0f);
                _ring.transform.localScale = new Vector3(r, 1f, r);
                SetGlow(_ringMat, D.UltColor, D.UltGlow, 0.25f + 0.65f * e);
            }
            if (_pillar != null)
            {
                float h = Mathf.Lerp(0.2f, 3.2f, e), w = Mathf.Lerp(0.05f, 0.32f, e);
                _pillar.transform.position = Center + Vector3.up * (h * 0.5f);
                _pillar.transform.localScale = new Vector3(w, h * 0.5f, w);   // the cylinder primitive is 2 m tall
                SetGlow(_pillarMat, D.UltCoreColor, D.UltGlow, 0.15f + 0.5f * e);
            }
        }

        void DestroyGather()
        {
            if (_ring != null) Destroy(_ring);
            if (_pillar != null) Destroy(_pillar);
            _ring = null; _pillar = null;
        }

        void SpawnPetals(HitFeelData D)
        {
            ClearPetals();
            if (_petalMesh == null) _petalMesh = BuildPetal();
            var mat = Glow(ref _petalMat, "UltPetal");
            int n = Mathf.Clamp(D.UltPetals, 0, 32);
            float offset = Random.Range(0f, 360f);
            for (int i = 0; i < n; i++)
            {
                var go = Piece("UltPetal", _petalMesh, mat);
                _petals.Add(go.transform);
                _petalAngles.Add(offset + i * 360f / n);
            }
            StepPetals(D);
        }

        void StepPetals(HitFeelData D)
        {
            float wave = WaveRadiusNow, k = BloomShare;
            // a petal grows out of the centre, is biggest mid-way and narrows a little at the edge
            float len = Mathf.Max(0.05f, D.UltPetalLength) * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(k * 3f)) * Mathf.Lerp(1f, 0.8f, k);
            float wid = Mathf.Max(0.02f, D.UltPetalWidth) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(k * 2f));
            for (int i = 0; i < _petals.Count; i++)
            {
                var t = _petals[i];
                if (t == null) continue;
                float a = _petalAngles[i] + D.UltPetalSpin * k;
                Vector3 p = PetalPoint(Center, a, Mathf.Max(0f, wave - len * 0.5f));
                t.position = p + Vector3.up * (0.25f + 0.25f * Mathf.Sin(k * Mathf.PI));
                t.rotation = Quaternion.Euler(-D.UltPetalTilt, a, 0f);
                t.localScale = new Vector3(wid, 1f, len);
            }
            SetGlow(_petalMat, Color.Lerp(D.UltCoreColor, D.UltColor, k), D.UltGlow, 0.9f * Fade);
        }

        void ClearPetals()
        {
            foreach (var t in _petals) if (t != null) Destroy(t.gameObject);
            _petals.Clear(); _petalAngles.Clear();
        }

        void Cleanup()
        {
            DestroyGather();
            ClearPetals();
        }

        // A petal lying flat, pointing +z from its base at the origin, 1 m long and 1 m wide at its widest.
        static Mesh BuildPetal()
        {
            var v = new List<Vector3>
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0.32f, 0f, 0.22f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.34f, 0f, 0.8f),
                new Vector3(0f, 0f, 1f),
                new Vector3(-0.34f, 0f, 0.8f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(-0.32f, 0f, 0.22f),
                new Vector3(0f, 0f, 0.5f),   // centre of the fan
            };
            var t = new List<int>();
            for (int i = 0; i < 8; i++) t.AddRange(new[] { 8, i, (i + 1) % 8 });
            var m = new Mesh { name = "UltPetal" };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // A flat ring of radius 1 (inner edge at `inner`), for the gathering circle.
        static Mesh BuildRing(int segs, float inner)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                v.Add(d * inner); v.Add(d);
            }
            for (int i = 0; i < segs; i++)
            {
                int a = i * 2;
                t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
            }
            var m = new Mesh { name = "UltRing" };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
