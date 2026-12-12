namespace Morion.Combat
{
    // MMOTION_LAUNCH: a creature popped into the air by a heavy hit (MonsterAI.Launch) lands with the same puff of
    // dust and paw sound as a hop's touchdown.
    public partial class MonsterBounce
    {
        public int LaunchLandings { get; private set; }

        internal void LaunchLandFx()
        {
            LaunchLandings++;
            TouchdownFx();   // MonsterBounce.Surface
        }
    }
}
