using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Felling the last monster close by is the end of a fight, so it gets the biggest beat: a longer hit stop, a
    // stronger shake and a deeper zoom punch than an ordinary kill. Numbers: HitFeelData.FinalKill.
    public partial class HitFeedback
    {
        public int FinalKills { get; private set; }

        public static bool IsFinalKill(bool enabled, bool killed, int othersNear) => enabled && killed && othersNear == 0;

        // Live monsters other than `fell` within the radius.
        public static int OthersNear(Combatant fell, float radius)
        {
            if (fell == null) return 0;
            int n = 0; float r2 = radius * radius;
            Vector3 at = fell.transform.position;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai == null || ai.Vanished || ai.gameObject == fell.gameObject) continue;
                var b = ai.GetComponent<Combatant>();
                if (b != null && b.IsDead) continue;
                if ((ai.transform.position - at).sqrMagnitude <= r2) n++;
            }
            return n;
        }

        // Returns the extra zoom punch (deg) for this kill, 0 when it is not the last one.
        float ApplyFinalKill(Combatant c, bool killed, ref float stop, ref float shake)
        {
            if (Data == null || !killed || !Data.FinalKillEnabled) return 0f;
            if (!IsFinalKill(true, true, OthersNear(c, Data.FinalKillRadius))) return 0f;
            FinalKills++;
            stop *= Mathf.Max(1f, Data.FinalKillStopMul);
            shake *= Mathf.Max(1f, Data.FinalKillShakeMul);
            return Data.FinalKillPunchDeg;
        }
    }
}
