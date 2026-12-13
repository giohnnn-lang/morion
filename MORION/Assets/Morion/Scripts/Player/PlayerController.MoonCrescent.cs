using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // COMBAT_MOONCRESCENT: once it is dark enough (MoonCrescentFrom), the finisher (3rd swing) of a moon blade sends a
    // pale crescent of moonlight flying ahead of her (Combat.SlashWave in the moon colour). Every foe along its path
    // (MoonCrescentLength ahead, MoonCrescentWidth wide) that the finisher itself did not reach takes a share of the
    // finisher's blow, with a few silver sparks. The crescent's look always plays; its blows are gameplay, so they are
    // off in automated runs unless a test turns them on. Numbers: HeroineMotionProfile.MoonCrescent*.
    public partial class PlayerController
    {
        internal static bool CrescentLiveForTest;
        internal static bool CrescentLive => MonsterAI.AutoRuns || CrescentLiveForTest;
        public int MoonCrescents { get; private set; }
        public int MoonCrescentHits { get; private set; }
        readonly Collider[] _crescentOverlap = new Collider[32];

        // Rule: does the finisher send a crescent?
        public static bool CrescentDue(bool enabled, float moonShare, float from) => enabled && moonShare > 0f && moonShare >= Mathf.Clamp01(from);

        // Rule: is a point at `rel` (her frame: x right, z ahead) on the path?
        public static bool OnCrescentPath(Vector3 rel, float length, float width)
            => rel.z >= 0f && rel.z <= Mathf.Max(0f, length) && Mathf.Abs(rel.x) <= Mathf.Max(0f, width) * 0.5f;

        partial void MoonCrescent(Vector3 strikeAt, float strikeRadius, float raw, bool crit)
        {
            var P = MP;
            float moon = WeaponSlash.MoonShare(Morion.UiSkin.Look, WeaponSlash.WeaponOf(transform), WeaponSlash.NightNow);
            if (!CrescentDue(P.MoonCrescentEnabled, moon, P.MoonCrescentFrom)) return;
            CrescentFrom(transform.position, transform.forward, strikeAt, strikeRadius, raw * Mathf.Max(0f, P.MoonCrescentShare), crit);
        }

        // Send a crescent from `feet` along `forward`; returns the foes it struck (0 when not live).
        internal int CrescentFrom(Vector3 feet, Vector3 forward, Vector3 strikeAt, float strikeRadius, float blow, bool crit)
        {
            var P = MP;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
            MoonCrescents++;
            try { SlashWave.Spawn(feet, forward, P.MoonCrescentColor); }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the swing
            if (!CrescentLive || blow <= 0f) return 0;
            float len = Mathf.Max(0f, P.MoonCrescentLength), half = Mathf.Max(0f, P.MoonCrescentWidth) * 0.5f;
            var rot = Quaternion.LookRotation(forward);
            Vector3 mid = feet + forward * (len * 0.5f) + Vector3.up * 0.8f;
            int n = Physics.OverlapBoxNonAlloc(mid, new Vector3(half + 0.4f, 1.2f, len * 0.5f + 0.4f), _crescentOverlap, rot, ~0, QueryTriggerInteraction.Collide);
            var hf = HitFeedback.Instance;
            var done = new System.Collections.Generic.HashSet<Combatant>();
            int struck = 0;
            for (int i = 0; i < n; i++)
            {
                var c = _crescentOverlap[i] != null ? _crescentOverlap[i].GetComponentInParent<Combatant>() : null;
                if (c == null || c.IsPlayer || c.IsDead || !done.Add(c)) continue;
                Vector3 rel = Quaternion.Inverse(rot) * (c.transform.position - feet);
                if (!OnCrescentPath(rel, len, half * 2f)) continue;
                Vector3 toStrike = c.transform.position - strikeAt; toStrike.y = 0f;
                if (toStrike.magnitude <= strikeRadius) continue;   // the finisher itself reached it
                float dealt = c.TakeDamage(blow, forward, P.MoonCrescentKnock, crit);
                DamageNumber.Spawn(c.transform.position + Vector3.up * 1.6f, (crit ? "CRIT " : "") + Mathf.RoundToInt(dealt));
                if (hf != null && P.MoonCrescentSparks > 0) hf.Burst(c.transform.position + Vector3.up * 0.8f, P.MoonCrescentSparks, P.MoonCrescentColor);
                struck++;
                MoonCrescentHits++;
            }
            return struck;
        }

        internal void MoonCrescentForTest(Vector3 strikeAt, float strikeRadius, float raw, bool crit) => MoonCrescent(strikeAt, strikeRadius, raw, crit);
        internal float CrescentLengthForTest => MP.MoonCrescentLength;
        internal float CrescentWidthForTest => MP.MoonCrescentWidth;
        internal float CrescentFromForTest => MP.MoonCrescentFrom;
        internal bool CrescentEnabledForTest => MP.MoonCrescentEnabled;
    }
}
