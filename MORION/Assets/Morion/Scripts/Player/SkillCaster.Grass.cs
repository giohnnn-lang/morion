using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    // The grass answers the skills too: a burst around her (AoE, Nova) sends a ring through the grass and a spray
    // of clippings; the single heavy strike throws clippings where it lands. Bends and counts are the grass
    // ripple / clippings numbers in LookProfile (spin skill = GrassWaveSkillBend, GrassClipsSkill). Over a
    // pond the same moments splash the water instead (Wading.StrikeSplash).
    public partial class SkillCaster
    {
        // Ring bend (m, 0 = none) and clippings swing (-1 = skill spray, 2 = finisher spray, int.MinValue = none).
        public static void GrassFor(SkillKind kind, LookProfile L, out float ringBend, out int clipSwing)
        {
            ringBend = 0f; clipSwing = int.MinValue;
            if (L == null) return;
            switch (kind)
            {
                case SkillKind.AoE:
                case SkillKind.Nova:
                    ringBend = L.GrassWaveSkillBend; clipSwing = -1; break;
                case SkillKind.Single:
                    clipSwing = 2; break;
            }
        }

        void GrassReact(SkillKind kind, Vector3 at)
        {
            GrassFor(kind, Morion.UiSkin.Look, out float bend, out int swing);
            if (bend > 0f) GrassField.Stomp(at, bend, transform);
            if (swing != int.MinValue) GrassField.Clip(at, swing, transform);
            if (swing != int.MinValue) Wading.StrikeSplash(at, bend > 0f ? -1 : swing, transform.position.y);   // the water answers too
        }
    }
}
