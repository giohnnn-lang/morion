using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_RIPOSTESTARS: the same little ring of stars a creature gets when it stands dizzy after a missed charge
    // (DizzyStars) also circles its head while it reels from a parried bite, for exactly as long as her counter
    // stays open (MonsterAI.Riposte). The ring fades out the moment the opening closes, whether she spent it or it
    // ran out, so the stars always mean "hit it now". Numbers: CreatureMotionProfile.RiposteStars, DizzyStar*.
    public partial class MonsterAI
    {
        public int RiposteStarsShown { get; private set; }
        public bool RiposteStarsHold => ParryExposed && Motion != null && Motion.RiposteStars;

        // Rule: show a ring when it is on, the creature has stars to show, and none is already circling it.
        public static bool RiposteStarsDue(bool enabled, int starCount, bool alreadyOver) => enabled && starCount > 0 && !alreadyOver;

        void ShowRiposteStars(CreatureMotionProfile M)
        {
            var cur = DizzyStars.Current;
            bool over = cur != null && cur.Over == this;
            if (!RiposteStarsDue(M.RiposteStars, M.DizzyStarCount, over)) return;
            if (DizzyStars.Show(this) != null) RiposteStarsShown++;
        }
    }
}
