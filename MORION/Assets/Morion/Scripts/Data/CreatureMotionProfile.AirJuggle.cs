using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Air juggle (MonsterAI.AirJuggle)")]
        [Tooltip("A creature popped into the air (Launch) that she hits again before it lands takes a share more damage and is knocked back up toward the top of its arc, so quick follow-ups keep it aloft; a word and sparks mark each air hit. Only so many lifts per launch (later air hits still land harder). Off in the automated runs (tests turn it on).")]
        public bool AirJuggleEnabled = true;
        [Tooltip("Extra damage on an air hit (share: 0.25 = +25%).")]
        public float AirJuggleBonus = 0.25f;
        [Tooltip("Lifts per launch, and how far each lift takes it back toward the top of its arc (0 = none, 1 = right to the top).")]
        public int AirJuggleMax = 3;
        [Range(0f, 1f)] public float AirJuggleLift = 0.7f;
        [Tooltip("The word over it (empty = none; {0} = the air hit's number) and the sparks per air hit.")]
        public string AirJuggleText = "공중 {0}연타!";
        public int AirJuggleSparks = 10;
        public Color AirJuggleColor = new Color(1f, 0.85f, 0.45f, 1f);
    }
}
