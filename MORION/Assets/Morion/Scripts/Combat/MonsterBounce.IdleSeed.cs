namespace Morion.Combat
{
    // A stable per-creature number for the idle scratch/graze timing, so two monsters standing side by side
    // never scratch or graze in lock-step. Replaces the instance-id call, which Unity 6.6 marks obsolete (CS0619).
    public partial class MonsterBounce
    {
        static int _idleSeedNext;
        int _idleSeedId;

        internal int IdleSeedId => _idleSeedId != 0 ? _idleSeedId : (_idleSeedId = ++_idleSeedNext * 7919 + 13);
    }
}
