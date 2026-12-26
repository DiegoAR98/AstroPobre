using System.Collections.Generic;
using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A puzzle that knows when it has come right.</summary>
    public interface IPuzzle
    {
        bool Solved { get; }
    }

    /// <summary>A puzzle that can point at the piece to work next, for a player who has been stuck at it.</summary>
    public interface IGuide
    {
        /// <summary>
        /// The piece to work next, seen from where the hero stands: <paramref name="at"/> is the point just over it,
        /// and <paramref name="push"/> the way to push it, or zero for a piece to spin beside, step onto or go to.
        /// False when there is nothing to point at.
        /// </summary>
        bool Next(Vector3 hero, out Vector3 at, out Vector3 push);
    }

    /// <summary>A puzzle with something to say about the last try at it: shown in place of its rule.</summary>
    public interface ITells
    {
        /// <summary>The line to show, or null to show the rule.</summary>
        string Tells { get; }
    }

    /// <summary>
    /// The ground of a puzzle: a board round <see cref="centre"/> with some room about it. While the hero stands on it
    /// and the puzzle is not solved, its <see cref="rule"/> is on screen and its clock runs. Once the clock passes
    /// <see cref="stuckAfter"/> the player is stuck: the rule gives way to <see cref="stuckHint"/>, which says what to
    /// do, and an arrow marks the piece to work next (<see cref="IGuide"/>). With <see cref="lookPitch"/> set it is a
    /// lookout as well: the camera rises over the board and stands back until all of it is in frame. For the playtest
    /// log (<see cref="PlayLog"/>) it also counts the moves made and the times the puzzle was set back, which the
    /// pieces of a puzzle report with <see cref="Moved"/>.
    /// </summary>
    public class PuzzleSite : MonoBehaviour
    {
        public Vector3 centre;                      // the middle of the board at ground level, from this object
        public Vector2 half = new Vector2(4f, 4f);  // half the board along x and along z
        public float margin = 1f, height = 3.2f;    // how far round the board, and how high over it, the hero is still at the puzzle
        public float lookPitch;                     // a lookout when set: the pitch the camera rises to
        public MonoBehaviour puzzle;                // an IPuzzle, when the puzzle can tell that it is solved
        public Vector3 goal;                        // or a place past the puzzle: solved once the hero gets there from here
        public float goalRadius;
        [TextArea] public string rule;              // what the puzzle asks: on screen while the hero is at it unsolved
        [TextArea] public string stuckHint;         // what to do: takes the rule's place for a player who is stuck
        public float stuckAfter = 60f;
        public MonoBehaviour guide;                 // an IGuide for the arrow, when the puzzle itself is not one
        public Pickup prize;                        // something to fetch here: reaching the goal does not count while it is still there
        public string title;                        // the name of the puzzle in the playtest log

        /// <summary>Seconds the hero has stood here with the puzzle unsolved.</summary>
        public float Seconds { get; private set; }
        /// <summary>Pieces worked while the hero stood here with the puzzle unsolved, and the times it was set back.</summary>
        public int Moves { get; private set; }
        public int Resets { get; private set; }
        /// <summary>Whether the help kept for a stuck player has come up.</summary>
        public bool Hinted => Seconds >= stuckAfter;
        public bool HeroHere { get; private set; }
        public bool Solved { get; private set; }
        /// <summary>The middle of the board in the world.</summary>
        public Vector3 Focus => transform.position + centre;

        /// <summary>
        /// The piece a stuck player is shown (<see cref="IGuide.Next"/>). With nothing left to work at a puzzle that is
        /// solved by getting somewhere, the way there is open and the arrow is on that place. False when the puzzle is
        /// solved or has nothing to point at.
        /// </summary>
        public bool Next(out Vector3 at, out Vector3 push)
        {
            at = push = Vector3.zero;
            var gm = GameManager.Instance;
            var shows = puzzle as IGuide ?? guide as IGuide;
            if (Solved || gm == null || shows == null) return false;
            if (shows.Next(gm.player.transform.position, out at, out push)) return true;
            at = goal + Vector3.up * 0.5f;
            push = Vector3.zero;
            return goalRadius > 0f;
        }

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
            // A puzzle that knows when it is solved can come undone (a plate or a mirror turned once more, the carts
            // sent back): then it is at work again, with its rule and its help. One solved by getting to its goal
            // stays solved, and getting there does not count while its prize is still to be fetched
            if (puzzle is IPuzzle p) Solved = p.Solved;
            else if (!Solved) Solved = goalRadius > 0f && Seconds > 0f && prize == null && Vector3.Distance(hero, goal) < goalRadius;
            if (HeroHere && !Solved) Seconds += Time.deltaTime;

            if (lookPitch > 0f && gm.cam != null) gm.cam.Lookout(this, HeroHere);
            if (gm.hud == null) return;
            bool atWork = HeroHere && !Solved, stuck = atWork && Hinted;
            string says = puzzle is ITells teller ? teller.Tells : null;
            if (stuck && !string.IsNullOrEmpty(stuckHint)) gm.hud.Tip(stuckHint, Hud.Help);
            else if (atWork && !string.IsNullOrEmpty(says)) gm.hud.Tip(says, Hud.Told);
            else if (atWork && !string.IsNullOrEmpty(rule)) gm.hud.Tip(rule, Hud.Rule);
            if (stuck && Next(out Vector3 at, out Vector3 push)) gm.hud.Mark(at, push);
        }
    }
}
