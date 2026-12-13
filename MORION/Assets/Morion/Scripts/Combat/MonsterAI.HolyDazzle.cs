using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_HOLYDAZZLE: when her holy light (the heal skill's pillar, Combat.LightPillar) comes down, light creatures
    // close by are dazzled: each turns its face away from her, rears back and squashes with a small blinking shake,
    // and stands there a moment; afterwards it moves slowly for a little while. A creature mid-attack is not
    // stopped, nor the heavy ones. It turns her heal into a short breather. Numbers: CreatureMotionProfile.HolyDazzle*.
    public partial class MonsterAI
    {
        float _hdStart = -1f;
        Vector3 _hdFrom;
        public int Dazzles { get; private set; }
        public bool Dazzled => _hdStart >= 0f && (_body == null || !_body.IsDead);

        public static bool DazzleDue(bool enabled, bool alive, bool attacking, bool heavy, float dist, float radius)
            => enabled && alive && !attacking && !heavy && dist <= Mathf.Max(0f, radius);

        // Pose at k = 0..1: a quick rear back, held, easing out at the end; a blinking shake on top.
        public static void DazzlePose(CreatureMotionProfile M, float k, float now, out Vector3 scale, out float tilt)
        {
            k = Mathf.Clamp01(k);
            float j = k < 0.15f ? Mathf.Sin(k / 0.15f * Mathf.PI * 0.5f) : (k > 0.75f ? Mathf.Cos((k - 0.75f) / 0.25f * Mathf.PI * 0.5f) : 1f);
            j = Mathf.Max(0f, j);
            float sq = Mathf.Clamp(M.HolyDazzleSquash, 0f, 0.4f) * j;
            scale = new Vector3(1f + sq * 0.5f, 1f - sq, 1f + sq * 0.5f);
            tilt = -M.HolyDazzleTiltDeg * j + Mathf.Sin(now * Mathf.Max(0f, M.HolyDazzleShakeHz) * Mathf.PI * 2f) * M.HolyDazzleShakeDeg * j;
        }

        // From SkillCaster.Impact (heal): dazzle the creatures close to `at`; how many.
        public static int DazzleAround(Vector3 at)
        {
            int n = 0;
            foreach (var ai in FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai == null || ai.Vanished || !ai.isActiveAndEnabled || ai.Motion == null) continue;
                var M = ai.Motion;
                var c = ai.GetComponent<Combatant>();
                Vector3 d = ai.transform.position - at; d.y = 0f;
                if (!DazzleDue(M.HolyDazzleEnabled, c == null || !c.IsDead, ai.Attacking, ai.Heavy || ai.FreezeBusy, d.magnitude, M.HolyDazzleRadius)) continue;
                ai.StartDazzle(at);
                n++;
            }
            return n;
        }

        void StartDazzle(Vector3 from)
        {
            var M = Motion;
            _hdStart = Time.time; _hdFrom = from;
            Dazzles++;
            if (Feinting) EndFeint(false);
            if (Flanking) EndFlank(false);
            if (SporeNow != SporePhase.None) EndSporePuff();
            float slow = Mathf.Clamp(M.HolyDazzleSlow, 0.1f, 1f);
            if (slow < 1f)
            {
                SlowFactor = Mathf.Min(Time.time < SlowUntil ? SlowFactor : 1f, slow);
                SlowUntil = Mathf.Max(SlowUntil, Time.time + Mathf.Max(0f, M.HolyDazzleSeconds) + Mathf.Max(0f, M.HolyDazzleSlowSeconds));
            }
        }

        bool StepDazzle()
        {
            if (_hdStart < 0f) return false;
            var M = Motion;
            float len = Mathf.Max(0.05f, M.HolyDazzleSeconds);
            float t = Time.time - _hdStart;
            if (!M.HolyDazzleEnabled || t >= len || Heavy) { _hdStart = -1f; ResetPose(); return false; }
            Vector3 away = transform.position - _hdFrom; away.y = 0f;
            if (away.sqrMagnitude > 0.01f) Face(away);   // face turned from the light
            DazzlePose(M, t / len, Time.time, out var s, out var tl);
            SetPose(25, Vector3.zero, s, tl);
            _moveVel = Vector3.zero;
            return true;
        }

        internal void DazzleForTest(Vector3 from) { if (Motion != null) StartDazzle(from); }
        internal void DazzleClearForTest() { _hdStart = -1f; }
    }
}
