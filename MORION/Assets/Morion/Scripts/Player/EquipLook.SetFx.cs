using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // A gear set bonus switching on is shown on her: a ring in the set's colour at her feet, a circle of
    // sparkles around her waist and a short banner ("숲의 방랑자 세트 완성!"). Losing a bonus is quiet, and the
    // first look after loading never plays. Tunables: LookProfile.SetFx*, sets in GearSetProfile.
    public partial class EquipLook
    {
        readonly Dictionary<string, int> _setTier = new();
        bool _setsSeen;
        public int SetFxShown { get; private set; }
        public string LastSetFxId { get; private set; }
        public int LastSetFxTier { get; private set; }
        public string LastSetFxText { get; private set; }

        // Pure rule: should a change from tier `was` to `now` play the set effect?
        public static bool SetFxDue(bool seen, int was, int now) => seen && now > was;

        partial void NoteSets(GameState st, LookProfile L)
        {
            var p = GearSets.Profile;
            if (p == null || p.Sets == null) return;
            var worn = GearSets.WornIds(st);
            foreach (var s in p.Sets)
            {
                if (s == null || string.IsNullOrEmpty(s.Id)) continue;
                int now = p.SetsEnabled ? GearSets.TierOf(s, GearSets.Worn(s, worn)) : 0;
                _setTier.TryGetValue(s.Id, out var was);
                _setTier[s.Id] = now;
                if (SetFxDue(_setsSeen, was, now) && L.EquipLookEnabled && L.SetFxEnabled) PlaySetFx(s, now, L);
            }
            _setsSeen = true;
        }

        void PlaySetFx(GearSet s, int tier, LookProfile L)
        {
            SetFxShown++;
            LastSetFxId = s.Id; LastSetFxTier = tier;
            var c = s.Color; c.a = 1f;
            Morion.Combat.CombatFx.Ring(transform.position + Vector3.up * 0.05f, c, L.SetFxRingSize);
            int n = Mathf.Max(0, L.SetFxSparkles);
            Vector3 mid = transform.position + Vector3.up * _height * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / Mathf.Max(1, n);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                AddMote(mid + dir * _height * 0.3f, Color.Lerp(c, Color.white, 0.35f), false, null, 0.7f + 0.2f * (i % 3) / 2f, dir * 0.5f + Vector3.up * 0.6f);
            }
            string fmt = tier >= 2 ? L.SetFxTextFull : L.SetFxTextTwo;
            if (string.IsNullOrEmpty(fmt)) { LastSetFxText = ""; return; }
            string text;
            try { text = string.Format(fmt, s.DisplayName ?? s.Id); } catch (System.FormatException) { text = s.DisplayName ?? s.Id; }
            LastSetFxText = text;
            Morion.Combat.DamageNumber.Show(transform.position + Vector3.up * _height * L.SetFxTextHeight, text, Morion.Combat.DamageNumber.NumberKind.Gold)?.Tint(c, L.SetFxTextSize);
        }
    }
}
