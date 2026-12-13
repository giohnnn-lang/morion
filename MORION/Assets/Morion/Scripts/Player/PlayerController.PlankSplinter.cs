using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // GEAR_PLANKSPLINTER: the trainee's wooden shield is rough plank. When a bite is turned aside with it on her arm,
    // splinters fly off the planks into the biter: wood chips burst at the bite, and the nearest creature within
    // PlankSplinterRadius of it takes PlankSplinterShare of her attack and is pushed back a little. The damage is
    // gameplay, so it is off in automated runs unless a test turns it on; the chips always show.
    // Numbers: HeroineMotionProfile.PlankSplinter*.
    public partial class PlayerController
    {
        static readonly List<Combatant> _plankList = new();
        internal static bool PlankLiveForTest;
        internal static bool PlankLive => MonsterAI.AutoRuns || PlankLiveForTest;
        internal static List<Combatant> PlankOnlyForTest;   // self-tests: only these can be struck (still by distance)
        internal float? PlankAttackForTest;                 // self-tests: pretend her attack is this
        public int PlankSplinters { get; private set; }
        public int PlankSplinterHits { get; private set; }

        // Rules: is `id` a splintering shield; and the splinters' damage for an attack of `attack`.
        public static bool IsPlankGear(HeroineMotionProfile P, string id)
        {
            if (P == null || P.PlankSplinterItems == null || string.IsNullOrEmpty(id)) return false;
            foreach (var s in P.PlankSplinterItems) if (s == id) return true;
            return false;
        }
        public static float PlankDamage(float attack, float share) => Mathf.Max(0f, attack) * Mathf.Max(0f, share);

        partial void PlankSplinter(HeroineMotionProfile P, Vector3 biter)
        {
            if (!P.PlankSplinterEnabled || !IsPlankGear(P, WornShieldId())) return;
            PlankSplinters++;
            try
            {
                var hf = HitFeedback.Instance;
                if (hf != null && P.PlankSplinterChips > 0) hf.Burst(biter + Vector3.up * 0.7f, P.PlankSplinterChips, P.PlankSplinterColor);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the parry
            if (!PlankLive) return;
            float atk = PlankAttackForTest ?? (State != null ? State.ComputeStats().Attack : 0f);
            float dmg = PlankDamage(atk, P.PlankSplinterShare);
            if (dmg <= 0f || P.PlankSplinterRadius <= 0f) return;
            if (PlankOnlyForTest == null) MonsterAI.CollectLiveNear(biter, P.PlankSplinterRadius, _plankList);
            else
            {
                _plankList.Clear();
                foreach (var t in PlankOnlyForTest)
                {
                    if (t == null) continue;
                    var dd = t.transform.position - biter; dd.y = 0f;
                    if (dd.magnitude <= P.PlankSplinterRadius) _plankList.Add(t);
                }
            }
            Combatant best = null; float bestD = float.MaxValue;
            foreach (var c in _plankList)
            {
                if (c == null || c.IsDead || c == _body) continue;
                var dd = c.transform.position - biter; dd.y = 0f;
                if (dd.sqrMagnitude < bestD) { bestD = dd.sqrMagnitude; best = c; }
            }
            _plankList.Clear();
            if (best == null) return;
            Vector3 push = best.transform.position - transform.position; push.y = 0f;
            float dealt = best.TakeDamage(dmg, push.sqrMagnitude > 1e-4f ? push : transform.forward, P.PlankSplinterKnock, false);
            if (dealt <= 0f) return;
            PlankSplinterHits++;
            DamageNumber.Spawn(best.transform.position + Vector3.up * 1.5f, Mathf.RoundToInt(dealt).ToString());
        }

        internal void PlankSplinterForTest(Vector3 biter) => PlankSplinter(MP, biter);
        internal bool PlankEnabledForTest => MP.PlankSplinterEnabled;
        internal float PlankShareForTest => MP.PlankSplinterShare;
        internal float PlankRadiusForTest => MP.PlankSplinterRadius;
    }
}
