using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // GEAR_LEAFCIRCLET: the leaf circlet was woven by the forest spirit. With it worn, once she has stood still for
    // LeafCircletStill (no input, not rolling or swinging), a few green leaves drift up round her now and then and her
    // mana gathers faster, by LeafCircletMpPerSecond on top of the usual trickle. Any move breaks it. The mana is
    // gameplay, so it is off in automated runs unless a test turns it on; the leaves always show.
    // Numbers: HeroineMotionProfile.LeafCirclet*.
    public partial class PlayerController
    {
        internal static bool LeafLiveForTest;
        internal static bool LeafLive => MonsterAI.AutoRuns || LeafLiveForTest;
        internal static string HeadOverrideForTest;   // self-tests: pretend she wears this head gear (null: her own)
        float _leafStill, _leafNext;
        public bool LeafGathering { get; private set; }
        public int LeafPuffs { get; private set; }
        public float LeafMpGiven { get; private set; }

        public static bool IsLeafGear(HeroineMotionProfile P, string id)
        {
            if (P == null || P.LeafCircletItems == null || string.IsNullOrEmpty(id)) return false;
            foreach (var l in P.LeafCircletItems) if (l == id) return true;
            return false;
        }

        // Rule: mana gathered this frame, having stood still for `still` seconds.
        public static float LeafMp(float dt, float still, float needStill, float perSecond)
            => still >= Mathf.Max(0f, needStill) ? Mathf.Max(0f, perSecond) * Mathf.Max(0f, dt) : 0f;

        bool LeafBusy(bool moving) => moving || _dodgeTimer > 0f || _lungeTimer > -MP.SwingSettleSeconds || (_body != null && _body.IsDead);

        string WornHeadId()
        {
            if (HeadOverrideForTest != null) return HeadOverrideForTest;
            var it = State != null ? State.GetEquipped(ItemSlot.Head) : null;
            return it != null && it.Data != null ? it.Data.Id : null;
        }

        partial void StepLeafCirclet(float dt, bool moving, Morion.Core.StatBlock stats)
        {
            var P = MP;
            if (!P.LeafCircletEnabled || LeafBusy(moving) || !IsLeafGear(P, WornHeadId())) { _leafStill = 0f; LeafGathering = false; return; }
            _leafStill += dt;
            LeafGathering = _leafStill >= Mathf.Max(0f, P.LeafCircletStill);
            if (!LeafGathering) { _leafNext = 0f; return; }
            _leafNext -= dt;
            var hf = HitFeedback.Instance;
            if (_leafNext <= 0f && hf != null && P.LeafCircletLeaves > 0)
            {
                _leafNext = Mathf.Max(0.05f, P.LeafCircletEvery);
                Vector3 off = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 0.5f;
                hf.Burst(transform.position + off + Vector3.up * Random.Range(0.3f, 1.1f), P.LeafCircletLeaves, P.LeafCircletColor);
                LeafPuffs++;
            }
            if (!LeafLive || State == null || Morion.SkillCaster.RegenHoldForTest) return;   // a mana-measuring self-test holds this still
            float add = LeafMp(dt, _leafStill, P.LeafCircletStill, P.LeafCircletMpPerSecond);
            float room = Mathf.Max(0f, stats.MaxMP - State.CurrentMP);
            add = Mathf.Min(add, room);
            if (add <= 0f) return;
            State.CurrentMP += add;
            LeafMpGiven += add;
        }

        internal void LeafStepForTest(float dt, bool moving) { if (State != null) StepLeafCirclet(dt, moving, State.ComputeStats()); }
        internal void LeafClearForTest() { _leafStill = 0f; _leafNext = 0f; LeafGathering = false; }
        internal bool LeafBusyForTest => LeafBusy(false);
        internal bool LeafEnabledForTest => MP.LeafCircletEnabled;
        internal float LeafStillForTest => MP.LeafCircletStill;
        internal float LeafPerSecondForTest => MP.LeafCircletMpPerSecond;
    }
}
