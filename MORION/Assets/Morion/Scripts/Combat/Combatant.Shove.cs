using UnityEngine;

namespace Morion.Combat
{
    // A fresh knockback slide with no damage (it can bump what it runs into), for effects that throw a creature.
    public partial class Combatant
    {
        internal void Shove(Vector3 velocity)
        {
            if (IsDead) return;
            velocity.y = 0f;
            _sliding = false;
            _knockVelocity = velocity;
        }
    }
}
