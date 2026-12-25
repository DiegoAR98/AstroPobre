using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// Carts on rails. Walking into a cart pushes it one square along its track, as long as that square has
    /// track and is free; the hero has to stand behind the cart, so a cart with another right behind it will
    /// not come out that way. Each cart has a plate of its own colour; while every cart stands on its plate
    /// the <see cref="opens"/> blocks are solid. A spin beside the <see cref="reset"/> wheel sends the carts
    /// back to where they started, since a yard can be shunted into a corner.
    /// </summary>
    public class CartYard : MonoBehaviour, IPuzzle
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
