using System.Collections.Generic;
using UnityEngine;

namespace TinkerTrek
{
    /// <summary>The rules of the light yard, with no scene access. Directions are 0 north (+z), 1 east (+x), 2 south, 3 west.</summary>
    public static class BeamMath
    {
        public const int Empty = 0, Mirror = 1, Prism = 2, Crystal = 3, Alarm = 4;

        /// <summary>
        /// The way a beam leaves a mirror. A mirror of lean 0 runs from south-west to north-east, so it turns
        /// an eastward beam north; one of lean 1 runs from north-west to south-east and turns it south.
        /// </summary>
        public static int Reflect(int dir, int lean) => lean == 0 ? dir ^ 1 : 3 - dir;

        public static Vector2Int Step(int dir) => dir == 0 ? new Vector2Int(0, 1) : dir == 1 ? new Vector2Int(1, 0) : dir == 2 ? new Vector2Int(0, -1) : new Vector2Int(-1, 0);

        /// <summary>
        /// Follows the light from the lamp. The beam enters <paramref name="sourceCell"/> travelling in <paramref name="sourceDir"/>.
        /// A mirror turns it, a prism lets it through and also turns a copy of it, and a crystal or an alarm lamp
        /// stops it. Returns the squares the light enters (index z * width + x). Each stretch of beam is added to
        /// <paramref name="segments"/> as (from x, from z, to x, to z) in squares.
        /// </summary>
        public static bool[] Trace(int width, int depth, int[] kind, int[] lean, int sourceCell, int sourceDir, List<Vector4> segments = null)
        {
            var lit = new bool[kind.Length];
            var seen = new bool[kind.Length * 4];
            var todo = new Stack<int>(); // square * 4 + direction: a beam about to enter that square
            todo.Push(sourceCell * 4 + sourceDir);
            while (todo.Count > 0)
            {
                int state = todo.Pop(), dir = state & 3;
                int x = (state >> 2) % width, z = (state >> 2) / width;
                Vector2Int step = Step(dir);
                var from = new Vector2(x - step.x, z - step.y);
                Vector2 to;
                while (true)
                {
                    if (x < 0 || z < 0 || x >= width || z >= depth)
                    {
                        to = new Vector2(x - step.x * 0.2f, z - step.y * 0.2f); // out over the edge of the yard
                        break;
                    }
                    int cell = z * width + x;
                    to = new Vector2(x, z);
                    if (seen[cell * 4 + dir]) break;
                    seen[cell * 4 + dir] = true;
                    lit[cell] = true;
                    int k = kind[cell];
                    if (k == Crystal || k == Alarm) break;
                    if (k == Mirror || k == Prism)
                    {
                        int turned = Reflect(dir, lean[cell]);
                        Vector2Int go = Step(turned);
                        int nx = x + go.x, nz = z + go.y;
                        if (nx >= 0 && nz >= 0 && nx < width && nz < depth) todo.Push((nz * width + nx) * 4 + turned);
                        else segments?.Add(new Vector4(x, z, x + go.x * 0.8f, z + go.y * 0.8f));
                        if (k == Mirror) break;
                    }
                    x += step.x;
                    z += step.y;
                }
                segments?.Add(new Vector4(from.x, from.y, to.x, to.y));
            }
            return lit;
        }
    }

    /// <summary>
    /// A yard of light: a lamp shines a beam across squares that hold mirrors, prisms, crystals and alarm lamps.
    /// A spin beside a mirror turns it to its other lean. A goal is met while every one of its crystals is lit and no
    /// alarm lamp is: then its blocks are solid, its vent blows and its lifts run. As in the pipe yards, a
    /// <see cref="locked"/> mirror is rusted and never turns, and mirrors joined by <see cref="link"/> turn together.
    /// </summary>
    public class BeamGrid : MonoBehaviour, IPuzzle, IGuide
    {
        [System.Serializable]
        public class Goal
        {
            public int[] crystals = new int[0];
            public PhaseBlock[] opens = new PhaseBlock[0];
            public SteamVent vent;
            public MovingPlatform[] lifts = new MovingPlatform[0];
            public bool Live { get; set; }
            public bool Shown { get; set; } // the camera has looked at what it wakes once: after that it only chimes
        }

        public int width = 3, depth = 3;
        public float pitch = 2.6f;           // square (x, z) lies at this object's position + (x, 0, z) * pitch
        public float beamHeight = 1f;
        public int[] kind;                   // what stands on each square: see BeamMath
        public int[] lean;                   // the lean of each mirror and prism
        public bool[] locked = new bool[0];
        public int[] link = new int[0];
        public Transform[] turners;          // the part of each mirror that turns; null on other squares
        public Renderer[] glow;              // the crystal or alarm lamp on each square; null on other squares
        public Material crystalOn, crystalOff, alarmOn, alarmOff, beamMat;
        public int sourceCell, sourceDir;
        public Goal[] goals = new Goal[0];
        public float reach = 0.7f;           // added to the reach of the spin

        public bool Overloaded { get; private set; }

        /// <summary>Every goal of the yard is met.</summary>
        public bool Solved
        {
            get
            {
                foreach (var g in goals)
                    if (!g.Live) return false;
                return goals.Length > 0;
            }
        }

        readonly List<LineRenderer> beams = new List<LineRenderer>();
        readonly List<Vector4> segments = new List<Vector4>();
        bool wasSpinning;
        // For a stuck player: the mirrors still to turn, worked out again only when one has turned
        readonly List<int> toTurn = new List<int>();
        int plannedFor = -1;

        static Quaternion Facing(int lean) => Quaternion.Euler(0f, lean == 0 ? -45f : 45f, 0f);

        void Start()
        {
            for (int i = 0; i < turners.Length; i++)
                if (turners[i] != null) turners[i].localRotation = Facing(lean[i]);
            Refresh(false);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Paused) return;
            for (int i = 0; i < turners.Length; i++)
                if (turners[i] != null) turners[i].localRotation = Quaternion.RotateTowards(turners[i].localRotation, Facing(lean[i]), 540f * Time.deltaTime);

            var player = gm.player;
            bool spin = gm.Started && player.Spinning;
            if (spin && !wasSpinning)
            {
                // The nearest mirror within reach, so that one spin between two mirrors turns only one
                int best = -1;
                float bestDistance = player.tuning.spinRadius + reach;
                for (int i = 0; i < kind.Length; i++)
                {
                    if (kind[i] != BeamMath.Mirror) continue;
                    Vector3 d = player.transform.position - Centre(i);
                    float flat = new Vector2(d.x, d.z).magnitude;
                    if (Mathf.Abs(d.y) < 1.2f && flat < bestDistance)
                    {
                        best = i;
                        bestDistance = flat;
                    }
                }
                if (best >= 0) Turn(best);
            }
            wasSpinning = spin;
        }

        public Vector3 Centre(int cell) => transform.position + new Vector3(cell % width, 0f, cell / width) * pitch;
        public bool Locked(int cell) => cell < locked.Length && locked[cell];
        public int Partner(int cell) => cell < link.Length ? link[cell] : -1;
        public bool Lit(int cell) => lit != null && lit[cell];

        bool[] lit;

        public void Turn(int cell)
        {
            if (Locked(cell))
            {
                Sfx.Play(Sfx.Land, 0.5f);
                return;
            }
            lean[cell] ^= 1;
            if (Partner(cell) >= 0) lean[Partner(cell)] ^= 1;
            PuzzleSite.Moved();
            Sfx.Play(Sfx.Gear);
            PlayerInput.Rumble(0.2f, 0.2f, 0.08f);
            Refresh(true);
        }

        /// <summary>Whether mirrors leaning like this meet every goal: all its crystals lit and no alarm lamp struck.</summary>
        bool Meets(int[] leans, out bool alarm)
        {
            bool[] reached = BeamMath.Trace(width, depth, kind, leans, sourceCell, sourceDir);
            alarm = false;
            bool all = goals.Length > 0;
            for (int i = 0; i < kind.Length; i++) alarm |= kind[i] == BeamMath.Alarm && reached[i];
            foreach (var g in goals)
                foreach (int c in g.crystals) all &= reached[c];
            return all && !alarm;
        }

        void Flip(int[] leans, int cell)
        {
            leans[cell] ^= 1;
            if (Partner(cell) >= 0) leans[Partner(cell)] ^= 1;
        }

        /// <summary>
        /// The mirror to turn next. A mirror leans one of two ways, so an answer is a set of mirrors to turn: the
        /// smallest is found by trying every set. Of its mirrors, those whose turn would send the beam into an alarm
        /// lamp wait while another can go first; the nearest of the rest is shown.
        /// </summary>
        public bool Next(Vector3 hero, out Vector3 at, out Vector3 push)
        {
            at = push = Vector3.zero;
            int key = 0;
            for (int i = 0; i < lean.Length; i++) key |= lean[i] << i;
            if (key != plannedFor)
            {
                plannedFor = key;
                toTurn.Clear();
                var free = new List<int>(); // a pair of twins is turned by its first mirror
                for (int i = 0; i < kind.Length; i++)
                    if (kind[i] == BeamMath.Mirror && !Locked(i) && (Partner(i) < 0 || Partner(i) > i)) free.Add(i);
                var trial = (int[])lean.Clone();
                int best = 0, fewest = int.MaxValue;
                for (int set = 1; set < 1 << free.Count; set++)
                {
                    int count = 0;
                    for (int k = 0; k < free.Count; k++)
                        if ((set >> k & 1) != 0) count++;
                    if (count >= fewest) continue;
                    for (int k = 0; k < free.Count; k++)
                        if ((set >> k & 1) != 0) Flip(trial, free[k]);
                    if (Meets(trial, out _))
                    {
                        best = set;
                        fewest = count;
                    }
                    for (int k = 0; k < free.Count; k++)
                        if ((set >> k & 1) != 0) Flip(trial, free[k]);
                }
                var alarming = new List<int>();
                for (int k = 0; k < free.Count; k++)
                {
                    if ((best >> k & 1) == 0) continue;
                    Flip(trial, free[k]);
                    Meets(trial, out bool alarm);
                    Flip(trial, free[k]);
                    (alarm ? alarming : toTurn).Add(free[k]);
                }
                if (toTurn.Count == 0) toTurn.AddRange(alarming);
            }
            int pick = -1;
            foreach (int cell in toTurn)
                for (int c = cell; c >= 0; c = c == cell ? Partner(cell) : -1)
                    if (pick < 0 || (Centre(c) - hero).sqrMagnitude < (Centre(pick) - hero).sqrMagnitude) pick = c;
            if (pick < 0) return false;
            at = Centre(pick) + Vector3.up * 1.5f;
            return true;
        }

        void Refresh(bool announce)
        {
            segments.Clear();
            lit = BeamMath.Trace(width, depth, kind, lean, sourceCell, sourceDir, segments);

            for (int i = 0; i < segments.Count; i++)
            {
                if (i == beams.Count)
                {
                    var line = new GameObject("Beam").AddComponent<LineRenderer>();
                    line.transform.SetParent(transform, false);
                    line.sharedMaterial = beamMat;
                    line.useWorldSpace = false;
                    line.positionCount = 2;
                    line.startWidth = line.endWidth = 0.3f;
                    line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    line.receiveShadows = false;
                    beams.Add(line);
                }
                Vector4 s = segments[i];
                beams[i].enabled = true;
                beams[i].SetPosition(0, new Vector3(s.x * pitch, beamHeight, s.y * pitch));
                beams[i].SetPosition(1, new Vector3(s.z * pitch, beamHeight, s.w * pitch));
            }
            for (int i = segments.Count; i < beams.Count; i++) beams[i].enabled = false;

            bool overload = false;
            for (int i = 0; i < kind.Length; i++)
            {
                if (glow[i] == null) continue;
                if (kind[i] == BeamMath.Alarm)
                {
                    overload |= lit[i];
                    glow[i].sharedMaterial = lit[i] ? alarmOn : alarmOff;
                }
                else glow[i].sharedMaterial = lit[i] ? crystalOn : crystalOff;
            }
            if (announce && overload && !Overloaded)
            {
                Sfx.Play(Sfx.Hurt, 0.5f);
                var gm = GameManager.Instance;
                if (gm != null && gm.cam) gm.cam.Shake(0.15f);
            }
            Overloaded = overload;

            foreach (var g in goals)
            {
                bool now = !overload;
                foreach (int c in g.crystals) now &= lit[c];
                bool woke = announce && now && !g.Live;
                g.Live = now;
                if (g.vent != null) g.vent.open = now;
                foreach (var l in g.lifts) l.running = now;
                if (woke)
                {
                    Payoff.Show(g.opens, g.lifts.Length > 0 ? g.lifts[0].transform : g.vent != null ? g.vent.transform : null, !g.Shown);
                    g.Shown = true;
                }
                else
                    foreach (var b in g.opens)
                        if (b.solid != now) b.Set(now);
            }
        }
    }
}
