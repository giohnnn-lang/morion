using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // When a creature is killed, the ones standing close to it flinch: each tips away from the kill and pops up a
    // little on the hit recoil's spring, harder the closer it stood. Game time, so the flinch plays out right after
    // the kill's hit stop. The pack's reaction makes the kill land harder. Numbers: CreatureMotionProfile.Fright.
    public partial class MonsterBounce
    {
        public int Frights { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootFright()
        {
            Combatant.AnyDamaged -= FrightOnKill;
            Combatant.AnyDamaged += FrightOnKill;
        }

        // 1 at the kill, falling to 0 at the range.
        public static float FrightShare(float dist, float range)
            => range > 0.01f ? Mathf.Clamp01(1f - dist / range) : 0f;

        static void FrightOnKill(Combatant victim, float dmg, bool crit, bool killed)
        {
            if (!killed || victim == null || victim.IsPlayer) return;
            Vector3 at = victim.transform.position;
            foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsSortMode.None))
                if (b != null && b.isActiveAndEnabled && b.gameObject != victim.gameObject) b.FrightAt(at);
        }

        // Flinch from a kill at `at` (world). Returns the share it flinched with (0 = too far, dead or off).
        public float FrightAt(Vector3 at)
        {
            var P = Profile;
            if (P == null || !P.FrightEnabled || !P.RecoilEnabled || (_body != null && _body.IsDead)) return 0f;
            Vector3 away = transform.position - at; away.y = 0f;
            float share = FrightShare(away.magnitude, P.FrightRange);
            if (share <= 0f) return 0f;
            if (away.sqrMagnitude < 1e-6f) away = -HeadingDir();
            Vector3 l = transform.InverseTransformDirection(away.normalized);   // Visual's parent frame
            float k = KickForPeak(P.FrightDeg * share, P.RecoilHz, P.RecoilDamping);
            _recPitch.Kick(l.z * k);    // same frame as the hit recoil: tip the top along `away`
            _recRoll.Kick(-l.x * k);
            _recHop.Kick(KickForPeak(P.FrightHop * share, P.RecoilHz, P.RecoilDamping));
            Frights++;
            return share;
        }
    }
}
