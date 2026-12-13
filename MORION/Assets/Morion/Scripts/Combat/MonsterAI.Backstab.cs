using UnityEngine;

namespace Morion.Combat
{
    public partial class MonsterAI
    {
        // The way it faces over the ground (the root's rotation with the mesh's own correction taken back out).
        internal Vector3 FacingDir()
        {
            Quaternion r = transform.rotation * Quaternion.Inverse(ModelRotation);
            Vector3 f = r * Vector3.forward; f.y = 0f;
            return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
        }
    }
}
