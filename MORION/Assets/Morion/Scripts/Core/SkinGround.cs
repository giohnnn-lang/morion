using UnityEngine;

namespace Morion.Core
{
    // A CharacterController rests its capsule skinWidth above the ground. With the capsule bottom at the root
    // (center.y = height/2) the whole character - whose model has its soles at the root - hovered 8 cm in the
    // air ("walking on air"). Lifting the capsule by the skin width relative to the root puts the root, and the
    // soles, on the ground. Applied once per controller at runtime; the scene is not changed.
    public static class SkinGround
    {
        public static bool Fit(CharacterController cc)
        {
            if (cc == null) return false;
            float sy = Mathf.Max(1e-4f, Mathf.Abs(cc.transform.lossyScale.y));
            float halfHeight = Mathf.Max(cc.height * 0.5f, cc.radius);
            var c = cc.center;
            float want = halfHeight + cc.skinWidth / sy;
            if (Mathf.Abs(c.y - want) < 1e-4f) return false;
            c.y = want;
            bool was = cc.enabled;
            cc.enabled = false;
            cc.center = c;
            cc.enabled = was;
            return true;
        }
    }
}
