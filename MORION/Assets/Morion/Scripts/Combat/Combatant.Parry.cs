using UnityEngine;

namespace Morion.Combat
{
    // COMBAT_PARRY: a creature whose bite she turned aside slides back (a plain knockback slide, no damage).
    public partial class Combatant
    {
        internal void ParryShove(Vector3 velocity)
        {
            if (IsDead || IsPlayer) return;
            _sliding = false;
            _knockVelocity = velocity;
        }
    }
}
