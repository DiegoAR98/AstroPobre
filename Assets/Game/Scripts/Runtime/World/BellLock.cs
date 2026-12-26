using System.Collections.Generic;
using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// Bells to ring with a spin, in the order of the <see cref="bells"/> array. The full run makes the
    /// <see cref="opens"/> blocks solid for good. A lock whose bells show their turn lights each right bell, and a
    /// wrong one puts them all out. A lock with a board (<see cref="boardTiles"/>) keeps the order to itself: a round
    /// rings every bell once, in any order, and the board then lights one lamp for each bell that was rung in its
    /// turn, without saying which. The board keeps the last rounds, a row for each, the oldest first.
    /// </summary>
    public class BellLock : MonoBehaviour, IPuzzle, IGuide, ITells
    {
        public Transform[] bells;
        public Renderer[] lamps;
        public Material litMat, offMat;
        public PhaseBlock[] opens = new PhaseBlock[0];
        public float radius = 0.5f;

        // The board, row after row: for each turn of a round the tile of the bell rung then, and the lamps of the round
        public Renderer[] boardTiles = new Renderer[0], boardLamps = new Renderer[0];
        public Material[] bellTile = new Material[0];
        public Material tileOff, boardLit, boardOff;

        /// <summary>Bells rung so far: of the right order, or with a board, of the present round.</summary>
        public int Progress { get; private set; }
        public bool Solved { get; private set; }
        /// <summary>With a board: the rounds rung to the end, and the lamps the last of them lit.</summary>
        public int Rounds { get; private set; }
        public int Lit { get; private set; }
        /// <summary>With a board: what the last round came to, in words, once a round has been rung out.</summary>
        public string Tells { get; private set; }

        bool[] wasHit;
        readonly List<int[]> rows = new List<int[]>(); // the rounds on the board: the bell rung at each turn, -1 for a turn to come

        /// <summary>How many bells of a round were rung in their turn: bell 0 first, bell 1 second, and so on.</summary>
        public static int InTurn(IList<int> rung)
        {
            int count = 0;
            for (int turn = 0; turn < rung.Count; turn++)
                if (rung[turn] == turn) count++;
            return count;
        }

        void Start() => wasHit = new bool[bells.Length];

        void Update()
        {
            var gm = GameManager.Instance;
            if (Solved || gm == null || gm.Paused) return;
            var player = gm.player;
            for (int i = 0; i < bells.Length; i++)
            {
                bool hit = player.Spinning && Vector3.Distance(player.transform.position + Vector3.up * 0.5f, bells[i].position + Vector3.up * 0.7f) < player.tuning.spinRadius + radius;
                bool fresh = hit && !wasHit[i];
                wasHit[i] = hit;
                if (!fresh) continue;
                if (boardTiles.Length > 0)
                {
                    Count(i);
                    continue;
                }
                if (i < Progress) continue; // a bell already lit just rings

                PuzzleSite.Moved();
                if (i == Progress)
                {
                    lamps[i].sharedMaterial = litMat;
                    Progress++;
                    Sfx.Play(Sfx.Gear);
                    if (Progress < bells.Length) continue;
                    Solved = true;
                    Payoff.Show(opens);
                }
                else
                {
                    Progress = 0;
                    PuzzleSite.Moved(true);
                    foreach (var l in lamps) l.sharedMaterial = offMat;
                    Sfx.Play(Sfx.Hurt, 0.5f);
                    if (gm.cam) gm.cam.Shake(0.2f);
                }
            }
        }

        /// <summary>
        /// The bell to ring next. In a lock whose bells show their turn it is the bell of this turn. In a lock with a
        /// board it is the next bell of the right order while the round still follows that order; a round that has
        /// left it is rung out with any bell it has not had.
        /// </summary>
        public bool Next(Vector3 hero, out Vector3 at, out Vector3 push)
        {
            at = push = Vector3.zero;
            if (Solved) return false;
            int bell = Progress;
            if (boardTiles.Length > 0 && Progress > 0)
            {
                int[] row = rows[rows.Count - 1];
                for (int turn = 0; turn < Progress; turn++)
                    if (row[turn] != turn) bell = -1;
                for (int i = 0; bell < 0 && i < bells.Length; i++)
                    if (System.Array.IndexOf(row, i) < 0) bell = i;
            }
            at = bells[bell].position + Vector3.up * (boardTiles.Length > 0 ? 2f : 2.6f); // over the dots, where a bell has them
            return true;
        }

        /// <summary>A bell of a lock with a board takes the next turn of the round. After the last turn the board counts.</summary>
        void Count(int bell)
        {
            int n = bells.Length;
            if (Progress == 0)
            {
                // A new round on a new row: on a full board the oldest row makes room for it
                if (rows.Count == boardTiles.Length / n) rows.RemoveAt(0);
                var blank = new int[n];
                for (int turn = 0; turn < n; turn++) blank[turn] = -1;
                rows.Add(blank);
            }
            int[] row = rows[rows.Count - 1];
            if (System.Array.IndexOf(row, bell) >= 0) return; // rung already in this round
            row[Progress++] = bell;
            PuzzleSite.Moved();
            lamps[bell].sharedMaterial = litMat;
            Sfx.Play(Sfx.Bells[bell % Sfx.Bells.Length]);
            if (Progress == n)
            {
                Rounds++;
                Lit = InTurn(row);
                if (Lit == n)
                {
                    Solved = true;
                    Payoff.Show(opens);
                }
                else
                {
                    // The round is over: the bells go quiet for the next one, and the row stays on the board
                    Tells = (Lit == 0 ? "None of the " + n + " bells was" : Lit == 1 ? "1 of the " + n + " bells was" : Lit + " of the " + n + " bells were")
                        + " rung in " + (Lit > 1 ? "their" : "its") + " turn. Ring them all again, in another order.";
                    Progress = 0;
                    foreach (var l in lamps) l.sharedMaterial = offMat;
                    Sfx.Play(Sfx.Counts[Mathf.Min(Lit, Sfx.Counts.Length - 1)]);
                }
            }

            for (int i = 0; i < boardTiles.Length; i++)
            {
                int[] shown = i / n < rows.Count ? rows[i / n] : null;
                bool rung = shown != null && shown[i % n] >= 0;
                boardTiles[i].sharedMaterial = rung ? bellTile[shown[i % n]] : tileOff;
                boardLamps[i].sharedMaterial = shown != null && shown[n - 1] >= 0 && i % n < InTurn(shown) ? boardLit : boardOff;
            }
        }
    }
}
