using System.Collections.Generic;
using UnityEngine;

namespace TinkerTrek
{
    /// <summary>The rules of the pipe plates, with no scene access. A plate's openings are a mask of sides.</summary>
    public static class PipeMath
    {
        public const int North = 1, East = 2, South = 4, West = 8; // +z, +x, -z, -x

        /// <summary>The openings of a plate after quarter turns clockwise, seen from above.</summary>
        public static int Turn(int mask, int quarterTurns)
        {
            quarterTurns &= 3;
            return ((mask << quarterTurns) | (mask >> (4 - quarterTurns))) & 15;
        }

        /// <summary>
        /// Which plates the steam reaches. <paramref name="masks"/> holds the openings of each plate as it lies
        /// now (index z * width + x); the steam comes in through <paramref name="sourceSide"/> of <paramref name="sourceCell"/>.
        /// </summary>
        public static bool[] Flow(int width, int depth, int[] masks, int sourceCell, int sourceSide)
        {
            var live = new bool[masks.Length];
            if ((masks[sourceCell] & sourceSide) == 0) return live;
            var todo = new Stack<int>();
            live[sourceCell] = true;
            todo.Push(sourceCell);
            while (todo.Count > 0)
            {
                int c = todo.Pop(), x = c % width, z = c / width;
                for (int side = 1; side < 16; side <<= 1)
                {
                    if ((masks[c] & side) == 0) continue;
                    int nx = x + (side == East ? 1 : side == West ? -1 : 0), nz = z + (side == North ? 1 : side == South ? -1 : 0);
                    if (nx < 0 || nz < 0 || nx >= width || nz >= depth) continue;
                    int n = nz * width + nx;
                    if (live[n] || (masks[n] & Turn(side, 2)) == 0) continue;
                    live[n] = true;
                    todo.Push(n);
                }
            }
            return live;
        }
    }

    /// <summary>
    /// Pipe plates between a boiler and its outlets. A spin while standing on a plate turns it a quarter.
    /// Pipes that the steam reaches glow, and an outlet with steam drives its vent and makes its blocks solid.
    /// Harder yards add three things: a <see cref="locked"/> plate is rusted and never turns; plates joined by
    /// <see cref="link"/> turn together; and while steam reaches a <see cref="Outlet.drain"/> it leaks away there,
    /// so no other outlet has pressure.
    /// </summary>
    public class PipeGrid : MonoBehaviour, IPuzzle
    {
        [System.Serializable]
        public class Outlet
        {
            public int cell, side;
            public SteamVent vent;
            public PhaseBlock[] opens = new PhaseBlock[0];
            public Renderer[] run = new Renderer[0]; // the fixed pipe from the plates to what it feeds
            public bool drain;                       // a cracked pipe: steam that reaches it is lost to every other outlet
            public ParticleSystem leak;              // the steam escaping from a drain
            public bool Live { get; set; }
            public bool Shown { get; set; }          // the camera has looked at what it feeds once: after that it only chimes
        }

        public int width = 2, depth = 2;
        public float pitch = 2.2f;      // plate (x, z) lies at this object's position + (x, 0, z) * pitch
        public int[] shape;             // openings of each plate before any turn; 0 is a plate with no pipe
        public int[] turns;             // quarter turns clockwise so far
        public bool[] locked = new bool[0]; // plates that never turn; empty when none is locked
        public int[] link = new int[0];     // for each plate the plate that turns with it, or -1; empty when none is joined
        public Transform[] plates;      // the part of each plate that turns, holding its pipes
        public int sourceCell, sourceSide;
        public Outlet[] outlets = new Outlet[0];
        public Material liveMat, dryMat;
        // Pipes that are models: each model has its own painted texture, so its own dry and live material, in the same order
        public Material[] dryMats = new Material[0], liveMats = new Material[0];

        Renderer[][] pipes;
        bool wasSpinning;

        /// <summary>Every outlet has steam at once, and no cracked pipe does.</summary>
        public bool Solved
        {
            get
            {
                foreach (var o in outlets)
                    if (o.Live == o.drain) return false;
                return outlets.Length > 0;
            }
        }

        void Start()
        {
            pipes = new Renderer[plates.Length][];
            for (int i = 0; i < plates.Length; i++)
            {
                pipes[i] = plates[i].GetComponentsInChildren<Renderer>();
                plates[i].localRotation = Quaternion.Euler(0f, turns[i] * 90f, 0f);
            }
            Refresh(false);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Paused) return;
            for (int i = 0; i < plates.Length; i++)
                plates[i].localRotation = Quaternion.RotateTowards(plates[i].localRotation, Quaternion.Euler(0f, turns[i] * 90f, 0f), 540f * Time.deltaTime);

            var player = gm.player;
            bool spin = gm.Started && player.Spinning;
            if (spin && !wasSpinning)
            {
                Vector3 d = player.transform.position - transform.position;
                int x = Mathf.RoundToInt(d.x / pitch), z = Mathf.RoundToInt(d.z / pitch);
                if (Mathf.Abs(d.y) < 0.6f && x >= 0 && z >= 0 && x < width && z < depth && shape[z * width + x] != 0) Turn(z * width + x);
            }
            wasSpinning = spin;
        }

        /// <summary>Paints a pipe as live or dry, with the material that carries its own texture.</summary>
        void Paint(Renderer r, bool live)
        {
            int k = System.Array.IndexOf(dryMats, r.sharedMaterial);
            if (k < 0) k = System.Array.IndexOf(liveMats, r.sharedMaterial);
            r.sharedMaterial = k >= 0 ? (live ? liveMats[k] : dryMats[k]) : live ? liveMat : dryMat;
        }

        public bool Locked(int cell) => cell < locked.Length && locked[cell];
        public int Partner(int cell) => cell < link.Length ? link[cell] : -1;

        public void Turn(int cell)
        {
            if (Locked(cell))
            {
                Sfx.Play(Sfx.Land, 0.5f);
                return;
            }
            turns[cell] = (turns[cell] + 1) & 3;
            if (Partner(cell) >= 0) turns[Partner(cell)] = (turns[Partner(cell)] + 1) & 3;
            PuzzleSite.Moved();
            Sfx.Play(Sfx.Gear);
            PlayerInput.Rumble(0.2f, 0.2f, 0.08f);
            Refresh(true);
        }

        void Refresh(bool announce)
        {
            var masks = new int[shape.Length];
            for (int i = 0; i < shape.Length; i++) masks[i] = PipeMath.Turn(shape[i], turns[i]);
            bool[] live = PipeMath.Flow(width, depth, masks, sourceCell, sourceSide);
            for (int i = 0; i < pipes.Length; i++)
                foreach (var r in pipes[i]) Paint(r, live[i]);

            bool leaking = false;
            foreach (var o in outlets) leaking |= o.drain && live[o.cell] && (masks[o.cell] & o.side) != 0;
            foreach (var o in outlets)
            {
                bool now = live[o.cell] && (masks[o.cell] & o.side) != 0 && (o.drain || !leaking);
                if (o.leak != null)
                {
                    if (now && !o.leak.isEmitting) o.leak.Play();
                    if (!now && o.leak.isEmitting) o.leak.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
                if (announce && now && !o.Live && o.drain)
                {
                    Sfx.Play(Sfx.Hurt, 0.5f);
                    o.Live = now;
                    foreach (var r in o.run) Paint(r, true);
                    continue;
                }
                bool woke = announce && now && !o.Live;
                o.Live = now;
                if (o.vent != null) o.vent.open = now;
                if (woke)
                {
                    Payoff.Show(o.opens, o.vent != null ? o.vent.transform : null, !o.Shown);
                    o.Shown = true;
                }
                else
                    foreach (var b in o.opens)
                        if (b.solid != now) b.Set(now);
                foreach (var r in o.run) Paint(r, now);
            }
        }
    }
}
