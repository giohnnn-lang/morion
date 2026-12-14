namespace Morion.Combat
{
    // A creature starting something playful (MonsterBounce.TailChase, the first of two nuzzling in MonsterBounce.Nuzzle)
    // tells anyone watching, so the heroine can be amused by it (HeroineMotion.Giggle). Raised on the creature's own
    // step; carries the creature. Look only.
    public partial class MonsterBounce
    {
        public static event System.Action<MonsterBounce> AnyPlayStarted;
        public static int PlayCues { get; private set; }

        void PlayCue()
        {
            PlayCues++;
            try { AnyPlayStarted?.Invoke(this); } catch (System.Exception e) { UnityEngine.Debug.LogException(e); }
        }

        internal void PlayCueForTest() => PlayCue();
    }
}
