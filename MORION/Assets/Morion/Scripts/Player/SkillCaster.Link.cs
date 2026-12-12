using UnityEngine;
using Morion.Data;

namespace Morion
{
    // Skill links: a different skill cast within SkillLinkWindow seconds of the last links to it. Each link adds
    // SkillLinkStep to that skill's damage (up to SkillLinkMax links); the same skill twice, or a longer pause,
    // starts over. When a linked skill lands, SkillLinkFx opens two rings in the two skills' colours around her and
    // "연계 xN" shows over her head. Numbers: HitFeelData.SkillLink.
    public partial class SkillCaster
    {
        float _linkLast = -99f;
        string _linkLastId;
        Color _linkLastColor = Color.white;
        int _linkPendingCount;
        Color _linkPendingFrom;
        string _linkPendingId;

        public int Links { get; private set; }       // the current link count (0 = not linked)
        public int LinksShown { get; private set; }  // linked casts that landed

        // ---- pure rules ---------------------------------------------------------------------------------------
        public static int LinkNext(int previous, float sinceLast, bool sameSkill, float window, int max)
        {
            if (sameSkill || sinceLast < 0f || sinceLast > Mathf.Max(0f, window)) return 0;
            return Mathf.Min(Mathf.Max(0, previous) + 1, Mathf.Max(0, max));
        }

        public static float LinkMul(int links, float step) => 1f + Mathf.Max(0f, step) * Mathf.Max(0, links);

        static HitFeelData LinkFeel => Combat.HitFeedback.Instance != null ? Combat.HitFeedback.Instance.Data : null;

        // From TryCast, once the damage is known: link it to the last cast and scale the damage.
        partial void LinkCast(SkillData s, ref float dmg)
        {
            var D = LinkFeel;
            if (s == null) return;
            if (D == null || !D.SkillLinkEnabled) { Links = 0; _linkLast = Time.time; _linkLastId = s.Id; _linkLastColor = s.EffectColor; return; }
            Links = LinkNext(Links, Time.time - _linkLast, s.Id == _linkLastId, D.SkillLinkWindow, D.SkillLinkMax);
            dmg *= LinkMul(Links, D.SkillLinkStep);
            _linkPendingCount = Links; _linkPendingFrom = _linkLastColor; _linkPendingId = Links > 0 ? s.Id : null;
            _linkLast = Time.time; _linkLastId = s.Id; _linkLastColor = s.EffectColor;
        }

        // From ExecuteSkill, as the skill lands.
        partial void OnSkillLinked(SkillData s)
        {
            if (s == null || _linkPendingId == null || _linkPendingId != s.Id || _linkPendingCount <= 0) return;
            int n = _linkPendingCount;
            _linkPendingId = null; _linkPendingCount = 0;
            var D = LinkFeel;
            if (D == null) return;
            try
            {
                if (Combat.SkillLinkFx.Spawn(transform, _linkPendingFrom, s.EffectColor, n) != null) LinksShown++;
                if (!string.IsNullOrEmpty(D.SkillLinkText))
                    Combat.DamageNumber.Show(transform.position + Vector3.up * (D.SkillLinkHeight + 1.4f), $"{D.SkillLinkText} x{n + 1}",
                                             Combat.DamageNumber.NumberKind.Crit);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop a skill
        }

        internal float LinkCastForTest(SkillData s, float dmg) { LinkCast(s, ref dmg); return dmg; }
        internal void LinkLandForTest(SkillData s) => OnSkillLinked(s);
        internal void ClearLinkForTest() { Links = 0; _linkLast = -99f; _linkLastId = null; _linkPendingId = null; _linkPendingCount = 0; }
    }
}
