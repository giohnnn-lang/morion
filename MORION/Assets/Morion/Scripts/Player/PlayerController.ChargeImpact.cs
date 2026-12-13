using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // COMBAT_CHARGEIMPACT: the charged slash (PlayerController.ChargeSlash) lands with more than a ring: a crescent
    // of its gold light flies forward from the blade (SlashWave), and the ground where it lands splits in short
    // glowing cracks (GroundCrack, smaller than the boss's slam), so the blow reads at a glance. No cracks on water.
    // Numbers: HeroineMotionProfile.ChargeImpact.
    public partial class PlayerController
    {
        public int ChargeWaves { get; private set; }
        public int ChargeCracks { get; private set; }
        public int ChargeCracksRefused { get; private set; }

        // Rule: the crack's reach for the slash's radius.
        public static float ChargeCrackRadius(float slashRadius, float share) => Mathf.Max(0f, slashRadius) * Mathf.Max(0f, share);

        partial void ChargeImpactFx(Vector3 ground)
        {
            var P = MP;
            if (P.ChargeWaveEnabled && SlashWave.Spawn(transform.position, transform.forward, P.ChargeColor) != null) ChargeWaves++;
            float r = ChargeCrackRadius(P.ChargeRadius, P.ChargeCrackShare);
            if (r > 0.05f)
            {
                if (GroundCrack.Spawn(ground + Vector3.up * 0.5f, r, P.ChargeCrackSeam) != null) ChargeCracks++;
                else ChargeCracksRefused++;
            }
        }
    }
}
