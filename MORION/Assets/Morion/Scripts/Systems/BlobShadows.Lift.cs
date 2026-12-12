using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // A creature's hop, pounce arc and recoil hop move its body (MonsterBounce.Visual), not its root, so the blob
    // shadow used to stay put and dark while the slime sailed half a metre up. Here the body's offset from its root
    // counts: lifted, the shadow fades and widens like a jump; reaching forward, the shadow goes along under it.
    // Numbers: LookProfile.BlobLift.
    public partial class BlobShadows
    {
        // Shadow centre and extra height for a body offset from its root.
        public static void LiftedShadow(Vector3 root, Vector3 body, float liftShare, float xzShare, out Vector3 centre, out float lift)
        {
            Vector3 off = body - root;
            lift = Mathf.Max(0f, off.y) * Mathf.Max(0f, liftShare);
            centre = root + new Vector3(off.x, 0f, off.z) * Mathf.Clamp01(xzShare);
        }

        partial void VisualLift(Blob b, LookProfile D, ref Vector3 p, ref float h)
        {
            if (!D.BlobFollowVisual || b.Bounce == null || b.Bounce.Visual == null) return;
            LiftedShadow(p, b.Bounce.Visual.position, D.BlobLiftShare, D.BlobFollowXZShare, out Vector3 centre, out float lift);
            p = centre;
            h += lift;
        }
    }
}
