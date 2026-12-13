using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    // SKILL_WHIRLTICKS: the whirlwind no longer ends on one hit. After the main hit she keeps spinning for a few
    // quick follow-up hits around her (WhirlTicks, WhirlTickGap apart), each a share of the skill's damage that
    // tugs the creatures a little toward her, with a faint ring and sparks, so a crowd is gathered and chewed
    // instead of scattered. In the automated runs it stays off (exact-damage tests), and a test turns it on.
    // Numbers: LookProfile.WhirlTick*.
    public partial class SkillCaster
    {
        internal static bool WhirlLiveForTest;
        internal static bool WhirlTicksLive => MonsterAI.AutoRuns || WhirlLiveForTest;

        public int WhirlTicksDone { get; private set; }
        public int LastWhirlTickHits { get; private set; }

        // ---- pure rules ----
        public static int WhirlTickCount(LookProfile L, bool live) => L != null && L.WhirlTicksEnabled && live ? Mathf.Clamp(L.WhirlTicks, 0, 8) : 0;
        public static float WhirlTickDamage(LookProfile L, float skillDamage) => L == null ? 0f : Mathf.Max(0f, skillDamage) * Mathf.Clamp01(L.WhirlTickShare);
        // Knockback toward her for a creature `dist` away: none when it is already close.
        public static float WhirlPullAt(LookProfile L, float dist) => L == null || dist <= Mathf.Max(0f, L.WhirlPullNear) ? 0f : Mathf.Max(0f, L.WhirlPull);

        partial void WhirlFollowUp(SkillData s, float dmg, string pfx)
        {
            var L = UiSkin.Look;
            int n = WhirlTickCount(L, WhirlTicksLive);
            if (n <= 0 || s == null) return;
            StartCoroutine(WhirlSpins(s, dmg, pfx, n));
        }

        System.Collections.IEnumerator WhirlSpins(SkillData s, float dmg, string pfx, int n)
        {
            var L = UiSkin.Look;
            for (int i = 0; i < n; i++)
            {
                yield return new WaitForSeconds(Mathf.Max(0.02f, L.WhirlTickGap));
                if (_body == null || _body.IsDead) yield break;
                WhirlTick(transform.position, s.Radius * Mathf.Clamp(L.WhirlTickRadiusMul, 0.2f, 1.5f), WhirlTickDamage(L, dmg), pfx.Contains("CRIT"), s.EffectColor);
            }
        }

        // One follow-up spin centred on `center`. Returns the creatures it caught.
        int WhirlTick(Vector3 center, float radius, float dmg, bool crit, Color color)
        {
            var L = UiSkin.Look;
            var loop = GetComponent<GameLoop>();
            var hf = HitFeedback.Instance;
            try { CombatFx.Ring(center, color * Mathf.Max(0f, L.WhirlTickRingBright), radius); }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the hit
            int hits = 0;
            var seen = new HashSet<Combatant>();
            foreach (var col in Physics.OverlapSphere(center, Mathf.Max(0.1f, radius)))
            {
                var c = col.GetComponentInParent<Combatant>();
                if (c == null || c.IsPlayer || c.IsDead || !seen.Add(c)) continue;
                Vector3 toHer = center - c.transform.position; toHer.y = 0f;
                float pull = WhirlPullAt(L, toHer.magnitude);
                float dealt = c.TakeDamage(dmg, toHer.sqrMagnitude > 1e-4f ? toHer : Vector3.zero, pull, crit);
                loop?.SpawnDamageNumber(c.transform.position + Vector3.up * 1.6f, Mathf.RoundToInt(dealt).ToString());
                if (hf != null && L.WhirlTickSparks > 0) hf.Burst(HitFeedback.HitPoint(c), L.WhirlTickSparks, color);
                hits++;
            }
            WhirlTicksDone++; LastWhirlTickHits = hits;
            return hits;
        }

        internal int WhirlTickForTest(Vector3 center, float radius, float dmg) => WhirlTick(center, radius, dmg, false, Color.white);
    }
}
