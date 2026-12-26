using System.Collections.Generic;
using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// The way through some plates, for a player who is stuck at them: the fewest of the <see cref="plates"/> to step
    /// onto, from how the blocks stand now, until every block of <see cref="want"/> is solid. While <see cref="prize"/>
    /// is still to be fetched the blocks wanted are those of <see cref="prizeWant"/>, the way to it, and with that
    /// way open it points at the prize.
    /// </summary>
    public class PlateGuide : MonoBehaviour, IGuide
    {
        public Plate[] plates = new Plate[0];
        public PhaseBlock[] want = new PhaseBlock[0];
        public Pickup prize;
        public PhaseBlock[] prizeWant = new PhaseBlock[0];

        readonly List<PhaseBlock> blocks = new List<PhaseBlock>(); // every block in play: a setting is one bit for each

        int Bits(PhaseBlock[] some)
        {
            int bits = 0;
            foreach (var b in some)
            {
                if (!blocks.Contains(b)) blocks.Add(b);
                bits |= 1 << blocks.IndexOf(b);
            }
            return bits;
        }

        public bool Next(Vector3 hero, out Vector3 at, out Vector3 push)
        {
            at = push = Vector3.zero;
            int goal = Bits(prize != null ? prizeWant : want);
            foreach (var p in plates) Bits(p.on);
            foreach (var p in plates) Bits(p.off);
            int now = 0, best = -1, fewest = int.MaxValue;
            for (int i = 0; i < blocks.Count; i++)
                if (blocks[i].solid) now |= 1 << i;

            // Every choice of plates, each pressed once, tried on the bits by the rules of Plate
            for (int set = 0; set < 1 << plates.Length; set++)
            {
                int state = now, count = 0;
                for (int k = 0; k < plates.Length; k++)
                {
                    if ((set >> k & 1) == 0) continue;
                    count++;
                    var p = plates[k];
                    int on = Bits(p.on), off = Bits(p.off);
                    if (p.flip) state ^= on;
                    else if (p.holdSeconds > 0f || (state >> blocks.IndexOf(p.on[0]) & 1) == 0) state = (state | on) & ~off;
                    else state = (state & ~on) | off;
                }
                if ((state & goal) == goal && count < fewest)
                {
                    best = set;
                    fewest = count;
                }
            }
            if (best < 0) return false;
            if (best == 0)
            {
                // Nothing to press: the way is open, and a prize at the end of it is worth pointing at
                if (prize == null) return false;
                at = prize.transform.position + Vector3.up * 0.5f;
                return true;
            }
            Plate pick = null;
            for (int k = 0; k < plates.Length; k++)
                if ((best >> k & 1) != 0 && (pick == null || (plates[k].transform.position - hero).sqrMagnitude < (pick.transform.position - hero).sqrMagnitude)) pick = plates[k];
            at = pick.transform.position + Vector3.up * 0.3f;
            return true;
        }
    }
}
