using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Leaf circlet (PlayerController.LeafCirclet): standing still in the leaf circlet, leaves drift round her and her mana gathers faster")]
        public bool LeafCircletEnabled = true;
        [Tooltip("ItemData.Id of the head gear woven by the forest spirit.")]
        public string[] LeafCircletItems = { "leaf_circlet" };
        [Tooltip("She must stand still this long (s) before the leaves gather.")]
        public float LeafCircletStill = 1f;
        [Tooltip("Extra mana per second while they gather (on top of the usual trickle).")]
        public float LeafCircletMpPerSecond = 3f;
        [Tooltip("A few leaves drift up round her every LeafCircletEvery s while they gather, and their colour.")]
        public float LeafCircletEvery = 0.45f;
        public int LeafCircletLeaves = 2;
        public Color LeafCircletColor = new Color(0.55f, 0.88f, 0.42f, 1f);
    }
}
