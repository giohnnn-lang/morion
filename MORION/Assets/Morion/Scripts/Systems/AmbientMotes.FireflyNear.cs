using UnityEngine;

namespace Morion.Systems
{
    // Where the fireflies are, for whatever wants to react to one (Combat.MonsterBounce.FireflyChase): the nearest
    // live firefly to a point, read from the particle system at most once a frame. Read only; the fireflies are not
    // changed.
    public partial class AmbientMotes
    {
        ParticleSystem.Particle[] _ffBuf;
        int _ffCount, _ffFrame = -1;
        [System.NonSerialized] public Vector3? FireflyForTest;   // self-tests: pretend the only firefly is here

        public bool NearestFirefly(Vector3 near, float radius, out Vector3 pos)
        {
            pos = default;
            if (FireflyForTest.HasValue)
            {
                pos = FireflyForTest.Value;
                return (pos - near).sqrMagnitude <= radius * radius;
            }
            if (_fireflies == null) return false;
            if (_ffFrame != Time.frameCount)
            {
                _ffFrame = Time.frameCount;
                int max = _fireflies.main.maxParticles;
                if (_ffBuf == null || _ffBuf.Length < max) _ffBuf = new ParticleSystem.Particle[max];
                _ffCount = _fireflies.GetParticles(_ffBuf);
            }
            float best = radius * radius; bool found = false;
            for (int i = 0; i < _ffCount; i++)
            {
                Vector3 p = _ffBuf[i].position;
                float d = (p - near).sqrMagnitude;
                if (d <= best) { best = d; pos = p; found = true; }
            }
            return found;
        }
    }
}
