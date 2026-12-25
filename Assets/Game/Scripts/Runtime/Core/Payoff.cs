using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// What a puzzle does for show when it comes right: a chime, the blocks it wakes seen to wake one after another,
    /// and a glance of the camera at what it woke, so that the player knows what their work has opened.
    /// </summary>
    public static class Payoff
    {
        static int frame = -1, points;
        static Vector3 sum;

        /// <summary>
        /// <paramref name="wakes"/> turn solid. They hold at once. With <paramref name="look"/> the camera glances at
        /// them, and at <paramref name="other"/> when the puzzle also set something else going, such as a vent or a lift.
        /// </summary>
        public static void Show(PhaseBlock[] wakes, Transform other = null, bool look = true)
        {
            if (Time.frameCount != frame)
            {
                frame = Time.frameCount;
                points = 0;
                sum = Vector3.zero;
                Sfx.Play(Sfx.Solve);
                PlayerInput.Rumble(0.5f, 0.5f, 0.2f);
            }
            for (int i = 0; i < wakes.Length; i++)
            {
                wakes[i].Wake(look ? 0.5f + 0.2f * i : 0.1f * i);
                Add(wakes[i].transform.position);
            }
            if (other != null) Add(other.position);
            var gm = GameManager.Instance;
            // Two things that wake on the same frame share one glance, at the middle of them
            if (look && points > 0 && gm != null && gm.cam != null) gm.cam.Glance(sum / points);
        }

        static void Add(Vector3 at)
        {
            sum += at;
            points++;
        }
    }
}
