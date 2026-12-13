using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Hurt direction: which way the blow came from (UI/HurtCompass)")]
        [Tooltip("When something hurts her, a soft red arc shows briefly around her on the screen, on the side the blow came from. It turns with the camera while it lasts, so a hit from a rock, a shockwave or a fox behind her still says where to look.")]
        public bool HurtDirEnabled = true;
        [Tooltip("Distance (px at 1080p) from her on the screen to the arc, the arc's size, and how high on her body (m) the circle is centred.")]
        public float HurtDirRadius = 135f;
        public float HurtDirSize = 120f;
        public float HurtDirChest = 0.9f;
        [Tooltip("Arc colour (alpha is the strongest it gets).")]
        public Color HurtDirColor = new Color(1f, 0.3f, 0.22f, 0.85f);
        [Tooltip("How long one arc lasts (s, unscaled so hit stop does not freeze it), how fast it appears (s), and how big it pops in (1 = no pop).")]
        public float HurtDirLife = 0.9f;
        public float HurtDirFadeIn = 0.07f;
        public float HurtDirPop = 1.25f;
        [Tooltip("A new blow within this angle (deg) of a showing arc refreshes that arc instead of adding one; at most this many arcs show at once.")]
        public float HurtDirMergeDeg = 30f;
        public int HurtDirMax = 4;
        [Tooltip("Blows smaller than this are not shown.")]
        public float HurtDirMinDamage = 0.5f;
    }
}
