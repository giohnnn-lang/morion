using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Villagers beckon (NpcLife.Beckon): one with something for her waves her over with eager hops")]
        public bool NpcBeckonEnabled = true;
        [Tooltip("She is within this distance (m) but not yet close enough to greet: a villager with a quest to give or hand in, or a shopkeeper, turns to her and beckons.")]
        public float NpcBeckonRange = 12f;
        [Tooltip("How fast (per s) it turns to her and away; how often (s) it gives an eager hop and lean toward her.")]
        public float NpcBeckonRate = 1.5f;
        public float NpcBeckonGap = 2.2f;
        [Tooltip("Each beckon: a hop (share of NpcGreetBounce) and a lean toward her (deg) lasting this long (s).")]
        public float NpcBeckonHop = 0.6f;
        public float NpcBeckonLeanDeg = 8f;
        public float NpcBeckonSeconds = 0.6f;
    }
}
