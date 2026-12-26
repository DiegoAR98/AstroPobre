using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// One boiler behind several vents: the fewer of them are open, the higher each one blows.
    /// The lamps beside each vent show how hard it blows: one for each step of <see cref="heights"/> it has reached.
    /// </summary>
    public class Boiler : MonoBehaviour, IGuide
    {
        public SteamVent[] vents;
        public float[] heights = { 9f, 4.5f, 2f };  // by how many vents are open: one, two, three
        public float[] limit;                       // the most each vent can blow, however few are open
        public Renderer[] lamps;                    // the same number for each vent: one for each step of the heights
        public Material lampOn, lampOff;

        // For a stuck player (IGuide). The valve of each vent, and how the hero gets to it: the vent that throws them up
        // to it (-1 for a valve on the ground) and how high that throw must be. Then the vent that throws to the way
        // out and how high it must throw; and the same for a prize over a vent, fetched first while it is still there.
        public Valve[] valves = new Valve[0];
        public int[] ride = new int[0];
        public float[] need = new float[0];
        public int exitVent, prizeVent;
        public float exitNeed, prizeNeed;
        public Pickup prize;

        int[] began; // by the set of open vents: the valve that begins the shortest way there, or -1 for a set not reached
        readonly System.Collections.Generic.Queue<int> todo = new System.Collections.Generic.Queue<int>();

        /// <summary>How high a vent throws when the vents of <paramref name="open"/> (a bit each) are the open ones.</summary>
        float Throw(int open, int vent)
        {
            int count = 0;
            for (int i = 0; i < vents.Length; i++) count += open >> i & 1;
            return (open >> vent & 1) == 0 ? 0f : Mathf.Min(heights[Mathf.Min(count, heights.Length) - 1], limit[vent]);
        }

        /// <summary>
        /// What to do next for the vent that throws to the way out, or first to the prize, to blow hard enough. The
        /// shortest run of valves to work is found by trying them all from the valves as they stand: a valve on a
        /// ledge can only be worked while the vent below it throws that high. The arrow shows the next valve, or the
        /// vent to ride up to it, and at the end the vent to ride out.
        /// </summary>
        public bool Next(Vector3 hero, out Vector3 at, out Vector3 push)
        {
            at = push = Vector3.zero;
            if (valves.Length == 0) return false;
            int goalVent = prize != null ? prizeVent : exitVent, now = 0, n = vents.Length;
            float goalNeed = prize != null ? prizeNeed : exitNeed;
            for (int i = 0; i < n; i++)
                if (vents[i].open) now |= 1 << i;
            if (Throw(now, goalVent) >= goalNeed)
            {
                at = vents[goalVent].transform.position + Vector3.up * 0.4f;
                return true;
            }
            if (began == null) began = new int[1 << n];
            for (int s = 0; s < began.Length; s++) began[s] = -1;
            todo.Clear();
            todo.Enqueue(now);
            int valve = -1;
            while (todo.Count > 0 && valve < 0)
            {
                int s = todo.Dequeue();
                for (int i = 0; i < n && valve < 0; i++)
                {
                    int next = s ^ 1 << i;
                    if (next == now || began[next] >= 0 || ride[i] >= 0 && Throw(s, ride[i]) < need[i]) continue;
                    began[next] = s == now ? i : began[s];
                    todo.Enqueue(next);
                    if (Throw(next, goalVent) >= goalNeed) valve = began[next];
                }
            }
            if (valve < 0) return false;
            // A valve up on a ledge over the hero's head: the arrow is on the vent that throws them up to it
            bool above = ride[valve] >= 0 && valves[valve].transform.position.y - hero.y > 1.5f;
            at = above ? vents[ride[valve]].transform.position + Vector3.up * 0.4f : valves[valve].transform.position + Vector3.up * 0.4f;
            return true;
        }

        void Update()
        {
            int open = 0;
            foreach (var v in vents)
                if (v.open) open++;
            for (int i = 0; i < vents.Length; i++)
            {
                float h = open > 0 ? Mathf.Min(heights[Mathf.Min(open, heights.Length) - 1], limit[i]) : 0f;
                vents[i].height = h;
                int each = lamps.Length / vents.Length, lit = 0;
                if (vents[i].open)
                    foreach (float step in heights)
                        if (h >= step) lit++;
                for (int k = 0; k < each; k++) lamps[i * each + k].sharedMaterial = k < lit ? lampOn : lampOff;
            }
        }
    }
}
