using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_TAILCHASE: a playful creature (TailChaseSpecies, the fox) left standing idle now and then spins round
    // after its own tail: its body whirls a couple of turns on the spot with quick little hops, leaning into the turn,
    // then it stops and wobbles dizzily side to side for a moment. Spins alternate direction and come at uneven gaps,
    // so a pack never spins in step. Never the boss, never one hunting her, dozing, frozen, knocked about, busy
    // scratching, grazing, nuzzling or perking up, or dead; anything like that ends it at once. Only the body's look
    // turns (position and facing stay the AI's) and it ends back where it began. Numbers: CreatureMotionProfile.TailChase*.
    public partial class MonsterBounce
    {
        float _tcStill, _tcNextAt = -1f, _tcT = -1f, _tcDir = 1f;
        int _tcN;
        [System.NonSerialized] internal bool TailChaseFreeForTest;   // self-tests: any species, ignore what would bar it

        public int TailChases { get; private set; }
        public bool TailChasing => _tcT >= 0f;
        public float TailChaseSpinNow { get; private set; }    // spun so far this chase (deg, signed)
        public float TailChaseDizzyNow { get; private set; }   // dizzy wobble (deg)

        // ---- pure rules ----
        public static bool TailChaseSpeciesOf(CreatureMotionProfile P, string id)
        {
            if (P == null || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(P.TailChaseSpecies)) return false;
            foreach (var s in P.TailChaseSpecies.Split(','))
                if (s.Trim() == id) return true;
            return false;
        }
        // How far round it has spun at u = 0..1 of the spin (deg): eased off and eased to a stop at `turns` full turns.
        public static float TailChaseSpin(float u, float turns)
        {
            float k = Mathf.Clamp01(u);
            float e = k * k * (3f - 2f * k);
            return e * Mathf.Max(0f, turns) * 360f;
        }
        // The hop share t s into the spin at `hz` hops per s.
        public static float TailChaseHops(float t, float hz) => t <= 0f ? 0f : Mathf.Abs(Mathf.Sin(t * Mathf.Max(0.1f, hz) * Mathf.PI));
        // The dizzy wobble `t` s after the spin: side to side at `hz`, dying away to 0 over `dur`.
        public static float TailChaseDizzy(float t, float dur, float deg, float hz)
        {
            float d = Mathf.Max(0.05f, dur);
            if (t <= 0f || t >= d) return 0f;
            float fall = 1f - t / d;
            return Mathf.Sin(t * Mathf.Max(0.1f, hz) * Mathf.PI * 2f) * Mathf.Max(0f, deg) * fall * fall;
        }

        bool TailChaseBarred()
        {
            if (TailChaseFreeForTest) return _body != null && _body.IsDead;
            if (_body != null && _body.IsDead) return true;
            if (GetComponent<BossPulse>() != null) return true;
            if (!TailChaseSpeciesOf(Profile, SpeciesId)) return true;
            if (_ai != null && (_ai.HasTarget || _ai.Vanished || _ai.FrozenNow || _ai.KnockedDown || _ai.Launching)) return true;
            if (Tumbling || DrowsyBusy() || _drowsy > 0.5f || Scratching || Grazing || Nuzzling || HiccupPerking) return true;
            return false;
        }

        partial void StepTailChase(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            TailChaseSpinNow = 0f; TailChaseDizzyNow = 0f;
            if (P == null || !P.TailChaseEnabled) { _tcT = -1f; _tcStill = 0f; _tcNextAt = -1f; return; }
            if (TailChaseBarred()) { _tcT = -1f; _tcStill = 0f; _tcNextAt = -1f; return; }
            if (_tcT < 0f)
            {
                if (_energy >= 0.15f && !TailChaseFreeForTest) { _tcStill = 0f; _tcNextAt = -1f; return; }
                int id = IdleSeedId;
                if (_tcNextAt < 0f) _tcNextAt = Mathf.Max(0f, P.TailChaseAfter) + Mathf.Max(0f, P.TailChaseEvery) * 0.4f * ScratchSeed(id + 307, _tcN);
                _tcStill += dt;
                if (_tcStill < _tcNextAt) return;
                TailChaseBegin();
            }
            else if (_energy >= 0.15f && !TailChaseFreeForTest) { _tcT = -1f; _tcStill = 0f; _tcNextAt = -1f; return; }   // it set off: stop
            _tcT += dt;
            float spin = Mathf.Max(0.2f, P.TailChaseSeconds), dizzy = Mathf.Max(0f, P.TailChaseDizzySeconds);
            if (_tcT >= spin + dizzy) { _tcT = -1f; return; }
            if (_tcT < spin)
            {
                float u = _tcT / spin;
                TailChaseSpinNow = _tcDir * TailChaseSpin(u, Mathf.Round(Mathf.Max(0f, P.TailChaseTurns)));
                euler.y += TailChaseSpinNow;
                float env = Mathf.Sin(u * Mathf.PI);   // in and out of the whirl
                pos.y += Mathf.Max(0f, P.TailChaseHop) * TailChaseHops(_tcT, P.TailChaseHopHz) * env;
                euler.z += -_tcDir * Mathf.Max(0f, P.TailChaseLeanDeg) * env;   // leans into the turn
            }
            else
            {
                TailChaseDizzyNow = TailChaseDizzy(_tcT - spin, dizzy, P.TailChaseDizzyDeg, P.TailChaseDizzyHz);
                euler.z += TailChaseDizzyNow;
                euler.x += TailChaseDizzyNow * 0.4f;
            }
        }

        void TailChaseBegin()
        {
            var P = Profile;
            _tcT = 0f;
            _tcDir = (_tcN & 1) == 0 ? 1f : -1f;
            _tcN++;
            TailChases++;
            PlayCue();   // MonsterBounce.PlayCue: she may find it funny
            _tcNextAt = _tcStill + Mathf.Max(0.2f, P.TailChaseSeconds) + Mathf.Max(0f, P.TailChaseDizzySeconds)
                        + Mathf.Max(0.5f, P.TailChaseEvery) * (0.6f + 0.8f * ScratchSeed(IdleSeedId + 307, _tcN));
        }

        internal void TailChaseStartForTest() => TailChaseBegin();
        internal void TailChaseClearForTest() { TailChaseFreeForTest = false; _tcT = -1f; _tcStill = 0f; _tcNextAt = -1f; TailChaseSpinNow = 0f; TailChaseDizzyNow = 0f; }
    }
}
