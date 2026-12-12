using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_JUSTDODGE: when a monster's attack reaches the heroine within JustWindow of her dodge starting, the dodge
    // is perfect: the world slows for a breath (JustSlowScale, held JustSlowHold then eased back over JustSlowEase,
    // real time), a ring, sparks and a flash of light go off at her feet with "완벽 회피", and her next hit on a monster
    // within JustBonusSeconds lands as a critical counter (JustBonusMul, "완벽 반격"). It never touches time while the
    // game is paused, a hit stop holds time or her ultimate drives it. Off during automated runs unless a test forces it.
    public class JustDodge : MonoBehaviour
    {
        public static JustDodge Instance { get; private set; }
        public static int Perfects { get; private set; }
        public static int Counters { get; private set; }
        internal static bool ForceForTest;
        static bool Live => MonsterAI.AutoRuns || ForceForTest;

        float _slowStart = -100f, _bonusUntil = -100f;
        bool _driving;
        public bool Slowing => _driving;
        public bool BonusReady => Time.realtimeSinceStartup < _bonusUntil;
        public float LastSlowScale { get; private set; } = 1f;
        // The last perfect dodge: who dodged and where the nearest creature (the likely biter) stood.
        public static Combatant LastBody { get; private set; }
        public static Vector3 LastFrom { get; private set; }

        static HitFeelData F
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
            if (Instance == null) new GameObject("JustDodge").AddComponent<JustDodge>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // Pure rules.
        public static bool IsJust(float sinceDodge, float window, bool dodging) => dodging && sinceDodge >= 0f && sinceDodge <= window;

        public static float SlowAt(float t, float scale, float hold, float ease)
        {
            if (t < 0f) return 1f;
            if (t < hold) return scale;
            if (ease <= 0f || t >= hold + ease) return 1f;
            return Mathf.Lerp(scale, 1f, Mathf.SmoothStep(0f, 1f, (t - hold) / ease));
        }

        public static float BonusDamage(float raw, bool ready, float mul, out bool counter)
        {
            counter = ready && mul > 0f;
            return counter ? raw * mul : raw;
        }

        // Called from Combatant.TryEvade for the heroine; true when the dodge was perfect (the usual word is skipped).
        internal static bool Judge(Combatant her)
        {
            var D = F;
            if (!D.JustEnabled || her == null || !Live) return false;
            var ctl = her.GetComponent<Morion.Player.PlayerController>();
            bool dodging = ctl != null ? ctl.IsDodging : ForceForTest;
            if (!IsJust(Time.time - her.EvadeOpenedAt, D.JustWindow, dodging)) return false;
            if (Instance == null) new GameObject("JustDodge").AddComponent<JustDodge>();
            Instance.Go(her, D);
            return true;
        }

        void Go(Combatant her, HitFeelData D)
        {
            Perfects++;
            LastBody = her;
            LastFrom = NearestFoe(her.transform.position, her.transform.position - her.transform.forward * 2f);
            float now = Time.realtimeSinceStartup;
            _slowStart = now;
            _bonusUntil = now + Mathf.Max(0f, D.JustSlowHold + D.JustSlowEase) + Mathf.Max(0f, D.JustBonusSeconds);
            Vector3 feet = her.transform.position, at = feet + Vector3.up * 0.9f;
            CombatFx.Ring(feet, D.JustColor, D.JustRingRadius);
            if (D.JustLight > 0f) CombatFx.ImpactLight(feet, D.JustColor, D.JustLight);
            var hf = HitFeedback.Instance;
            if (hf != null && D.JustSparks > 0) hf.Burst(at, D.JustSparks, D.JustColor);
            if (!string.IsNullOrEmpty(D.JustText)) DamageNumber.Show(at + Vector3.up * 0.7f, D.JustText, DamageNumber.NumberKind.Guard);
        }

        static Vector3 NearestFoe(Vector3 at, Vector3 none)
        {
            float best = 8f * 8f; Vector3 pick = none;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai.Vanished) continue;
                var b = ai.GetComponent<Combatant>();
                if (b == null || b.IsDead) continue;
                float d = (ai.transform.position - at).sqrMagnitude;
                if (d < best) { best = d; pick = ai.transform.position; }
            }
            return pick;
        }

        // Called from Combatant.TakeDamage on a monster: her counter after a perfect dodge.
        internal static void Bonus(Combatant c, ref float raw, ref bool crit)
        {
            var I = Instance;
            if (I == null || c == null || c.IsPlayer) return;
            var D = F;
            raw = BonusDamage(raw, I.BonusReady, D.JustBonusMul, out bool counter);
            if (!counter) return;
            crit = true;
            I._bonusUntil = -100f;
            Counters++;
            var hf = HitFeedback.Instance;
            if (hf != null && D.JustBonusStop > 0f) hf.HitStop(D.JustBonusStop);
            if (!string.IsNullOrEmpty(D.JustBonusText))
                DamageNumber.Show(c.transform.position + Vector3.up * 2.4f, D.JustBonusText, DamageNumber.NumberKind.Crit);
        }

        static bool TimeIsMine()
        {
            if (Morion.PauseMenu.IsOpen) return false;
            var hf = HitFeedback.Instance;
            if (hf != null && Time.realtimeSinceStartup < hf.HitStopEndRealtime) return false;
            var ult = Morion.Player.UltimateStrike.Instance;
            return ult == null || ult.Now == Morion.Player.UltimateStrike.Phase.Ready;
        }

        void Update()
        {
            var D = F;
            float t = Time.realtimeSinceStartup - _slowStart;
            float total = Mathf.Max(0f, D.JustSlowHold) + Mathf.Max(0f, D.JustSlowEase);
            if (t >= 0f && t < total)
            {
                if (!TimeIsMine()) return;
                LastSlowScale = SlowAt(t, D.JustSlowScale, D.JustSlowHold, D.JustSlowEase);
                Time.timeScale = LastSlowScale;
                _driving = true;
            }
            else if (_driving)
            {
                _driving = false;
                LastSlowScale = 1f;
                if (TimeIsMine()) Time.timeScale = 1f;
            }
        }

        void OnDisable()
        {
            if (_driving && TimeIsMine()) Time.timeScale = 1f;
            _driving = false;
        }

        internal void ClearForTest()
        {
            _slowStart = -100f; _bonusUntil = -100f;
            if (_driving && TimeIsMine()) Time.timeScale = 1f;
            _driving = false; LastSlowScale = 1f;
        }
    }
}
