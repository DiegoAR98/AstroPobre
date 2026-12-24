using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// One boiler behind several vents: the fewer of them are open, the higher each one blows.
    /// Three lamps beside each vent show how hard it blows.
    /// </summary>
    public class Boiler : MonoBehaviour
    {
        public SteamVent[] vents;
        public float[] heights = { 9f, 4.5f, 2f };  // by how many vents are open: one, two, three
        public float[] limit;                       // the most each vent can blow, however few are open
        public Renderer[] lamps;                    // three for each vent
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
                int lit = !vents[i].open ? 0 : h >= heights[0] ? 3 : h >= heights[1] ? 2 : 1;
                for (int k = 0; k < 3; k++) lamps[i * 3 + k].sharedMaterial = k < lit ? lampOn : lampOff;
            }
        }
    }
}
