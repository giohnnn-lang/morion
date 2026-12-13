using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Spore sneeze (MonsterBounce.SporeSneeze): her mushroom ring's healing spores make creatures close by sneeze")]
        public bool SporeSneezeEnabled = true;
        [Tooltip("Creatures within this distance of her (m) sneeze, each after a small random wait up to SporeSneezeJitter (s).")]
        public float SporeSneezeRadius = 3.2f;
        public float SporeSneezeJitter = 0.25f;
        [Tooltip("The breath in: how long (s), how far it rears back (deg) and how much it stretches up.")]
        public float SporeSneezeInhale = 0.45f;
        public float SporeSneezeInhaleDeg = 12f;
        public float SporeSneezeStretch = 0.12f;
        [Tooltip("The sneeze: a snap forward (deg, on the hit recoil's spring) and a little pop up (m).")]
        public float SporeSneezeSnapDeg = 22f;
        public float SporeSneezeHop = 0.07f;
        [Tooltip("Spores it sneezes out, and their colour.")]
        public int SporeSneezePuff = 6;
        public Color SporeSneezeColor = new Color(0.98f, 0.6f, 0.65f, 1f);
        [Tooltip("Its next bite waits at least this long (s), so the sneeze buys her a breath.")]
        public float SporeSneezeBiteHold = 0.8f;
    }
}
