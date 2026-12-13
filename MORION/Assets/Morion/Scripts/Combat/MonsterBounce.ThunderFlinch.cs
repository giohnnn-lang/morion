using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // A near thunderclap (LookDirector.Thunder's rumble) makes creatures near the heroine jump and tip back to look
    // up at the sky, on the hit recoil's spring, harder the nearer the strike. A far rumble passes them by.
    // Numbers: CreatureMotionProfile.ThunderFlinch.
    public partial class MonsterBounce
    {
        public int ThunderFlinches { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootThunderFlinch()
        {
            LookDirector.Rumbled -= FlinchOnRumble;
            LookDirector.Rumbled += FlinchOnRumble;
        }

        // 0 below the profile's nearness, rising to 1 at the nearest strike.
        public static float ThunderFlinchShare(float nearness, float minNear)
        {
            nearness = Mathf.Clamp01(nearness);
            if (nearness < minNear) return 0f;
            return minNear >= 1f ? 1f : Mathf.Clamp01((nearness - minNear) / (1f - minNear));
        }

        static void FlinchOnRumble(float nearness)
        {
            var hero = GameObject.FindWithTag("Player");
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
            {
                if (b == null || !b.isActiveAndEnabled || b.Profile == null) continue;
                if (hero != null && (b.transform.position - hero.transform.position).sqrMagnitude > b.Profile.ThunderFlinchRange * b.Profile.ThunderFlinchRange) continue;
                b.ThunderFlinch(nearness);
            }
        }

        // Flinch at a clap of the given nearness. Returns the share it flinched with (0 = too far, dead or off).
        public float ThunderFlinch(float nearness)
        {
            var P = Profile;
            if (P == null || !P.ThunderFlinchEnabled || !P.RecoilEnabled || (_body != null && _body.IsDead)) return 0f;
            float share = ThunderFlinchShare(nearness, P.ThunderFlinchMinNear);
            if (share <= 0f) return 0f;
            _recPitch.Kick(-KickForPeak(P.ThunderFlinchDeg * share, P.RecoilHz, P.RecoilDamping));   // top back: looks up
            _recHop.Kick(KickForPeak(P.ThunderFlinchHop * share, P.RecoilHz, P.RecoilDamping));
            ThunderFlinches++;
            return share;
        }
    }
}
