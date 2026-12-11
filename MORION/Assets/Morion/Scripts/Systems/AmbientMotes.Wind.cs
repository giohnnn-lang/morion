using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Falling leaves ride the shared wind (WindDirector): in a gust they leave the tree faster and sideways and
    // tumble harder; when it settles they drop almost straight down. LeafWindFollow sets how much of the wind's
    // rise and fall they take (0 = the old fixed drift).
    public partial class AmbientMotes
    {
        public float LastLeafWind { get; private set; }
        public float LastLeafSway { get; private set; }

        public static float LeafWindFor(LookProfile D, float wind) => D.LeafWind * Mathf.Lerp(1f, Mathf.Max(0f, wind), Mathf.Clamp01(D.LeafWindFollow));
        public static float LeafSwayFor(LookProfile D, float wind) => D.LeafSway * Mathf.Lerp(1f, Mathf.Max(0f, wind), Mathf.Clamp01(D.LeafSwayFollow));

        float ApplyLeafWind(LookProfile D)
        {
            float w = WindDirector.Current;
            LastLeafWind = LeafWindFor(D, w);
            float sway = LeafSwayFor(D, w);
            if (_leaves != null && Mathf.Abs(sway - LastLeafSway) > 0.005f)
            {
                var noise = _leaves.noise; noise.strength = sway;
            }
            LastLeafSway = sway;
            return LastLeafWind;
        }
    }
}
