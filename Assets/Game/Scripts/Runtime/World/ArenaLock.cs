using UnityEngine;

namespace TinkerTrek
{
    /// <summary>Makes the <see cref="opens"/> blocks solid once every bug in <see cref="bugs"/> has been popped.</summary>
    public class ArenaLock : MonoBehaviour, IPuzzle
    {
        public RustBug[] bugs;
        public PhaseBlock[] opens = new PhaseBlock[0];

        public bool Solved { get; private set; }

        void Update()
        {
            if (Solved) return;
            foreach (var b in bugs)
                if (b != null) return;
            Solved = true;
            Payoff.Show(opens);
        }
    }
}
