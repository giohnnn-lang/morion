using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Skill hotbar: slots press in when cast, pop and glow when a cooldown ends, shake when a cast is refused")]
        public bool HotbarJuice = true;
        [Tooltip("Scale a slot dips to when its skill is cast, and the scale it pops to when its cooldown ends.")]
        public float HotbarPress = 0.84f;
        public float HotbarReadyPop = 1.2f;
        [Tooltip("Spring stiffness and damping that bring the slot back to size.")]
        public float HotbarSpring = 260f;
        public float HotbarDamping = 16f;
        [Tooltip("Glow over a slot whose cooldown just ended, and how long it lasts (s).")]
        public Color HotbarReadyGlow = new Color(1f, 0.92f, 0.62f, 0.85f);
        public float HotbarReadyTime = 0.4f;
        [Tooltip("Sideways shake (px) and time (s) when a cast is refused (cooldown, mana, locked).")]
        public float HotbarDenyShake = 6f;
        public float HotbarDenyTime = 0.25f;
    }
}
