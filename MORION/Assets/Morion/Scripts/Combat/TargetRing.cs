using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Combat
{
    // Soft target ring. The basic swing turns the heroine toward the nearest living creature within its aim range
    // (PlayerController.AimAtNearest); this shows which one that is, as a ring on the ground under it, before the
    // click. The ring fades in and out, slides when the target changes, its outer dashes turn slowly, it flashes
    // when that creature is hit and turns a warm warning colour while it winds up an attack. Hidden while a menu
    // is open or she is down. One quad, one draw (Morion/Ring shader). Tunables: LookProfile.TargetRing*.
    public class TargetRing : MonoBehaviour
    {
        public static TargetRing Instance { get; private set; }

        Material _mat;
        Mesh _quad;
        MaterialPropertyBlock _mpb;
        PlayerController _player;
        Combatant _playerBody;
        float _playerScan;
        readonly Collider[] _overlap = new Collider[32];
        readonly RaycastHit[] _hits = new RaycastHit[8];

        Vector3 _pos;
        float _radius, _alpha, _pulse, _spin, _warm;
        bool _placed;

        public Combatant Target { get; private set; }
        public float Alpha => _alpha;
        public float Radius => _radius;
        public Vector3 Position => _pos;
        public float Pulse => _pulse;
        public float Warm => _warm;
        public bool HasMaterial => _mat != null;
        public int Draws { get; private set; }

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("TargetRing").AddComponent<TargetRing>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var asset = Resources.Load<Material>("MorionFeel/Ring");
            if (asset != null) _mat = new Material(asset);
            else { var sh = Shader.Find("Morion/Ring"); if (sh != null) _mat = new Material(sh); }
            _mpb = new MaterialPropertyBlock();
            _quad = BuildQuad();
            Combatant.AnyDamaged += OnDamaged;
        }

        void OnDestroy()
        {
            Combatant.AnyDamaged -= OnDamaged;
            if (Instance == this) Instance = null;
            if (_mat != null) Destroy(_mat);
            if (_quad != null) Destroy(_quad);
        }

        void OnDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (c != null && c == Target && !killed) _pulse = Mathf.Max(_pulse, Look.TargetRingHitPulse);
        }

        static Mesh BuildQuad()
        {
            var m = new Mesh { name = "TargetRingQuad" };
            m.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateNormals();
            m.bounds = new Bounds(Vector3.zero, new Vector3(2f, 0.2f, 2f));
            return m;
        }

        // The creature a swing from `from` would turn toward: the living non-player Combatant within range with the
        // lowest PlayerController.AimCost (nearest, preferring the facing direction; same rule as AimAtNearest).
        public Combatant PickTarget(Vector3 from, float range, Vector3 facing = default, float facingWeight = 0f)
        {
            Combatant best = null;
            float bestDist = float.MaxValue;
            int n = Physics.OverlapSphereNonAlloc(from, range, _overlap, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var c = _overlap[i].GetComponent<Combatant>();
                if (c == null || c.IsPlayer || c.IsDead || !c.isActiveAndEnabled) continue;
                Vector3 to = c.transform.position - from; to.y = 0f;
                if (to.magnitude > range) continue;
                float d = Morion.Player.PlayerController.AimCost(facing, to, facingWeight);
                if (d < bestDist) { best = c; bestDist = d; }
            }
            return best;
        }

        // Ring radius for a creature: its ground footprint, scaled, plus a pad.
        public static float RingRadius(Transform t, LookProfile L)
        {
            return Morion.Systems.GrassField.FootprintRadius(t) * L.TargetRingScale + L.TargetRingPad;
        }

        float GroundY(Transform t)
        {
            Vector3 o = t.position + Vector3.up * 0.8f;
            int n = Physics.RaycastNonAlloc(o, Vector3.down, _hits, 3f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue, y = t.position.y;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (h.collider.GetComponentInParent<Combatant>() != null || h.collider is CharacterController) continue;
                if (h.distance < best) { best = h.distance; y = h.point.y; }
            }
            return y;
        }

        void LateUpdate()
        {
            var L = Look;
            float dt = Time.deltaTime;
            Draws = 0;
            if (_player == null)
            {
                _playerScan -= Time.unscaledDeltaTime;
                if (_playerScan <= 0f)
                {
                    _playerScan = 1f;
                    _player = FindAnyObjectByType<PlayerController>();
                    _playerBody = _player != null ? _player.GetComponent<Combatant>() : null;
                }
            }

            bool show = L.TargetRingEnabled && _mat != null && _player != null && !Morion.MenuState.AnyOpen
                        && (_playerBody == null || !_playerBody.IsDead);
            var pick = show ? PickTarget(_player.transform.position, L.TargetRingRange, _player.AimFacing, _player.AimFacingWeight) : null;

            if (pick != null)
            {
                Vector3 want = pick.transform.position; want.y = GroundY(pick.transform) + L.TargetRingLift;
                float wantR = RingRadius(pick.transform, L);
                if (!_placed || _alpha < 0.02f) { _pos = want; _radius = wantR; _placed = true; }
                else
                {
                    float k = 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, L.TargetRingSlide));
                    _pos = Vector3.Lerp(_pos, want, k);
                    _radius = Mathf.Lerp(_radius, wantR, k);
                }
                var ai = pick.GetComponent<MonsterAI>();
                float warmWant = ai != null && ai.WindingUp ? 1f : 0f;
                _warm = Mathf.MoveTowards(_warm, warmWant, dt / Mathf.Max(0.02f, L.TargetRingFade));
            }
            if (pick != Target && pick != null) _pulse = 0f;
            Target = pick;
            _alpha = Mathf.MoveTowards(_alpha, pick != null ? 1f : 0f, dt / Mathf.Max(0.01f, L.TargetRingFade));
            _pulse = Mathf.MoveTowards(_pulse, 0f, dt / Mathf.Max(0.02f, L.TargetRingPulseFade));
            _spin += dt * L.TargetRingSpin;
            if (_spin > 1000f) _spin -= 1000f;
            if (_alpha <= 0.001f || !_placed || _mat == null) return;

            Color c = Color.Lerp(L.TargetRingColor, L.TargetRingWarnColor, _warm);
            c.a *= _alpha;
            _mpb.SetColor("_BaseColor", c);
            _mpb.SetFloat("_Width", L.TargetRingWidth);
            _mpb.SetFloat("_Softness", L.TargetRingSoftness);
            _mpb.SetFloat("_Dashes", L.TargetRingDashes);
            _mpb.SetFloat("_DashFill", L.TargetRingDashFill);
            _mpb.SetFloat("_InnerFill", L.TargetRingInnerFill);
            _mpb.SetFloat("_Spin", _spin);
            _mpb.SetFloat("_Pulse", _pulse);
            float r = _radius * (1f + _pulse * 0.08f);
            var rp = new RenderParams(_mat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false, matProps = _mpb };
            Graphics.RenderMesh(rp, _quad, 0, Matrix4x4.TRS(_pos, Quaternion.identity, new Vector3(r, 1f, r)));
            Draws = 1;
        }

        public void ResetForTest() { _alpha = 0f; _placed = false; _pulse = 0f; _warm = 0f; Target = null; }
    }
}
