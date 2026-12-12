using UnityEngine;

namespace Morion.Combat
{
    // Starts the struck monster's hit-stop shudder (HitPunch.Shudder) for as long as the hit stop lasts.
    // Tunables: HitFeelData.Shudder*.
    public partial class HitFeedback
    {
        public static float ShudderSecondsFor(float stop, float min, float max)
            => Mathf.Clamp(stop, Mathf.Max(0f, min), Mathf.Max(min, max));

        public void ShudderVictim(Combatant c, float stop, bool crit)
        {
            if (c == null || c.IsPlayer || Data == null || !Data.ShudderEnabled) return;
            Vector3 dir = c.LastHitDirection;
            if (dir.sqrMagnitude < 1e-4f)
            {
                var cam = UnityEngine.Camera.main;
                dir = cam != null ? cam.transform.right : c.transform.right;   // no direction: shake across the screen
            }
            var p = c.GetComponent<HitPunch>();
            if (p == null) p = c.gameObject.AddComponent<HitPunch>();
            p.Shudder(dir, ShudderSecondsFor(stop, Data.ShudderMinSeconds, Data.ShudderMaxSeconds),
                Data.ShudderAmp * (crit ? Mathf.Max(1f, Data.ShudderCritMul) : 1f), Data.ShudderHz);
        }
    }
}
