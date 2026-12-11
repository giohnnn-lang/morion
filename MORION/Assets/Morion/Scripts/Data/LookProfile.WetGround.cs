using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Wet ground: rain darkens the ground and gives it a soft sheen, and puddles gather on the dirt path (Art/Ground/MorionGround.shader, LookDirector.Weather)")]
        public bool WetGroundEnabled = true;
        [Tooltip("At full wetness: how much darker the grass and the dirt get (fraction).")]
        [Range(0f, 0.8f)] public float WetGrassDarken = 0.16f;
        [Range(0f, 0.8f)] public float WetDirtDarken = 0.32f;
        [Tooltip("At full wetness: smoothness of wet grass and wet dirt (dry ground is 0.02), so the sun leaves a soft sheen.")]
        [Range(0f, 1f)] public float WetGrassSmoothness = 0.22f;
        [Range(0f, 1f)] public float WetDirtSmoothness = 0.4f;
        [Tooltip("Puddles on the dirt path: share of the path that can hold water at full rain, patch size (m), smoothness, tint and darkening. They only start once the ground is about a third wet.")]
        public bool PuddlesEnabled = true;
        [Range(0f, 1f)] public float PuddleCover = 0.45f;
        public float PuddleScale = 5.5f;
        [Range(0f, 1f)] public float PuddleSmoothness = 0.9f;
        public Color PuddleTint = new Color(0.62f, 0.70f, 0.80f);
        [Range(0f, 1f)] public float PuddleDarken = 0.35f;
    }
}
