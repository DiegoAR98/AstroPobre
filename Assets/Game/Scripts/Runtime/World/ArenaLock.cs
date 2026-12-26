using UnityEngine;

namespace TinkerTrek
{
    /// <summary>Makes the <see cref="opens"/> blocks solid once every bug in <see cref="bugs"/> has been popped.</summary>
    public class ArenaLock : MonoBehaviour, IPuzzle, IGuide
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

        /// <summary>The nearest bug still to pop.</summary>
        public bool Next(Vector3 hero, out Vector3 at, out Vector3 push)
        {
            at = push = Vector3.zero;
            RustBug near = null;
            foreach (var b in bugs)
                if (b != null && (near == null || (b.transform.position - hero).sqrMagnitude < (near.transform.position - hero).sqrMagnitude)) near = b;
            if (near == null) return false;
            at = near.transform.position + Vector3.up;
            return true;
        }
    }
}
