using UnityEngine;

namespace Morion
{
    // UI_MPSHORT (signal): a skill turned down for want of mana says so, with how much she had and how much it needed,
    // so the status card can show the gap. Listeners that throw are logged, never stop the cast check.
    public partial class SkillCaster
    {
        public static event System.Action<SkillCaster, float, float> ManaShort;
        public static int ManaShortsRaised { get; private set; }

        void RaiseManaShort(float have, float need)
        {
            ManaShortsRaised++;
            var h = ManaShort;
            if (h == null) return;
            foreach (System.Action<SkillCaster, float, float> f in h.GetInvocationList())
            {
                try { f(this, have, need); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }
    }
}
