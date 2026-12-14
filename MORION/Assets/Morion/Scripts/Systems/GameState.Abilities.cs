using System;
using System.Collections.Generic;
using Morion.Core;

namespace Morion.Systems
{
    public enum MovementAbility
    {
        WallRun = 0,
        DoubleJump = 1,
        Dash = 2
    }

    public enum ActiveElement
    {
        Fire = 0,
        Ice = 1,
        Lightning = 2
    }

    // R1 progression state: learned movement abilities, active elemental spell, crystals & keys.
    public partial class GameState
    {
        public readonly HashSet<MovementAbility> UnlockedAbilities = new();
        public ActiveElement Element = ActiveElement.Fire;
        public int Crystals;
        public int Keys;

        public event Action<MovementAbility> AbilityLearned;
        public event Action<ActiveElement> ElementChanged;

        public bool HasAbility(MovementAbility ability) => UnlockedAbilities.Contains(ability);

        public bool LearnAbility(MovementAbility ability)
        {
            if (!UnlockedAbilities.Add(ability)) return false;
            AbilityLearned?.Invoke(ability);
            return true;
        }

        public List<MovementAbility> UnlearnedAbilities()
        {
            var list = new List<MovementAbility>(3);
            foreach (MovementAbility a in Enum.GetValues(typeof(MovementAbility)))
                if (!UnlockedAbilities.Contains(a)) list.Add(a);
            return list;
        }

        public void SetElement(ActiveElement next)
        {
            if (Element == next) return;
            Element = next;
            ElementChanged?.Invoke(next);
        }

        public void CycleElement()
        {
            SetElement((ActiveElement)(((int)Element + 1) % 3));
        }

        public string[] ExportAbilityIds()
        {
            if (UnlockedAbilities.Count == 0) return Array.Empty<string>();
            var arr = new string[UnlockedAbilities.Count];
            int i = 0;
            foreach (var a in UnlockedAbilities) arr[i++] = a.ToString();
            return arr;
        }

        public void ImportAbilityState(SaveData save)
        {
            UnlockedAbilities.Clear();
            Crystals = save != null && save.Crystals > 0 ? save.Crystals : 0;
            Keys = save != null && save.Keys > 0 ? save.Keys : 0;
            if (save != null && save.ActiveElement >= 0 && save.ActiveElement <= 2)
                Element = (ActiveElement)save.ActiveElement;
            if (save?.UnlockedAbilities == null) return;
            foreach (var raw in save.UnlockedAbilities)
                if (Enum.TryParse(raw, out MovementAbility parsed)) UnlockedAbilities.Add(parsed);
        }
    }
}
