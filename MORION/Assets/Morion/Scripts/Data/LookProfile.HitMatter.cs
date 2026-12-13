using UnityEngine;

namespace Morion.Data
{
    // One creature's hit matter (Combat/HitMatter): what flies off it when struck.
    [System.Serializable]
    public class HitMatterStyle
    {
        [Tooltip("MonsterData.Id this style is for.")]
        public string Id = "";
        public Color Color = Color.white;
        [Tooltip("Bits per hit (doubled on the killing blow), their speed (m/s), life (s) and size (m).")]
        public int Count = 5;
        public float Speed = 2f;
        public float Life = 0.7f;
        public float Size = 0.1f;
        [Tooltip("Heavy bits (jelly) arc and fall; light bits (fur, spores) drift and sink slowly.")]
        public bool Heavy = true;
        [Tooltip("How much of the bits fly along the blow (0 = all around, 1 = mostly along it).")]
        [Range(0f, 1f)] public float Along = 0.55f;
    }

    public partial class LookProfile
    {
        [Header("Hit matter: what flies off a creature when struck (Combat/HitMatter)")]
        [Tooltip("On top of the shared sparks, each kind of creature sheds its own bits when hit: jelly droplets that arc and fall from slimes, tufts of fur that drift from foxes, spores that float off mushrooms. Kinds without a style shed nothing extra.")]
        public bool HitMatterEnabled = true;
        public HitMatterStyle[] HitMatterStyles =
        {
            new HitMatterStyle { Id = "slime", Color = new Color(0.55f, 0.92f, 0.62f, 0.85f), Count = 6, Speed = 3.2f, Life = 0.6f, Size = 0.11f, Heavy = true, Along = 0.6f },
            new HitMatterStyle { Id = "slime_king", Color = new Color(0.5f, 0.85f, 1f, 0.85f), Count = 9, Speed = 3.8f, Life = 0.75f, Size = 0.16f, Heavy = true, Along = 0.5f },
            new HitMatterStyle { Id = "fox", Color = new Color(1f, 0.74f, 0.46f, 0.9f), Count = 5, Speed = 1.5f, Life = 1.1f, Size = 0.08f, Heavy = false, Along = 0.45f },
            new HitMatterStyle { Id = "shroom", Color = new Color(0.93f, 0.84f, 0.96f, 0.8f), Count = 6, Speed = 1.2f, Life = 1.2f, Size = 0.1f, Heavy = false, Along = 0.3f },
        };
        [Tooltip("Gravity of heavy bits and light bits (x world gravity), and how much light bits wander as they drift.")]
        public float HitMatterHeavyGravity = 1.3f;
        public float HitMatterLightGravity = 0.08f;
        public float HitMatterLightWander = 0.35f;
    }
}
