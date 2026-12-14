using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Tail chase (MonsterBounce.TailChase): a playful creature left idle now and then spins round after its own tail, then wobbles dizzily")]
        public bool TailChaseEnabled = true;
        [Tooltip("Species (MonsterData.Id, comma separated) that chase their tails.")]
        public string TailChaseSpecies = "fox";
        [Tooltip("Standing still this long (s) before the first chase, then roughly every this many s (each keeps its own uneven rhythm).")]
        public float TailChaseAfter = 6f;
        public float TailChaseEvery = 20f;
        [Tooltip("The spin: how many turns, over how long (s), with hops at this rate (per s) this high (m) and a lean into the turn (deg).")]
        public float TailChaseTurns = 2f;
        public float TailChaseSeconds = 1.4f;
        public float TailChaseHopHz = 4f;
        public float TailChaseHop = 0.05f;
        public float TailChaseLeanDeg = 12f;
        [Tooltip("Dizzy afterwards: a side-to-side wobble (deg) at this rate (per s), dying away over this long (s).")]
        public float TailChaseDizzyDeg = 9f;
        public float TailChaseDizzyHz = 2.2f;
        public float TailChaseDizzySeconds = 1.1f;
    }
}
