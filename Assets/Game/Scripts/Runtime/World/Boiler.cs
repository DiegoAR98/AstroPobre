using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// One boiler behind several vents: the fewer of them are open, the higher each one blows.
    /// The lamps beside each vent show how hard it blows: one for each step of <see cref="heights"/> it has reached.
    /// </summary>
    public class Boiler : MonoBehaviour
    {
        public SteamVent[] vents;
        public float[] heights = { 9f, 4.5f, 2f };  // by how many vents are open: one, two, three
        public float[] limit;                       // the most each vent can blow, however few are open
        public Renderer[] lamps;                    // the same number for each vent: one for each step of the heights
        public Material lampOn, lampOff;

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
