using System.Collections.Generic;
using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// Carts on rails. Walking into a cart pushes it one square along its track, as long as that square has
    /// track and is free; the hero has to stand behind the cart, so a cart with another right behind it will
    /// not come out that way. Each cart has a plate of its own colour; while every cart stands on its plate
    /// the <see cref="opens"/> blocks are solid, and the carts are held there. A spin beside the
    /// <see cref="reset"/> wheel sends the carts back to where they started, since a yard can be shunted into a corner.
    /// </summary>
    public class CartYard : MonoBehaviour, IPuzzle, IGuide
    {
        public int width = 5, depth = 3;
        public float pitch = 2f;        // square (x, z) lies at this object's position + (x, 0, z) * pitch
        public bool[] rail;             // squares with track (index z * width + x)
        public Transform[] carts;
        public int[] cartCell;          // where each cart stands
        public int[] startCell;         // where the reset wheel sends it back to
        public Transform reset;         // the middle of that wheel
        public int[] homeCell;          // the plate of each cart
        public Renderer[] plates;       // one for each cart
        public Material[] plateOn, plateOff;
        public PhaseBlock[] opens = new PhaseBlock[0];
        public float speed = 3.2f;

        public bool Solved { get; private set; }

        int moving = -1, pushing = -1, pushX, pushZ;
        bool shown; // the camera has looked at the bridge once: a yard solved again only chimes
        float pushTime, bumpAt, resetAt;

        public Vector3 CellPosition(int cell) => transform.position + new Vector3(cell % width, 0f, cell / width) * pitch;

        void Start() => Refresh(false);

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Paused) return;

            if (moving >= 0)
            {
                Vector3 to = CellPosition(cartCell[moving]);
                carts[moving].position = Vector3.MoveTowards(carts[moving].position, to, speed * Time.deltaTime);
                Physics.SyncTransforms();
                if (carts[moving].position != to) return;
                moving = -1;
                Refresh(true);
            }

            var player = gm.player;
            if (gm.Started && player.Spinning && Time.time >= resetAt
                && Vector3.Distance(player.transform.position + Vector3.up * 0.5f, reset.position) < player.tuning.spinRadius + 0.4f)
            {
                resetAt = Time.time + 0.8f;
                startCell.CopyTo(cartCell, 0);
                for (int i = 0; i < carts.Length; i++) carts[i].position = CellPosition(cartCell[i]);
                Physics.SyncTransforms();
                pushing = -1;
                PuzzleSite.Moved(true);
                Sfx.Play(Sfx.Land);
                Refresh(false);
                return;
            }

            // A yard with every cart parked holds them: the way to what it woke leads past the carts, and one nudged
            // off its plate in passing would take the bridge away again. The wheel still sets them back
            if (Solved) return;

            // The cart the hero is walking squarely into, from behind
            Vector3 want = player.MoveInput;
            int hit = -1, dx = 0, dz = 0;
            if (gm.Started && player.Grounded && !player.Frozen && want.sqrMagnitude > 0.25f)
            {
                if (Mathf.Abs(want.x) > Mathf.Abs(want.z)) dx = want.x > 0f ? 1 : -1;
                else dz = want.z > 0f ? 1 : -1;
                var dir = new Vector3(dx, 0f, dz);
                if (Vector3.Dot(want.normalized, dir) > 0.8f)
                    for (int i = 0; i < carts.Length; i++)
                    {
                        Vector3 d = player.transform.position - carts[i].position;
                        float behind = -Vector3.Dot(d, dir), aside = Mathf.Abs(d.x * dz) + Mathf.Abs(d.z * dx);
                        if (Mathf.Abs(d.y) < 0.4f && behind > 0.85f && behind < 1.5f && aside < 0.6f) hit = i;
                    }
            }
            if (hit != pushing || dx != pushX || dz != pushZ)
            {
                pushing = hit;
                pushX = dx;
                pushZ = dz;
                pushTime = 0f;
            }
            if (hit < 0) return;
            pushTime += Time.deltaTime;
            if (pushTime < 0.25f) return; // a brush past a cart in passing does not move it

            int x = cartCell[hit] % width + dx, z = cartCell[hit] / width + dz, cell = z * width + x;
            if (x < 0 || z < 0 || x >= width || z >= depth || !rail[cell] || System.Array.IndexOf(cartCell, cell) >= 0)
            {
                if (Time.time >= bumpAt) Sfx.Play(Sfx.Land, 0.4f);
                bumpAt = Time.time + 0.6f;
                return;
            }
            cartCell[hit] = cell;
            moving = hit;
            PuzzleSite.Moved();
            Sfx.Play(Sfx.Land, 0.7f);
        }

        /// <summary>A setting of the yard as one number: the square of each cart.</summary>
        int Code(int[] cells)
        {
            int k = 0;
            for (int i = cells.Length - 1; i >= 0; i--) k = k * rail.Length + cells[i];
            return k;
        }

        // For a stuck player: the next push, worked out again only when a cart has moved
        int plannedFor = -1, planCart = -1, planX, planZ;
        readonly Dictionary<int, int> began = new Dictionary<int, int>(); // by setting: the push that began the way to it
        readonly Queue<int> todo = new Queue<int>();
        int[] trial;

        /// <summary>
        /// The cart to push next, and the way to push it: the first push of a shortest way to park every cart, found
        /// by trying every push from the yard as it stands. With no way left it is the wheel that sets the carts back.
        /// </summary>
        public bool Next(Vector3 hero, out Vector3 at, out Vector3 push)
        {
            at = push = Vector3.zero;
            int now = Code(cartCell), goal = Code(homeCell);
            if (Solved || now == goal) return false;
            if (now != plannedFor)
            {
                plannedFor = now;
                planCart = -1;
                if (trial == null) trial = new int[cartCell.Length];
                began.Clear();
                todo.Clear();
                began[now] = -1;
                todo.Enqueue(now);
                // Breadth first over the settings: the first way to reach the goal is a shortest one
                while (todo.Count > 0 && planCart < 0)
                {
                    int code = todo.Dequeue(), first = began[code];
                    for (int i = 0, rest = code; i < trial.Length; i++, rest /= rail.Length) trial[i] = rest % rail.Length;
                    for (int k = 0; k < trial.Length * 4 && planCart < 0; k++)
                    {
                        int i = k / 4, d = k % 4, dx = d == 0 ? 1 : d == 1 ? -1 : 0, dz = d == 2 ? 1 : d == 3 ? -1 : 0;
                        int from = trial[i], x = from % width + dx, z = from / width + dz, bx = from % width - dx, bz = from / width - dz;
                        if (x < 0 || z < 0 || x >= width || z >= depth || !rail[z * width + x] || System.Array.IndexOf(trial, z * width + x) >= 0) continue;
                        // The hero pushes from the square behind the cart: another cart standing there is in the way
                        if (bx >= 0 && bz >= 0 && bx < width && bz < depth && System.Array.IndexOf(trial, bz * width + bx) >= 0) continue;
                        trial[i] = z * width + x;
                        int next = Code(trial);
                        trial[i] = from;
                        if (began.ContainsKey(next)) continue;
                        began[next] = first >= 0 ? first : k;
                        todo.Enqueue(next);
                        if (next != goal) continue;
                        int push1 = began[next];
                        planCart = push1 / 4;
                        planX = push1 % 4 == 0 ? 1 : push1 % 4 == 1 ? -1 : 0;
                        planZ = push1 % 4 == 2 ? 1 : push1 % 4 == 3 ? -1 : 0;
                    }
                }
            }
            if (planCart < 0)
            {
                at = reset.position + Vector3.up * 0.5f;
                return true;
            }
            at = carts[planCart].position + Vector3.up * 0.7f;
            push = new Vector3(planX, 0f, planZ);
            return true;
        }

        void Refresh(bool announce)
        {
            bool all = true;
            for (int i = 0; i < carts.Length; i++)
            {
                bool home = cartCell[i] == homeCell[i];
                all &= home;
                if (announce && home && plates[i].sharedMaterial != plateOn[i]) Sfx.Play(Sfx.Gear);
                plates[i].sharedMaterial = home ? plateOn[i] : plateOff[i];
            }
            if (all == Solved) return;
            Solved = all;
            if (!announce || !all)
            {
                foreach (var b in opens) b.Set(all);
                return;
            }
            Payoff.Show(opens, null, !shown);
            shown = true;
        }
    }
}
