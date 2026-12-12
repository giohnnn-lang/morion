using UnityEngine;

namespace Morion.Player
{
    // Slowed: something (a mushroom's spore cloud, MonsterAI.SporeCloud) can make her walk and run slower for a
    // while. The slowest share given wins until it runs out; her dodge is never slowed, so rolling out still works.
    public partial class PlayerController
    {
        float _slowShare = 1f, _slowUntil = -1f;
        public float SlowNow => Time.time < _slowUntil ? _slowShare : 1f;
        public bool Slowed => SlowNow < 0.999f;

        // Slow her to `share` of her speed for `seconds` from now (a stronger slow replaces a weaker one).
        public void SlowFor(float share, float seconds)
        {
            share = Mathf.Clamp(share, 0.05f, 1f);
            if (seconds <= 0f || share >= 1f) return;
            if (Time.time >= _slowUntil || share <= _slowShare) _slowShare = share;
            _slowUntil = Mathf.Max(_slowUntil, Time.time + seconds);
        }

        internal void ClearSlowForTest() { _slowShare = 1f; _slowUntil = -1f; }
    }
}
