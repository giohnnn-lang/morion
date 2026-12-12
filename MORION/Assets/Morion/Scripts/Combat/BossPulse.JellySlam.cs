namespace Morion.Combat
{
    public partial class BossPulse
    {
        public int SlamLandings { get; private set; }

        // MonsterAI.Slam lands: the same jelly splat, grass stomp and dust ring as its pounce landing.
        internal void SlamLanded()
        {
            SlamLandings++;
            if (Detailed && _pivot != null) Slam();
        }
    }
}
