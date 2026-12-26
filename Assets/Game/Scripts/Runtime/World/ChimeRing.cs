using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// Chimes joined by wires. A spin beside a chime flips it, lit to dark or dark to lit, and flips every chime wired
    /// to it as well. When all are lit at once the <see cref="opens"/> blocks turn solid for good. The wires show the
    /// rule: those of the chime the hero stands beside glow, so what a strike there will flip can be seen before it;
    /// when a chime is struck its wires flash and every lamp that flipped swells for a moment.
    /// </summary>
    public class ChimeRing : MonoBehaviour, IPuzzle, IGuide
    {
        public Transform[] bells;
        public Renderer[] lamps;
        public Material litMat, offMat;
        public bool[] lit;       // which chimes are lit; the builder sets how they start
        public int[] wires;      // pairs of chimes joined by a wire
        public Transform[] cables = new Transform[0]; // the cable of each wire, in the order of the pairs
        public Material cableLive, cableDry;
        public PhaseBlock[] opens = new PhaseBlock[0];
        public float radius = 0.5f;

        public bool Solved { get; private set; }
        /// <summary>The chime the hero stands in reach of, or -1.</summary>
        public int Beside { get; private set; } = -1;

        const float FlashTime = 0.8f, SwellTime = 0.3f;

        bool[] wasHit;
        Renderer[][] cableParts;
        float[] flash; // for each cable, the seconds its flash has left
        float[] swell; // for each lamp, the seconds its swell has left
        Vector3[] lampSize;

        void Start()
        {
            wasHit = new bool[bells.Length];
            swell = new float[lamps.Length];
            lampSize = System.Array.ConvertAll(lamps, l => l.transform.localScale);
            flash = new float[cables.Length];
            cableParts = System.Array.ConvertAll(cables, c => c.GetComponentsInChildren<Renderer>());
            Show();
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Paused) return;
            var player = gm.player;
            Beside = -1;
            for (int i = 0; i < bells.Length; i++)
            {
                bool inReach = gm.Started && Vector3.Distance(player.transform.position + Vector3.up * 0.5f, bells[i].position + Vector3.up * 0.7f) < player.tuning.spinRadius + radius;
                if (inReach) Beside = i;
                bool hit = inReach && player.Spinning && !Solved;
                bool fresh = hit && !wasHit[i];
                wasHit[i] = hit;
                if (fresh) Strike(i);
            }
            for (int k = 0; k < cableParts.Length; k++)
            {
                flash[k] = Mathf.Max(0f, flash[k] - Time.deltaTime);
                Material want = Glows(k) ? cableLive : cableDry;
                foreach (var r in cableParts[k])
                    if (r.sharedMaterial != want) r.sharedMaterial = want;
            }
            for (int i = 0; i < lamps.Length; i++)
            {
                if (swell[i] <= 0f) continue;
                swell[i] = Mathf.Max(0f, swell[i] - Time.deltaTime);
                lamps[i].transform.localScale = lampSize[i] * (1f + 0.3f * swell[i] / SwellTime);
            }
        }

        /// <summary>Whether a wire glows: it joins the chime the hero stands beside, it was struck a moment ago, or all is done.</summary>
        public bool Glows(int wire) =>
            Solved || flash != null && flash[wire] > 0f || Beside >= 0 && (wires[2 * wire] == Beside || wires[2 * wire + 1] == Beside);

        /// <summary>The chimes a strike at one flips, as bits: itself and every chime wired to it.</summary>
        public int Flips(int bell)
        {
            int flips = 1 << bell;
            for (int k = 0; k < wires.Length; k += 2)
            {
                if (wires[k] == bell) flips |= 1 << wires[k + 1];
                else if (wires[k + 1] == bell) flips |= 1 << wires[k];
            }
            return flips;
        }

        /// <summary>
        /// The chime to strike next. Strikes can come in any order and two at one chime undo each other, so a way to
        /// light them all is a set of chimes: the smallest such set is found by trying every set, and the nearest
        /// chime of it is the one shown.
        /// </summary>
        public bool Next(Vector3 hero, out Vector3 at, out Vector3 push)
        {
            at = push = Vector3.zero;
            int n = bells.Length, all = (1 << n) - 1, now = 0, best = 0, fewest = int.MaxValue;
            for (int i = 0; i < n; i++)
                if (lit[i]) now |= 1 << i;
            for (int set = 1; set <= all; set++)
            {
                int state = now, count = 0;
                for (int i = 0; i < n; i++)
                    if ((set >> i & 1) != 0)
                    {
                        state ^= Flips(i);
                        count++;
                    }
                if (state == all && count < fewest)
                {
                    best = set;
                    fewest = count;
                }
            }
            int pick = -1;
            for (int i = 0; i < n; i++)
                if ((best >> i & 1) != 0 && (pick < 0 || (bells[i].position - hero).sqrMagnitude < (bells[pick].position - hero).sqrMagnitude)) pick = i;
            if (pick < 0) return false;
            at = bells[pick].position + Vector3.up * 2f;
            return true;
        }

        public void Strike(int bell)
        {
            if (Solved) return;
            PuzzleSite.Moved();
            int flips = Flips(bell);
            for (int i = 0; i < lit.Length; i++)
                if ((flips >> i & 1) != 0) lit[i] = !lit[i];
            Show();
            if (flash != null)
            {
                for (int k = 0; k < flash.Length; k++)
                    if (wires[2 * k] == bell || wires[2 * k + 1] == bell) flash[k] = FlashTime;
                for (int i = 0; i < swell.Length; i++)
                    if ((flips >> i & 1) != 0) swell[i] = SwellTime;
            }
            Sfx.Play(Sfx.Bells[bell % Sfx.Bells.Length]);
            PlayerInput.Rumble(0.2f, 0.2f, 0.08f);
            if (System.Array.IndexOf(lit, false) >= 0) return;
            Solved = true;
            Payoff.Show(opens);
        }

        void Show()
        {
            for (int i = 0; i < lamps.Length; i++) lamps[i].sharedMaterial = lit[i] ? litMat : offMat;
        }
    }
}
