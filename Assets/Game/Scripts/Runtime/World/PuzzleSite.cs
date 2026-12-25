using System.Collections.Generic;
using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A puzzle that knows when it has come right.</summary>
    public interface IPuzzle
    {
        bool Solved { get; }
    }

    /// <summary>
    /// The ground of a puzzle: a board round <see cref="centre"/> with some room about it. While the hero stands on it
    /// and the puzzle is not solved, its clock runs, and the line kept for a stuck player shows once the clock passes
    /// <see cref="stuckAfter"/>. With <see cref="lookPitch"/> set it is a lookout as well: the camera rises over the
    /// board and stands back until all of it is in frame. For the playtest log (<see cref="PlayLog"/>) it also counts
    /// the moves made and the times the puzzle was set back, which the pieces of a puzzle report with <see cref="Moved"/>.
    /// </summary>
    [DefaultExecutionOrder(10)] // after the hint zones, so the line for a stuck player is the one that shows
    public class PuzzleSite : MonoBehaviour
    {
        public Vector3 centre;                      // the middle of the board at ground level, from this object
        public Vector2 half = new Vector2(4f, 4f);  // half the board along x and along z
        public float margin = 1f, height = 3.2f;    // how far round the board, and how high over it, the hero is still at the puzzle
        public float lookPitch;                     // a lookout when set: the pitch the camera rises to
        public MonoBehaviour puzzle;                // an IPuzzle, when the puzzle can tell that it is solved
        public Vector3 goal;                        // or a place past the puzzle: solved once the hero gets there from here
        public float goalRadius;
        [TextArea] public string stuckHint;
        public float stuckAfter = 45f;
        public string title;                        // the name of the puzzle in the playtest log

        /// <summary>Seconds the hero has stood here with the puzzle unsolved.</summary>
        public float Seconds { get; private set; }
        /// <summary>Pieces worked while the hero stood here with the puzzle unsolved, and the times it was set back.</summary>
        public int Moves { get; private set; }
        public int Resets { get; private set; }
        /// <summary>Whether the line kept for a stuck player has come up.</summary>
        public bool Hinted => !string.IsNullOrEmpty(stuckHint) && Seconds >= stuckAfter;
        public bool HeroHere { get; private set; }
        public bool Solved { get; private set; }
        /// <summary>The middle of the board in the world.</summary>
        public Vector3 Focus => transform.position + centre;

        /// <summary>Whether a point lies on the ground of the puzzle, with <paramref name="grow"/> metres more room about it.</summary>
        public bool Holds(Vector3 point, float grow)
        {
            Vector3 d = point - Focus;
            return Mathf.Abs(d.x) < half.x + margin + grow && Mathf.Abs(d.z) < half.y + margin + grow && d.y > -1f - grow && d.y < height + grow;
        }

        static readonly List<PuzzleSite> sites = new List<PuzzleSite>();
        /// <summary>The puzzle sites of the level.</summary>
        public static IReadOnlyList<PuzzleSite> All => sites;

        void OnEnable() => sites.Add(this);
        void OnDisable() => sites.Remove(this);

        /// <summary>
        /// A piece of a puzzle says the hero has worked it, or with <paramref name="reset"/> has set the puzzle back:
        /// a move at the unsolved puzzle the hero stands at.
        /// </summary>
        public static void Moved(bool reset = false)
        {
            foreach (var site in sites)
            {
                if (!site.HeroHere || site.Solved) continue;
                if (reset) site.Resets++;
                else site.Moves++;
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            Vector3 hero = gm.player.transform.position;
            // A little more room to leave by than to arrive by, so the edge is not a place where the camera dithers
            HeroHere = gm.Started && !gm.Won && Holds(hero, HeroHere ? 0.6f : 0f);
            if (!Solved)
                Solved = puzzle is IPuzzle p && p.Solved || goalRadius > 0f && Seconds > 0f && Vector3.Distance(hero, goal) < goalRadius;
            if (HeroHere && !Solved) Seconds += Time.deltaTime;

            if (lookPitch > 0f && gm.cam != null) gm.cam.Lookout(this, HeroHere);
            if (gm.hud != null && !string.IsNullOrEmpty(stuckHint))
                gm.hud.Tip(this, HeroHere && !Solved && Seconds >= stuckAfter ? stuckHint : null);
        }
    }
}
