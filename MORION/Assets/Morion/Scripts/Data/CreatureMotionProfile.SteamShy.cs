using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Steam shy (MonsterBounce.SteamShy): her hot blade cools with a hiss of steam, and creatures close by flinch away from it")]
        public bool SteamShyEnabled = true;
        [Tooltip("Creatures within this distance (m) of the blade when it hisses flinch.")]
        public float SteamShyRadius = 4f;
        [Tooltip("How long the flinch lasts (s), how far it leans away from the hiss (deg) and how high it starts up (m).")]
        public float SteamShySeconds = 0.8f;
        public float SteamShyLeanDeg = 16f;
        public float SteamShyHop = 0.06f;
        [Tooltip("How much it shrinks down (share) while it leans away.")]
        public float SteamShyCrouch = 0.08f;
        [Tooltip("A creature at the edge of the radius flinches this share as much as one right beside the blade.")]
        [Range(0f, 1f)] public float SteamShyEdgeShare = 0.4f;
    }
}
