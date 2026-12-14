using UnityEngine;

namespace Morion.Combat
{
    // FX_SWEATDROP (signal): a creature that has just lost its nerve and started running away (MonsterAI.Flee) says
    // so, for anything that wants to show it. Listeners that throw are logged and never stop the flee.
    public partial class MonsterAI
    {
        public static event System.Action<MonsterAI> AnyFled;

        void RaiseFled()
        {
            var h = AnyFled;
            if (h == null) return;
            foreach (System.Action<MonsterAI> f in h.GetInvocationList())
            {
                try { f(this); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }
    }
}
