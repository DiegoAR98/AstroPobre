using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// Bells to ring with a spin, in the order of the <see cref="bells"/> array. Each right bell lights up;
    /// a wrong one puts them all out. The full run makes the <see cref="opens"/> blocks solid for good.
    /// </summary>
    public class BellLock : MonoBehaviour
    {
        public Transform[] bells;
        public Renderer[] lamps;
        public Material litMat, offMat;
        public PhaseBlock[] opens = new PhaseBlock[0];
        public float radius = 0.5f;

        public int Progress { get; private set; }
        public bool Solved { get; private set; }

        bool[] wasHit;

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
                if (!fresh || i < Progress) continue; // a bell already lit just rings

                if (i == Progress)
                {
                    lamps[i].sharedMaterial = litMat;
                    Progress++;
                    Sfx.Play(Sfx.Gear);
                    if (Progress < bells.Length) continue;
                    Solved = true;
                    foreach (var b in opens) b.Set(true);
                    Sfx.Play(Sfx.Checkpoint);
                    PlayerInput.Rumble(0.5f, 0.5f, 0.2f);
                }
                else
                {
                    Progress = 0;
                    foreach (var l in lamps) l.sharedMaterial = offMat;
                    Sfx.Play(Sfx.Hurt, 0.5f);
                    if (gm.cam) gm.cam.Shake(0.2f);
                }
            }
        }
    }
}
