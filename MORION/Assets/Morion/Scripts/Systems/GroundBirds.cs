using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // Now and then by day a little flock of small brown birds glides down a few metres from the heroine and
    // spreads out on the ground: each one pecks (two quick dips, the body tipping with it), hops a short way,
    // looks about, and drifts back toward the others. When she comes close (or runs past nearby), a monster
    // wanders into them, a hit lands near them or dusk falls, they burst up one after another, away from the
    // trouble, wings beating fast, and are gone; another flock comes later somewhere else. Not in the areas
    // listed in BirdsSkipRegions. Procedural meshes drawn instanced (one call per part); no objects or assets.
    // Tunables: LookProfile.GroundBirds (GroundBird*). Boots itself.
    public class GroundBirds : MonoBehaviour
    {
        public static GroundBirds Instance { get; private set; }

        public enum State { Arrive, Ground, Flee }
        public enum Act { Idle, Peck, Hop, Look }

        public class Bird
        {
            public State State;
            public Act Act;
            public Vector3 Pos, Land, From, FleeDir, HopFrom, HopTo;
            public float Yaw, Pitch, HeadPitch, HeadYaw, HeadYawTo, Wing, Flap, Age, Delay, ActT, ActDur, NextAct;
            public bool Gone;
        }

        public class Flock
        {
            public Vector3 Spot;
            public readonly List<Bird> Birds = new List<Bird>();
            public bool Test, Fled, Landed;
            public float ArriveSeconds;
        }

        readonly List<Flock> _flocks = new();
        readonly List<Vector3> _monsters = new();
        readonly List<Matrix4x4> _bodyM = new(), _headM = new(), _beakM = new(), _wingM = new();
        readonly RaycastHit[] _hits = new RaycastHit[16];
        Mesh _body, _head, _beak, _wing;
        Material _bodyMat, _headMat, _beakMat, _wingMat;
        Transform _player;
        float _findPlayer, _scanMonsters, _nextFlock = 6f;
        Vector3 _lastHer, _herVel;
        bool _hadHer;
        LookProfile _fallback;
        System.Random _rng = new System.Random(515);

        internal Vector3? ThreatForTest;      // self-test: treat this point as her (and spawn no flocks of its own)
        internal bool IgnoreNightForTest;     // self-test: dusk does not send the test flock off

        public IReadOnlyList<Flock> Flocks => _flocks;
        public int Arrivals { get; private set; }
        public int Scatters { get; private set; }
        public int Pecks { get; private set; }
        public int Hops { get; private set; }
        public int Drawn { get; private set; }
        public float LastScatterTime { get; private set; } = -100f;
        public Flock LastScattered { get; private set; }

        // Middle of a flock's birds still about (false when every bird has gone).
        public static Vector3 FlockCenter(Flock f, out bool any)
        {
            Vector3 sum = Vector3.zero; int n = 0;
            if (f != null) foreach (var b in f.Birds) if (!b.Gone) { sum += b.Pos; n++; }
            any = n > 0;
            return n > 0 ? sum / n : (f != null ? f.Spot : Vector3.zero);
        }

        LookProfile Data => LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());

        // Where the wings' shoulders sit and the head turns, in the bird's own frame at size 1 (m).
        static readonly Vector3 Shoulder = new Vector3(0.02f, 0.055f, 0.005f);
        static readonly Vector3 Neck = new Vector3(0f, 0.058f, 0.03f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("GroundBirds").AddComponent<GroundBirds>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable() { Combatant.AnyDamaged += OnAnyDamaged; }
        void OnDisable() { Combatant.AnyDamaged -= OnAnyDamaged; }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var m in new[] { _body, _head, _beak, _wing }) if (m != null) Destroy(m);
            foreach (var m in new[] { _bodyMat, _headMat, _beakMat, _wingMat }) if (m != null) Destroy(m);
        }

        float R(float a, float b) => Mathf.Lerp(Mathf.Min(a, b), Mathf.Max(a, b), (float)_rng.NextDouble());
        float R(Vector2 r) => R(r.x, r.y);

        // ---- pure rules ---------------------------------------------------------------------------------------
        // A hop: straight from `from` to `to` with a parabola of `height` on top; u = 0..1.
        public static Vector3 HopArc(Vector3 from, Vector3 to, float height, float u)
        {
            u = Mathf.Clamp01(u);
            return Vector3.Lerp(from, to, u) + Vector3.up * (height * 4f * u * (1f - u));
        }

        // How far down the head is (0..1) u = 0..1 into a peck: two quick dips, up at both ends and between.
        public static float PeckDip(float u)
        {
            u = Mathf.Clamp01(u);
            float s = Mathf.Sin(u * Mathf.PI * 2f);
            return s * s;
        }

        // The way to fly off: flat, straight away from the trouble.
        public static Vector3 FleeDirection(Vector3 bird, Vector3 threat)
        {
            Vector3 d = bird - threat; d.y = 0f;
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.right;
        }

        public static bool Startled(float dist, float speed, LookProfile D)
            => dist < D.GroundBirdStartle || (speed > D.GroundBirdRunSpeed && dist < D.GroundBirdRunStartle);

        // Coming down to land, u = 0..1: across the ground easing out, height dropping sooner, so they glide in
        // low at the end; never below the landing point.
        public static Vector3 ArrivePath(Vector3 from, Vector3 to, float u)
        {
            u = Mathf.Clamp01(u);
            float eh = 1f - (1f - u) * (1f - u), ev = 1f - Mathf.Pow(1f - u, 2.5f);
            return new Vector3(Mathf.Lerp(from.x, to.x, eh), Mathf.Lerp(from.y, to.y, ev), Mathf.Lerp(from.z, to.z, eh));
        }

        // ---- ground -----------------------------------------------------------------------------------------------
        bool GroundBelow(Vector3 from, float depth, out Vector3 point, out Vector3 normal)
        {
            point = from; normal = Vector3.up;
            int n = Physics.RaycastNonAlloc(from, Vector3.down, _hits, depth, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (h.collider.GetComponentInParent<Combatant>() != null) continue;
                if (h.distance < best) { best = h.distance; point = h.point; normal = h.normal; found = true; }
            }
            return found;
        }

        bool SkipRegion(LookProfile D)
        {
            var rt = Morion.RegionTitle.Instance;
            if (rt == null || D.BirdsSkipRegions == null) return false;
            foreach (var s in D.BirdsSkipRegions) if (!string.IsNullOrEmpty(s) && s == rt.Current) return true;
            return false;
        }

        bool MonsterNear(Vector3 p, float r)
        {
            float r2 = r * r;
            foreach (var m in _monsters) { float dx = m.x - p.x, dz = m.z - p.z; if (dx * dx + dz * dz < r2 && Mathf.Abs(m.y - p.y) < 2f) return true; }
            return false;
        }

        bool TryPickSpot(LookProfile D, Vector3 her, out Vector3 spot)
        {
            spot = her;
            for (int i = 0; i < 10; i++)
            {
                float a = R(0f, Mathf.PI * 2f), d = R(D.GroundBirdLandRange);
                Vector3 p = her + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d;
                if (!GroundBelow(new Vector3(p.x, her.y + 3f, p.z), 3f + D.GroundBirdLandStep + 1f, out Vector3 g, out Vector3 nrm)) continue;
                if (nrm.y < 0.85f || Mathf.Abs(g.y - her.y) > D.GroundBirdLandStep) continue;
                if (WaterPonds.Covers(g.x, g.z, 0.4f + D.GroundBirdSpread)) continue;
                if (MonsterNear(g, D.GroundBirdMonsterClear)) continue;
                spot = g;
                return true;
            }
            return false;
        }

        Flock SpawnFlock(LookProfile D, Vector3 spot, bool arrive, bool test)
        {
            var f = new Flock { Spot = spot, Test = test, ArriveSeconds = Mathf.Max(0.2f, D.GroundBirdArriveSeconds) };
            int n = Mathf.Max(1, Mathf.RoundToInt(R(D.GroundBirdCount)));
            float heading = R(0f, 360f), now = Time.time;
            Vector3 fwd = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, Mathf.PI * 2f), rr = Mathf.Sqrt((float)_rng.NextDouble()) * D.GroundBirdSpread;
                Vector3 land = spot + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rr;
                if (!test && GroundBelow(land + Vector3.up * 0.6f, 1.5f, out Vector3 g, out Vector3 nrm) && nrm.y > 0.7f) land = g;
                var b = new Bird
                {
                    Land = land,
                    Yaw = heading + R(-50f, 50f),
                    Delay = arrive ? i * 0.12f + R(0f, 0.2f) : 0f,
                    Flap = R(0f, Mathf.PI * 2f),
                };
                b.From = land - fwd * D.GroundBirdArriveBack + Vector3.up * D.GroundBirdArriveHeight + new Vector3(R(-1f, 1f), R(-0.5f, 0.5f), R(-1f, 1f));
                if (arrive) { b.State = State.Arrive; b.Pos = b.From; }
                else { b.State = State.Ground; b.Pos = land; b.NextAct = now + R(D.GroundBirdIdle); }
                f.Birds.Add(b);
            }
            if (!arrive) { f.Landed = true; Arrivals++; }
            _flocks.Add(f);
            return f;
        }

        internal Flock SpawnFlockForTest(Vector3 spot, bool arrive) => SpawnFlock(Data, spot, arrive, true);
        internal void DropTestFlocksForTest()
        {
            _flocks.RemoveAll(f => f.Test);
            if (LastScattered != null && LastScattered.Test) LastScattered = null;
        }

        void Scatter(Flock f, Vector3 threat, LookProfile D)
        {
            if (f.Fled) return;
            f.Fled = true;
            Scatters++;
            LastScatterTime = Time.time; LastScattered = f;
            foreach (var b in f.Birds)
            {
                if (b.State == State.Flee) continue;
                b.State = State.Flee;
                b.Age = 0f;
                b.Delay = R(0f, D.GroundBirdFleeDelay);
                b.FleeDir = Quaternion.Euler(0f, R(-25f, 25f), 0f) * FleeDirection(b.Pos, threat);
                b.Act = Act.Idle;
            }
        }

        // Trouble at `at`: every flock with a bird within `radius` of it flies off. Returns how many did.
        public int Alarm(Vector3 at, float radius)
        {
            var D = Data;
            int n = 0;
            float r2 = radius * radius;
            foreach (var f in _flocks)
            {
                if (f.Fled) continue;
                foreach (var b in f.Birds)
                {
                    float dx = b.Pos.x - at.x, dz = b.Pos.z - at.z;
                    if (dx * dx + dz * dz > r2 || Mathf.Abs(b.Pos.y - at.y) > 4f) continue;
                    Scatter(f, at, D); n++;
                    break;
                }
            }
            return n;
        }

        void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (c == null || dmg <= 0f || _flocks.Count == 0) return;
            var D = Data;
            if (D != null) Alarm(c.transform.position, D.GroundBirdHitAlarm);
        }

        // ---- update ---------------------------------------------------------------------------------------------
        void Update()
        {
            var D = Data;
            Drawn = 0;
            if (D == null || !D.GroundBirdsEnabled) { if (_flocks.Count > 0) _flocks.Clear(); return; }
            float dt = Time.deltaTime, now = Time.time;

            _findPlayer -= Time.unscaledDeltaTime;
            if (_player == null && _findPlayer <= 0f)
            {
                _findPlayer = 2f;
                var pc = FindAnyObjectByType<Morion.Player.PlayerController>();
                if (pc != null) _player = pc.transform;
            }
            Vector3? her = ThreatForTest ?? (_player != null ? _player.position : (Vector3?)null);
            if (her.HasValue && dt > 1e-4f)
            {
                if (_hadHer)
                {
                    Vector3 v = (her.Value - _lastHer) / dt;
                    _herVel = v.magnitude > 20f ? Vector3.zero : Vector3.Lerp(_herVel, v, 1f - Mathf.Exp(-10f * dt));
                }
                _lastHer = her.Value; _hadHer = true;
            }
            else if (!her.HasValue) { _hadHer = false; _herVel = Vector3.zero; }
            float herSpeed = new Vector2(_herVel.x, _herVel.z).magnitude;

            _scanMonsters -= dt;
            if (_scanMonsters <= 0f)
            {
                _scanMonsters = 0.5f;
                _monsters.Clear();
                foreach (var m in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                    if (m != null && m.isActiveAndEnabled && !m.Vanished) _monsters.Add(m.transform.position);
            }

            var motes = AmbientMotes.Instance;
            float night = motes != null ? motes.Night : 0f;

            int natural = 0;
            foreach (var f in _flocks) if (!f.Test) natural++;
            if (natural < D.GroundBirdFlocks && her.HasValue && ThreatForTest == null && now >= _nextFlock)
            {
                if (night < D.GroundBirdNightLeave * 0.8f && !SkipRegion(D) && TryPickSpot(D, her.Value, out Vector3 spot)) SpawnFlock(D, spot, true, false);
                else _nextFlock = now + 3f;
            }

            for (int i = _flocks.Count - 1; i >= 0; i--)
            {
                var f = _flocks[i];
                if (!f.Fled)
                {
                    Vector3? threat = null;
                    if (her.HasValue)
                    {
                        Vector3 h = her.Value;
                        float dist = float.MaxValue;
                        foreach (var b in f.Birds)
                        {
                            if (Mathf.Abs(b.Pos.y - h.y) > 4f && b.State == State.Ground) continue;
                            dist = Mathf.Min(dist, new Vector2(b.Pos.x - h.x, b.Pos.z - h.z).magnitude);
                        }
                        if (Startled(dist, herSpeed, D)) threat = h;
                    }
                    if (threat == null && !(f.Test && IgnoreNightForTest) && night >= D.GroundBirdNightLeave) threat = f.Spot + Vector3.right * 0.01f;
                    if (threat == null)
                        foreach (var b in f.Birds)
                            if (MonsterNear(b.Pos, D.GroundBirdMonsterStartle)) { threat = b.Pos - Vector3.forward * 0.5f; break; }
                    if (threat.HasValue) Scatter(f, threat.Value, D);
                }

                bool allGone = true, allDown = true;
                foreach (var b in f.Birds)
                {
                    StepBird(f, b, D, dt, now);
                    if (!b.Gone) allGone = false;
                    if (b.State != State.Ground) allDown = false;
                }
                if (!f.Landed && allDown) { f.Landed = true; Arrivals++; }
                if (allGone)
                {
                    _flocks.RemoveAt(i);
                    if (!f.Test) _nextFlock = now + R(D.GroundBirdReturn);
                }
            }

            Draw(D);
        }

        void StepBird(Flock f, Bird b, LookProfile D, float dt, float now)
        {
            if (b.Gone) return;
            switch (b.State)
            {
                case State.Arrive:
                {
                    b.Age += dt;
                    float u = Mathf.Clamp01((b.Age - b.Delay) / f.ArriveSeconds);
                    b.Pos = ArrivePath(b.From, b.Land, u);
                    Vector3 d = b.Land - b.From; d.y = 0f;
                    if (d.sqrMagnitude > 1e-4f) b.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    b.Flap += dt * D.GroundBirdFlapHz * Mathf.PI * 2f;
                    if (u < 0.6f) { b.Wing = 10f + Mathf.Sin(b.Flap) * D.GroundBirdFlapDeg; b.Pitch = 8f; }
                    else if (u < 0.85f) { b.Wing = Mathf.Lerp(b.Wing, 8f, 1f - Mathf.Exp(-10f * dt)); b.Pitch = 5f; }
                    else { b.Wing = Mathf.Lerp(b.Wing, 60f, 1f - Mathf.Exp(-14f * dt)); b.Pitch = -22f; }
                    if (u >= 1f)
                    {
                        b.State = State.Ground; b.Pos = b.Land; b.Pitch = 0f;
                        b.Act = Act.Idle; b.NextAct = now + R(D.GroundBirdIdle);
                    }
                    break;
                }
                case State.Ground:
                {
                    b.Wing = Mathf.Lerp(b.Wing, -20f, 1f - Mathf.Exp(-12f * dt));
                    if (b.Act == Act.Idle)
                    {
                        b.HeadPitch = Mathf.Lerp(b.HeadPitch, 0f, 1f - Mathf.Exp(-12f * dt));
                        b.Pitch = Mathf.Lerp(b.Pitch, 0f, 1f - Mathf.Exp(-12f * dt));
                        b.HeadYaw = Mathf.MoveTowards(b.HeadYaw, b.HeadYawTo, 300f * dt);
                        if (now >= b.NextAct) StartAct(f, b, D);
                    }
                    else
                    {
                        b.ActT += dt;
                        float u = b.ActDur > 0f ? Mathf.Clamp01(b.ActT / b.ActDur) : 1f;
                        switch (b.Act)
                        {
                            case Act.Peck:
                                float dip = PeckDip(u);
                                b.HeadPitch = D.GroundBirdPeckDeg * dip; b.Pitch = D.GroundBirdPeckBodyDeg * dip;
                                break;
                            case Act.Hop:
                                b.Pos = HopArc(b.HopFrom, b.HopTo, D.GroundBirdHopHeight * D.GroundBirdSize, u);
                                b.Pitch = -10f * Mathf.Sin(u * Mathf.PI);
                                break;
                            case Act.Look:
                                b.HeadYaw = Mathf.MoveTowards(b.HeadYaw, b.HeadYawTo, 400f * dt);
                                break;
                        }
                        if (u >= 1f)
                        {
                            if (b.Act == Act.Hop) b.Pos = b.HopTo;
                            if (b.Act != Act.Look) b.HeadYawTo = 0f;
                            b.Act = Act.Idle; b.NextAct = now + R(D.GroundBirdIdle);
                        }
                    }
                    break;
                }
                case State.Flee:
                {
                    b.Age += dt;
                    b.Flap += dt * D.GroundBirdFlapHz * 1.3f * Mathf.PI * 2f;
                    if (b.Age < b.Delay) { b.Pitch = Mathf.Lerp(b.Pitch, 10f, 1f - Mathf.Exp(-20f * dt)); break; }   // a crouch before the jump
                    float t = b.Age - b.Delay;
                    float sp = D.GroundBirdFleeSpeed * Mathf.Min(1f, 0.4f + t * 1.5f);
                    float climb = D.GroundBirdFleeClimb * (t < 0.6f ? 1.3f : 1f);
                    b.Pos += (b.FleeDir * sp + Vector3.up * climb) * dt;
                    b.Yaw = Mathf.MoveTowardsAngle(b.Yaw, Mathf.Atan2(b.FleeDir.x, b.FleeDir.z) * Mathf.Rad2Deg, 900f * dt);
                    b.Pitch = -20f; b.HeadPitch = 0f; b.HeadYaw = 0f;
                    b.Wing = 15f + Mathf.Sin(b.Flap) * D.GroundBirdFlapDeg;
                    if (t > D.GroundBirdFleeSeconds) b.Gone = true;
                    break;
                }
            }
        }

        void StartAct(Flock f, Bird b, LookProfile D)
        {
            float r = (float)_rng.NextDouble();
            b.ActT = 0f;
            if (r < D.GroundBirdPeckShare)
            {
                b.Act = Act.Peck; b.ActDur = Mathf.Max(0.05f, D.GroundBirdPeckSeconds); Pecks++;
            }
            else if (r < D.GroundBirdPeckShare + D.GroundBirdHopShare)
            {
                Vector3 toSpot = f.Spot - b.Pos; toSpot.y = 0f;
                Vector3 dir;
                if (toSpot.magnitude > D.GroundBirdSpread * 0.8f) dir = Quaternion.Euler(0f, R(-30f, 30f), 0f) * toSpot.normalized;
                else { float a = R(0f, Mathf.PI * 2f); dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }
                Vector3 to = b.Pos + dir * R(D.GroundBirdHop) * D.GroundBirdSize;
                if (!f.Test && GroundBelow(to + Vector3.up * 0.4f, 1f, out Vector3 g, out Vector3 nrm) && nrm.y > 0.7f) to = g;
                else to.y = b.Pos.y;
                if (WaterPonds.Covers(to.x, to.z, 0.1f)) { b.Act = Act.Peck; b.ActDur = Mathf.Max(0.05f, D.GroundBirdPeckSeconds); Pecks++; return; }
                b.Act = Act.Hop; b.HopFrom = b.Pos; b.HopTo = to; b.ActDur = Mathf.Max(0.05f, D.GroundBirdHopSeconds);
                b.Yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; b.HeadYawTo = 0f; b.HeadYaw = 0f;
                Hops++;
            }
            else
            {
                b.Act = Act.Look; b.ActDur = R(0.4f, 0.9f);
                b.HeadYawTo = R(-D.GroundBirdLookDeg, D.GroundBirdLookDeg);
            }
        }

        // ---- drawing ----------------------------------------------------------------------------------------------
        void Draw(LookProfile D)
        {
            if (_flocks.Count == 0) return;
            if (_body == null) BuildMeshes();
            if (_bodyMat == null) _bodyMat = Mat("GroundBirdBody", 0.25f);
            if (_headMat == null) _headMat = Mat("GroundBirdHead", 0.3f);
            if (_beakMat == null) _beakMat = Mat("GroundBirdBeak", 0.5f);
            if (_wingMat == null) _wingMat = Mat("GroundBirdWing", 0.2f);
            Tint(_bodyMat, D.GroundBirdBody); Tint(_headMat, D.GroundBirdHead); Tint(_beakMat, D.GroundBirdBeak); Tint(_wingMat, D.GroundBirdWing);
            _bodyM.Clear(); _headM.Clear(); _beakM.Clear(); _wingM.Clear();
            float s = Mathf.Max(0.05f, D.GroundBirdSize);
            foreach (var f in _flocks)
                foreach (var b in f.Birds)
                {
                    if (b.Gone) continue;
                    var M = Matrix4x4.TRS(b.Pos, Quaternion.Euler(b.Pitch, b.Yaw, 0f), Vector3.one * s);
                    _bodyM.Add(M);
                    var H = M * Matrix4x4.TRS(Neck, Quaternion.Euler(b.HeadPitch, b.HeadYaw, 0f), Vector3.one);
                    _headM.Add(H); _beakM.Add(H);
                    var right = Quaternion.Euler(0f, b.State == State.Ground ? 80f : 15f, b.Wing);
                    var left = Quaternion.Euler(0f, -(b.State == State.Ground ? 80f : 15f), -b.Wing);
                    _wingM.Add(M * Matrix4x4.TRS(Shoulder, right, Vector3.one));
                    _wingM.Add(M * Matrix4x4.TRS(new Vector3(-Shoulder.x, Shoulder.y, Shoulder.z), left, new Vector3(-1f, 1f, 1f)));
                    Drawn++;
                }
            var cam = UnityEngine.Camera.main;
            Render(_bodyMat, _body, _bodyM, ShadowCastingMode.On, cam);
            Render(_headMat, _head, _headM, ShadowCastingMode.On, cam);
            Render(_beakMat, _beak, _beakM, ShadowCastingMode.Off, cam);
            Render(_wingMat, _wing, _wingM, ShadowCastingMode.On, cam);
        }

        void Render(Material mat, Mesh mesh, List<Matrix4x4> list, ShadowCastingMode shadows, UnityEngine.Camera cam)
        {
            if (mat == null || mesh == null || list.Count == 0) return;
            var rp = new RenderParams(mat) { shadowCastingMode = shadows, receiveShadows = true, layer = gameObject.layer, camera = cam };
            if (SystemInfo.supportsInstancing) Graphics.RenderMeshInstanced(rp, mesh, 0, list);
            else foreach (var m in list) Graphics.RenderMesh(rp, mesh, 0, m);   // no instancing (headless runs, old GPUs)
        }

        static Material Mat(string name, float smooth)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) return null;
            var m = new Material(sh) { name = name, enableInstancing = true };
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Cull", 0f);
            return m;
        }

        static void Tint(Material m, Color c) { if (m != null) { m.SetColor("_BaseColor", c); m.color = c; } }

        void BuildMeshes()
        {
            var v = new List<Vector3>(); var t = new List<int>();
            Ellipsoid(v, t, new Vector3(0f, 0.042f, -0.005f), new Vector3(0.026f, 0.024f, 0.045f), 6, 10);
            int b0 = v.Count;   // tail: a flat fan behind the body, tipped up a little
            v.Add(new Vector3(-0.008f, 0.05f, -0.038f)); v.Add(new Vector3(0.008f, 0.05f, -0.038f));
            v.Add(new Vector3(0.012f, 0.058f, -0.085f)); v.Add(new Vector3(-0.012f, 0.058f, -0.085f));
            t.AddRange(new[] { b0, b0 + 2, b0 + 1, b0, b0 + 3, b0 + 2 });
            _body = Make("GroundBirdBody", v, t);

            v = new List<Vector3>(); t = new List<int>();
            Ellipsoid(v, t, new Vector3(0f, 0.012f, 0.012f), Vector3.one * 0.018f, 6, 10);
            _head = Make("GroundBirdHead", v, t);

            v = new List<Vector3>(); t = new List<int>();   // a short cone pointing forward
            Vector3 baseC = new Vector3(0f, 0.01f, 0.027f), tip = new Vector3(0f, 0.008f, 0.043f);
            const int sides = 6;
            v.Add(tip);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                v.Add(baseC + new Vector3(Mathf.Cos(a) * 0.005f, Mathf.Sin(a) * 0.004f, 0f));
            }
            for (int i = 0; i < sides; i++) t.AddRange(new[] { 0, 1 + (i + 1) % sides, 1 + i });
            _beak = Make("GroundBirdBeak", v, t);

            v = new List<Vector3> { new Vector3(0f, 0f, 0.012f), new Vector3(0.06f, 0f, -0.005f), new Vector3(0.05f, 0f, -0.03f), new Vector3(0f, 0f, -0.03f) };
            t = new List<int> { 0, 1, 2, 0, 2, 3 };
            _wing = Make("GroundBirdWing", v, t);
        }

        static Mesh Make(string name, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static void Ellipsoid(List<Vector3> v, List<int> t, Vector3 c, Vector3 r, int rings, int segs)
        {
            int start = v.Count;
            for (int i = 0; i <= rings; i++)
            {
                float th = Mathf.PI * i / rings;
                for (int j = 0; j <= segs; j++)
                {
                    float ph = Mathf.PI * 2f * j / segs;
                    v.Add(c + new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * r.x, Mathf.Cos(th) * r.y, Mathf.Sin(th) * Mathf.Sin(ph) * r.z));
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < segs; j++)
                {
                    int a = start + i * (segs + 1) + j, b = a + segs + 1;
                    t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
        }
    }
}
