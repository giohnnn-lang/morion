namespace Morion.Systems
{
    // A species beaten for the first time (its kill count going from 0 to 1 in RecordKill): the codex gains an
    // entry. Raised for every GameState; listeners pick the heroine's own (UI CodexNew).
    public partial class GameState
    {
        public static event System.Action<GameState, string> FirstKill;
        public static int FirstKillsRaised { get; private set; }

        void RaiseFirstKill(string monsterId)
        {
            FirstKillsRaised++;
            try { FirstKill?.Invoke(this, monsterId); }
            catch (System.Exception e) { UnityEngine.Debug.LogException(e); }
        }
    }
}
