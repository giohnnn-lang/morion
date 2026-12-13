using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_SQUISH: creatures pressed together (or against her) flatten on the side they touch, bulge out the other
    // way and lean apart, like soft jelly; when they part a spring lets them jiggle back to shape. Slimes squish fully,
    // others a little. Purely visual. Numbers: CreatureMotionProfile.Squish*.
    public partial class MonsterBounce
    {
        Vector2 _sq, _sqVel;          // signed squish in the parent's local x/z (direction away from the contact)
        bool _sqWasOn;
        Vector3 _sqPokeFrom; float _sqPoke = -1f;
        public int Squishes { get; private set; }
        public int SquishContacts { get; private set; }   // real neighbours pressing this frame (test pokes not counted)
        public Vector2 SquishNow => _sq;

        // ---- pure rules ---------------------------------------------------------------------------------------
        public static bool SquishFull(CreatureMotionProfile P, string id)
        {
            if (P == null || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(P.SquishSpecies)) return false;
            foreach (var s in P.SquishSpecies.Split(','))
                if (s.Trim() == id) return true;
            return false;
        }

        public static float SquishShare(CreatureMotionProfile P, bool full)
            => P == null || !P.SquishEnabled ? 0f : Mathf.Max(0f, P.SquishStrength) * (full ? 1f : Mathf.Clamp01(P.SquishOtherShare));

        // How hard one neighbour at `dist` presses (0 outside its reach, 1 at the same spot).
        public static float SquishOverlap(float dist, float reach) => reach <= 0f ? 0f : Mathf.Clamp01(1f - dist / reach);

        // Scale and lean for a signed local squish v (x/z, pointing away from the contact).
        public static void SquishShape(CreatureMotionProfile P, Vector2 v, out Vector3 scale, out float pitch, out float roll)
        {
            scale = Vector3.one; pitch = 0f; roll = 0f;
            float a = v.magnitude;
            if (P == null || a < 1e-5f) return;
            Vector2 u = v / a;
            float ux2 = u.x * u.x, uz2 = u.y * u.y, b = Mathf.Max(0f, P.SquishBulge);
            scale = new Vector3(1f - a * ux2 + a * b * uz2, 1f + a * Mathf.Max(0f, P.SquishRise), 1f - a * uz2 + a * b * ux2);
            pitch = u.y * a * P.SquishLeanDeg;    // top leans toward local +z when pushed that way
            roll = -u.x * a * P.SquishLeanDeg;    // positive roll tips the top toward local -x
        }

        // ---- running ------------------------------------------------------------------------------------------
        public void SquishPokeForTest(Vector3 worldFrom, float seconds) { _sqPokeFrom = worldFrom; _sqPoke = Time.time + seconds; }
        public void SquishClearForTest() { _sqPoke = -1f; }

        Vector3 SquishPush(Vector3 me, Vector3 other, float reach, ref int contacts)
        {
            Vector3 d = me - other; d.y = 0f;
            float dist = d.magnitude;
            float o = SquishOverlap(dist, reach);
            if (o <= 0f) return Vector3.zero;
            contacts++;
            return (dist > 1e-4f ? d / dist : HeadingDir()) * o;
        }

        partial void StepSquish(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            float share = SquishShare(P, SquishFull(P, _id));
            Vector3 push = Vector3.zero;
            int contacts = 0;
            if (share > 0f && _ai != null && !_ai.Heavy && _ai.SquishSolid && Visual != null && Visual.parent != null)
            {
                Vector3 me = transform.position;
                for (int i = 0; i < MonsterAI.SquishLiveCount; i++)
                {
                    var m = MonsterAI.SquishLiveAt(i);
                    if (m == null || m == _ai || !m.SquishSolid) continue;
                    if (Mathf.Abs(m.transform.position.y - me.y) > 1.5f) continue;
                    push += SquishPush(me, m.transform.position, P.SquishReach, ref contacts);
                }
                var hero = _ai.SquishTarget;
                if (hero != null && Mathf.Abs(hero.position.y - me.y) < 1.5f) push += SquishPush(me, hero.position, P.SquishHeroReach, ref contacts);
                SquishContacts = contacts;
                if (_sqPoke >= Time.time) { int ignore = 0; push += SquishPush(me, _sqPokeFrom, Mathf.Max(P.SquishReach, 0.2f), ref ignore); }
                push = Vector3.ClampMagnitude(push, 1f) * share;
            }
            else SquishContacts = 0;

            Vector2 target = Vector2.zero;
            if (push.sqrMagnitude > 1e-8f && Visual != null && Visual.parent != null)
            {
                Vector3 l = Visual.parent.InverseTransformDirection(push);
                target = new Vector2(l.x, l.z);
                float m0 = push.magnitude, m1 = target.magnitude;
                if (m1 > 1e-5f) target *= m0 / m1;   // keep the size whatever the parent's scale
            }
            float k = Mathf.Max(1f, P.SquishSpring), c = Mathf.Max(0f, P.SquishDamping);
            float h = Mathf.Min(dt, 0.05f);
            _sqVel += (k * (target - _sq) - c * _sqVel) * h;
            _sq += _sqVel * h;
            if (_sq.magnitude > 0.7f) { _sq = Vector2.ClampMagnitude(_sq, 0.7f); _sqVel = Vector2.zero; }

            bool on = target.magnitude > share * 0.3f && share > 0f;
            if (on && !_sqWasOn) Squishes++;
            _sqWasOn = on;
            if (_sq.sqrMagnitude < 1e-8f) return;
            SquishShape(P, _sq, out var s, out var pitch, out var roll);
            scale = Vector3.Scale(scale, s);
            euler.x += pitch;
            euler.z += roll;
        }
    }
}
