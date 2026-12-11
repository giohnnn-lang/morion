using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Camera
{
    // Fight framing and eased zoom.
    // - When creatures are close, the camera's aim slides part of the way toward the nearest one, so the heroine
    //   and what she is fighting share the frame instead of the foe sitting at the screen edge; with more than one
    //   creature near, it also eases a little further out. Both ease in and out (no cut), and a creature that
    //   dies or walks off lets the frame settle back on her.
    // - The mouse wheel sets a target distance and the camera eases to it, instead of jumping per wheel step.
    // Tunables: LookProfile.CamFight*, CamZoom*. Distance stays the public target (tests and framing set it).
    public partial class QuarterViewCamera
    {
        float _distNow = -1f, _distVel, _fightOutNow, _fightOutVel, _fightScan;
        Vector3 _fightOff, _fightVel;
        readonly List<Morion.Combat.Combatant> _foes = new List<Morion.Combat.Combatant>();

        public Vector3 FightOffset => _fightOff;
        public float FightZoomOut => _fightOutNow;
        public float DistanceNow => _distNow < 0f ? Distance : _distNow;
        public int FoesNear { get; private set; }

        // Where the aim wants to be, relative to the heroine, for the nearest creature at 'toFoe' (flat vector).
        public static Vector3 FightAim(LookProfile L, Vector3 toFoe)
        {
            toFoe.y = 0f;
            float d = toFoe.magnitude;
            if (!L.CamFightEnabled || d < 1e-3f || d > L.CamFightRange) return Vector3.zero;
            // full share up close, fading to nothing at the edge of the range
            float w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(L.CamFightRange * 0.6f, L.CamFightRange, d));
            return Vector3.ClampMagnitude(toFoe * L.CamFightShare, L.CamFightMaxShift) * w;
        }

        // Extra distance for 'near' creatures in range (the first one adds nothing).
        public static float FightZoom(LookProfile L, int near)
        {
            if (!L.CamFightEnabled || near <= 1) return 0f;
            return Mathf.Min(L.CamFightZoomMax, (near - 1) * L.CamFightZoomPerFoe);
        }

        Vector3 StepCombatFrame()
        {
            var L = CurrentLook();
            float dt = Time.unscaledDeltaTime;
            _fightScan -= dt;
            if (_fightScan <= 0f)
            {
                _fightScan = 0.25f;
                _foes.Clear();
                foreach (var c in FindObjectsByType<Morion.Combat.Combatant>(FindObjectsSortMode.None))
                    if (!c.IsPlayer && c.GetComponent<Morion.Combat.MonsterAI>() != null) _foes.Add(c);
            }
            Vector3 want = Vector3.zero;
            int near = 0;
            if (Target != null && L.CamFightEnabled)
            {
                float best = float.MaxValue;
                Vector3 bestTo = Vector3.zero;
                Vector3 hp = Target.position;
                foreach (var c in _foes)
                {
                    if (c == null || c.IsDead || !c.gameObject.activeInHierarchy) continue;
                    Vector3 to = c.transform.position - hp; to.y = 0f;
                    float d = to.magnitude;
                    if (d > L.CamFightRange) continue;
                    near++;
                    if (d < best) { best = d; bestTo = to; }
                }
                if (near > 0) want = FightAim(L, bestTo);
            }
            FoesNear = near;
            float st = Mathf.Max(0.05f, L.CamFightSmoothTime);
            _fightOff = Vector3.SmoothDamp(_fightOff, want, ref _fightVel, st, Mathf.Infinity, Mathf.Max(1e-4f, dt));
            _fightOutNow = Mathf.SmoothDamp(_fightOutNow, FightZoom(L, near), ref _fightOutVel, st * 1.5f, Mathf.Infinity, Mathf.Max(1e-4f, dt));
            return _fightOff;
        }

        float StepZoom()
        {
            var L = CurrentLook();
            float target = Distance + _fightOutNow;
            if (_distNow < 0f || !L.CamZoomEase) { _distNow = target; _distVel = 0f; return _distNow; }
            _distNow = Mathf.SmoothDamp(_distNow, target, ref _distVel, Mathf.Max(0.02f, L.CamZoomSmoothTime), Mathf.Infinity, Mathf.Max(1e-4f, Time.unscaledDeltaTime));
            return _distNow;
        }

        void SnapCombatFrame()
        {
            _fightOff = _fightVel = Vector3.zero;
            _fightOutNow = _fightOutVel = 0f;
            _distNow = Distance; _distVel = 0f;
        }
    }
}
