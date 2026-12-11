using UnityEngine;

namespace Morion.Data
{
    // Tunables for the procedural sound effects (Systems/Sfx). Asset: Resources/MorionFeel/Sfx.
    // Missing asset = these defaults. Every sound is synthesized in code, so there is nothing to license.
    [CreateAssetMenu(menuName = "Morion/Sfx Profile", fileName = "Sfx")]
    public partial class SfxProfile : ScriptableObject
    {
        [Header("Mix")]
        [Range(0f, 1f)] public float Master = 1f;
        [Tooltip("Random pitch range around 1 for every sound, so repeats never sound identical.")]
        public float PitchJitter = 0.05f;
        [Tooltip("How many sounds can ring at once; the oldest is cut when more start.")]
        public int Voices = 10;

        [Header("Combat")]
        public float Hit = 0.55f;
        public float Crit = 0.8f;
        public float Kill = 0.9f;
        [Tooltip("Air whoosh on each swing; pitch per combo step (1st, 2nd, finisher).")]
        public float Swing = 0.34f;
        public Vector3 SwingPitch = new Vector3(1f, 1.1f, 0.88f);
        public float Skill = 0.7f;

        [Header("Movement")]
        [Tooltip("Soft footstep on each real foot plant; louder when running. Left/right feet are pitched apart a little.")]
        public float Step = 0.14f;
        public float StepRun = 0.2f;
        public float StepRunSpeed = 3.4f;
        public float StepPitchSplit = 0.06f;
        [Tooltip("Steps closer together than this (s) are skipped so a shuffle never rattles.")]
        public float StepMinGap = 0.09f;
        public float Dodge = 0.4f;
        public float Land = 0.35f;

        [Header("Pickups and UI")]
        public float Pickup = 0.7f;
        public float LevelUp = 0.85f;
        public float Death = 0.9f;
        public float UiClick = 0.28f;
        public float UiOpen = 0.3f;
        public float UiDeny = 0.4f;
        public float Buy = 0.5f;
        [Tooltip("Tiny chime as each kill orb reaches her; a quick stream climbs in pitch by OrbPitchStep per orb up to OrbPitchMax.")]
        public float Orb = 0.12f;
        public float OrbPitchStep = 0.035f;
        public float OrbPitchMax = 1.4f;
        public float OrbMinGap = 0.04f;
        [Tooltip("Quest: soft tick on each counted kill (pitch climbs toward the goal by up to QuestTickRise), and the chime for goal reached / quest complete.")]
        public float QuestTick = 0.22f;
        public float QuestTickRise = 0.25f;
        public float QuestChime = 0.45f;
        [Tooltip("Putting on a piece of equipment: a cloth swish and a small clasp click.")]
        public float Equip = 0.42f;
        [Tooltip("A monster noticing her: two quick rising pips.")]
        public float Alert = 0.3f;
        [Tooltip("Drinking a potion: two little bubbles, then a rising sparkle.")]
        public float Potion = 0.45f;
        [Tooltip("Boss intro: a deep drum hit under a soft rising chord.")]
        public float BossIntro = 0.7f;
        [Tooltip("A step in pond water: a soft splash with a bubble or two.")]
        public float Wade = 0.22f;
        [Tooltip("Opening a treasure chest: a short wooden creak, then a bright rising chime.")]
        public float Chest = 0.5f;

        [Header("Ambience: a quiet sound bed that follows the area she is in (see LookProfile.Regions)")]
        public bool AmbienceEnabled = true;
        public float AmbienceVolume = 0.32f;
        [Tooltip("Seconds to cross-fade from one area's bed to the next.")]
        public float AmbienceFade = 2.5f;
        [Tooltip("Which bed plays in which area (by the region's name). Areas not listed get AmbienceDefaultBed.")]
        public System.Collections.Generic.List<AmbienceZone> AmbienceZones = new System.Collections.Generic.List<AmbienceZone>
        {
            new AmbienceZone { Region = "모리온 마을", Bed = AmbienceBed.Birds, Volume = 1f },
            new AmbienceZone { Region = "이끼 동굴", Bed = AmbienceBed.Cave, Volume = 1.1f },
        };
        public AmbienceBed AmbienceDefaultBed = AmbienceBed.Breeze;
        [Tooltip("Birdsong level at night (1 = same as day); the beds go quieter while a menu is open.")]
        [Range(0f, 1f)] public float AmbienceNightBirds = 0.15f;
        [Range(0f, 1f)] public float AmbienceMenuDuck = 0.45f;

        public static SfxProfile LoadOrDefault()
        {
            var p = Resources.Load<SfxProfile>("MorionFeel/Sfx");
            return p != null ? p : CreateInstance<SfxProfile>();
        }
    }

    public enum AmbienceBed { None, Birds, Breeze, Cave }

    [System.Serializable]
    public class AmbienceZone
    {
        public string Region = "";
        public AmbienceBed Bed = AmbienceBed.Breeze;
        public float Volume = 1f;
    }
}
