using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_RATTLE: a creature whose bite she turns aside twice in quick succession (MonsterAI.Parry, each
    // within RattleWindow of the last) loses its nerve for a while: it waits longer before biting again and little
    // nervous drops flick off its head, the storybook way of showing a creature that is not so sure of itself any
    // more. The boss never rattles. Numbers: CreatureMotionProfile.Rattle*.
    public partial class MonsterAI
    {
        float _lastParriedAt = -99f, _rattleUntil = -99f, _rattleDrop;
        public bool Rattled => Time.time < _rattleUntil && (_body == null || !_body.IsDead);
        public int Rattles { get; private set; }
        public int RattleDrops { get; private set; }

        // Rule: a parry rattles it when on and the last parry on it was no longer ago than the window.
        public static bool RattleDue(bool enabled, float sinceLastParry, float window) => enabled && sinceLastParry >= 0f && sinceLastParry <= Mathf.Max(0f, window);

        void RattleNote(CreatureMotionProfile M)
        {
            bool due = RattleDue(M.RattleEnabled, Time.time - _lastParriedAt, M.RattleWindow);
            _lastParriedAt = Time.time;
            if (!due || M.RattleSeconds <= 0f) return;
            _rattleUntil = Time.time + M.RattleSeconds;
            _attackCd = Mathf.Max(_attackCd, M.AttackCooldown + Mathf.Max(0f, M.RattleExtraCooldown));
            _rattleDrop = 0f;
            Rattles++;
        }

        void TickRattle()
        {
            if (!Rattled) return;
            var M = Motion;
            _rattleDrop -= Time.deltaTime;
            if (_rattleDrop > 0f) return;
            _rattleDrop = Mathf.Max(0.05f, M.RattleDropEvery);
            var hf = HitFeedback.Instance;
            if (hf == null || M.RattleDropSparks <= 0) return;
            float side = (RattleDrops % 2 == 0 ? 1f : -1f) * Mathf.Max(0f, M.RattleDropSide);
            Vector3 at = transform.position + Vector3.up * Mathf.Max(0.2f, M.RattleDropHeight) + transform.right * side;
            try { hf.Burst(at, M.RattleDropSparks, M.RattleDropColor); RattleDrops++; }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop play
        }

        internal void RattleNoteForTest() { if (Motion != null) RattleNote(Motion); }
        internal void RattleClearForTest() { _lastParriedAt = -99f; _rattleUntil = -99f; }
        internal float AttackCdForTest => _attackCd;
    }
}
