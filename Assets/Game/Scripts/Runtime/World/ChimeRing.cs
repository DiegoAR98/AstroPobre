using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// Chimes joined by wires. A spin beside a chime flips it, lit to dark or dark to lit, and flips every chime wired
    /// to it as well. When all are lit at once the <see cref="opens"/> blocks turn solid for good.
    /// </summary>
    public class ChimeRing : MonoBehaviour
    {
        public Transform[] bells;
        public Renderer[] lamps;
        public Material litMat, offMat;
        public bool[] lit;       // which chimes are lit; the builder sets how they start
        public int[] wires;      // pairs of chimes joined by a wire
        public PhaseBlock[] opens = new PhaseBlock[0];
        public float radius = 0.5f;

        public bool Solved { get; private set; }

        bool[] wasHit;

        void Start()
        {
            wasHit = new bool[bells.Length];
            Show();
        }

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
                if (fresh) Strike(i);
            }
        }

        public void Strike(int bell)
        {
            if (Solved) return;
            lit[bell] = !lit[bell];
            for (int k = 0; k < wires.Length; k += 2)
            {
                if (wires[k] == bell) lit[wires[k + 1]] = !lit[wires[k + 1]];
                else if (wires[k + 1] == bell) lit[wires[k]] = !lit[wires[k]];
            }
            Show();
            Sfx.Play(Sfx.Gear);
            PlayerInput.Rumble(0.2f, 0.2f, 0.08f);
            if (System.Array.IndexOf(lit, false) >= 0) return;
            Solved = true;
            foreach (var b in opens) b.Set(true);
            Sfx.Play(Sfx.Checkpoint);
            PlayerInput.Rumble(0.5f, 0.5f, 0.2f);
        }

        void Show()
        {
            for (int i = 0; i < lamps.Length; i++) lamps[i].sharedMaterial = lit[i] ? litMat : offMat;
        }
    }
}
