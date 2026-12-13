using UnityEngine;

namespace Morion.Data
{
    public partial class HitFeelData
    {
        [Header("Ember edge (PlayerController.EmberEdge / EquipLook.EmberEdge): after the fireball her blade keeps the fire a while and its hits set creatures alight")]
        public bool EmberEdgeEnabled = true;
        [Tooltip("How long the blade keeps the fire (s); it thins out over the last EmberEdgeFadeOut s. An ice nova puts it out (and a fireball thaws a frosted blade).")]
        public float EmberEdgeSeconds = 4f;
        public float EmberEdgeFadeOut = 1f;
        [Tooltip("A blade hit lights the creature (Combat.Burning) as if hit by this share of the blow (burn ticks are a share of that).")]
        [Range(0f, 2f)] public float EmberEdgeIgniteShare = 0.5f;
        [Tooltip("Look: embers at the struck creature (count), embers shed along the blade (count, every s), colour.")]
        public int EmberEdgeHitSparks = 6;
        public int EmberEdgeSparks = 1;
        public float EmberEdgeEvery = 0.07f;
        [ColorUsage(true, true)] public Color EmberEdgeColor = new Color(1.4f, 0.62f, 0.2f, 1f);
    }
}
