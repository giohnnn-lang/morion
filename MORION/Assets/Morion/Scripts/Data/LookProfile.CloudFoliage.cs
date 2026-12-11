using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Cloud shade on trees and bushes (Morion/WindLit foliage)")]
        [Tooltip("How much of the drifting cloud shade trees and bushes take (1 = the same as the ground; a little less reads better on tall shapes).")]
        [Range(0f, 1f)] public float CloudFoliageShare = 0.8f;
    }
}
