using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Jelly globs (MonsterAI.Globs, JellyGlob): from mid range the boss sometimes stops, swells up and lobs a volley of jelly globs in high arcs, the first at her and the rest around her; a circle on the ground shows where each will land, and each splats there, hurting her if she is inside. Boss only; no volleys in the automated runs")]
        public bool GlobEnabled = true;
        [Tooltip("Range from her (m), chance per second while it may, seconds between volleys (shorter when enraged).")]
        public float GlobMinRange = 4f;
        public float GlobMaxRange = 12f;
        public float GlobChance = 0.45f;
        public float GlobCooldown = 8f;
        [Tooltip("Swell before the volley (s) and how much it swells (share); recoil on each throw (share); the pause after (s).")]
        public float GlobSwellSeconds = 0.7f;
        public float GlobSwell = 0.25f;
        public float GlobRecoil = 0.12f;
        public float GlobRecover = 0.5f;
        [Tooltip("Globs per volley, seconds between throws, flight time (s), arc height above the higher end (m), spread of the others around her (m).")]
        public int GlobCount = 3;
        public float GlobEvery = 0.18f;
        public float GlobFlight = 0.9f;
        public float GlobArc = 4f;
        public float GlobSpread = 2.2f;
        [Tooltip("Splat: hurt radius (m), damage (x its attack), knockback, glob size (m), colour, burst puffs, camera shake.")]
        public float GlobRadius = 1.4f;
        public float GlobDamageMul = 0.7f;
        public float GlobKnockback = 5f;
        public float GlobSize = 0.45f;
        public Color GlobColor = new Color(0.5f, 0.9f, 0.4f);
        public int GlobSplat = 14;
        public float GlobShake = 0.15f;
    }
}
