namespace Morion.Combat
{
    // COMBAT_AIRJUGGLE: a blow on a creature that is up in the air from a launch lands harder and lifts it again
    // (MonsterAI.AirJuggle).
    public partial class Combatant
    {
        MonsterAI _ajAi;
        bool _ajLooked;

        partial void AirJuggle(ref float raw)
        {
            if (IsPlayer || !MonsterAI.AirJuggleLive) return;
            if (!_ajLooked) { _ajLooked = true; _ajAi = GetComponent<MonsterAI>(); }
            if (_ajAi != null) raw *= _ajAi.AirHit();
        }
    }
}
