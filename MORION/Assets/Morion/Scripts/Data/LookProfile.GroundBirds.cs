using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Ground birds (GroundBirds): a little flock lands near her by day, pecks and hops about, and scatters when she comes close or a fight breaks out")]
        public bool GroundBirdsEnabled = true;
        [Tooltip("Flocks at once, birds per flock (min, max), bird size (x the base of about 12 cm long) and how far the birds spread around the landing spot (m).")]
        public int GroundBirdFlocks = 1;
        public Vector2 GroundBirdCount = new Vector2(3f, 5f);
        public float GroundBirdSize = 1f;
        public float GroundBirdSpread = 1.2f;
        [Tooltip("Where a flock lands: distance from her (min, max m), at most this far above or below her feet (m), clear of monsters by (m); seconds before the next flock comes (min, max).")]
        public Vector2 GroundBirdLandRange = new Vector2(7f, 14f);
        public float GroundBirdLandStep = 1.5f;
        public float GroundBirdMonsterClear = 4f;
        public Vector2 GroundBirdReturn = new Vector2(12f, 25f);
        [Tooltip("Arrival: they come down from this far back and this high (m) over this many seconds, flapping, then gliding, flaring the wings just before touching down.")]
        public float GroundBirdArriveBack = 8f;
        public float GroundBirdArriveHeight = 6f;
        public float GroundBirdArriveSeconds = 2.4f;
        [Tooltip("On the ground: seconds between actions (min, max); a peck (two quick dips) lasts, dips the head (deg) and tips the body (deg); a hop goes this far (min, max m), this high (m) and takes (s); a look turns the head (max deg).")]
        public Vector2 GroundBirdIdle = new Vector2(0.3f, 1.2f);
        public float GroundBirdPeckSeconds = 0.5f;
        public float GroundBirdPeckDeg = 65f;
        public float GroundBirdPeckBodyDeg = 18f;
        public Vector2 GroundBirdHop = new Vector2(0.12f, 0.35f);
        public float GroundBirdHopHeight = 0.06f;
        public float GroundBirdHopSeconds = 0.18f;
        public float GroundBirdLookDeg = 60f;
        [Range(0f, 1f)] public float GroundBirdPeckShare = 0.5f;
        [Range(0f, 1f)] public float GroundBirdHopShare = 0.3f;
        [Tooltip("Scatter: she comes this close (m), or this close (m) while moving faster than (m/s); a monster comes this close to a bird (m); a hit lands this close (m); dusk (night weight) sends them off too.")]
        public float GroundBirdStartle = 3.2f;
        public float GroundBirdRunStartle = 5.5f;
        public float GroundBirdRunSpeed = 3f;
        public float GroundBirdMonsterStartle = 2.2f;
        public float GroundBirdHitAlarm = 7f;
        [Range(0f, 1f)] public float GroundBirdNightLeave = 0.6f;
        [Tooltip("Flying off: each bird goes after a small delay (max s), away from the trouble at this speed (m/s) climbing at this speed (m/s), and is gone after (s).")]
        public float GroundBirdFleeDelay = 0.15f;
        public float GroundBirdFleeSpeed = 4.5f;
        public float GroundBirdFleeClimb = 2.6f;
        public float GroundBirdFleeSeconds = 5f;
        [Tooltip("Wing beat (Hz) and swing (deg) in flight.")]
        public float GroundBirdFlapHz = 11f;
        public float GroundBirdFlapDeg = 50f;
        [ColorUsage(false)] public Color GroundBirdBody = new Color(0.55f, 0.42f, 0.3f);
        [ColorUsage(false)] public Color GroundBirdHead = new Color(0.36f, 0.27f, 0.2f);
        [ColorUsage(false)] public Color GroundBirdWing = new Color(0.44f, 0.33f, 0.24f);
        [ColorUsage(false)] public Color GroundBirdBeak = new Color(0.85f, 0.66f, 0.3f);
    }
}
