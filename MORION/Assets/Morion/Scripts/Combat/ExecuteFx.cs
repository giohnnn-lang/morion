using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_EXECUTE (look): a creature felled by her finishing blow (Combatant.Execute) bursts gold: a ring on the
    // ground, a flash of light, sparks and the word "마무리!"; a finishing blow it survives throws a few sparks. While
    // she is near, creatures that can be finished off pulse a faint ring at their feet now and then, nearest first.
    // Self-boots and listens to Combatant.AnyDamaged. Numbers: HitFeelData.Execute*.
    public class ExecuteFx : MonoBehaviour
    {
        public static ExecuteFx Instance { get; private set; }

        public int Kills { get; private set; }
        public int Survived { get; private set; }
        public int CuePulses { get; private set; }
        public int LastCueCount { get; private set; }

        float _cueT;
        Transform _player;
        float _playerLook;

        static HitFeelData Feel
        {
            get
            {
                var hf = HitFeedback.Instance;
                if (hf != null && hf.Data != null) return hf.Data;
                if (_fallback == null) _fallback = ScriptableObject.CreateInstance<HitFeelData>();
                return _fallback;
            }
        }
        static HitFeelData _fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("ExecuteFx").AddComponent<ExecuteFx>();
        }

        internal static ExecuteFx EnsureForTest() { if (Instance == null) Boot(); return Instance; }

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
            if (!Combatant.ExecutePending || c == null || c != Combatant.LastExecuted) return;
            Combatant.ExecutePending = false;
            var F = Feel;
            Vector3 at = HitFeedback.HitPoint(c);
            var hf = HitFeedback.Instance;
            if (killed)
            {
                Vector3 ground = c.transform.position;
                CombatFx.Ring(ground, F.ExecuteColor, Mathf.Max(0.2f, F.ExecuteRingRadius));
                if (F.ExecuteLight > 0f) CombatFx.ImpactLight(at, F.ExecuteColor, F.ExecuteLight);
                if (hf != null && F.ExecuteSparks > 0) hf.Burst(at, F.ExecuteSparks, F.ExecuteColor);
                if (!string.IsNullOrEmpty(F.ExecuteText)) DamageNumber.Show(at + Vector3.up * 0.7f, F.ExecuteText, DamageNumber.NumberKind.Crit);
                Kills++;
            }
            else
            {
                if (hf != null && F.ExecuteNoKillSparks > 0) hf.Burst(at, F.ExecuteNoKillSparks, F.ExecuteColor);
                Survived++;
            }
        }

        void Update()
        {
            var F = Feel;
            if (!F.ExecuteEnabled || !F.ExecuteCueEnabled || !Combatant.ExecuteLive) { _cueT = 0f; return; }
            _cueT -= Time.deltaTime;
            if (_cueT > 0f) return;
            _cueT = Mathf.Max(0.2f, F.ExecuteCuePeriod);
            if (_player == null && Time.time >= _playerLook)
            {
                _playerLook = Time.time + 1f;
                var pc = FindAnyObjectByType<Morion.Player.PlayerController>();
                if (pc != null) _player = pc.transform;
            }
            if (_player == null) return;
            LastCueCount = MonsterAI.PulseExecuteCues(_player.position, F);
            CuePulses += LastCueCount;
        }

        // Self-test: run one cue pass now around `from`.
        internal int CueNowForTest(Vector3 from) { int n = MonsterAI.PulseExecuteCues(from, Feel); CuePulses += n; LastCueCount = n; return n; }
    }
}
