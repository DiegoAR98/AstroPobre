using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// A floor plate. Stepping onto it makes the <see cref="on"/> blocks solid and the <see cref="off"/> blocks ghosts;
    /// stepping onto it again swaps them back. With <see cref="holdSeconds"/> set it is a timer instead:
    /// the blocks stay for that long, flash for the last two seconds and go.
    /// Plates that share blocks stay in step, because the state is read from the blocks.
    /// With <see cref="flip"/> every block in <see cref="on"/> changes state on its own at each press.
    /// </summary>
    public class Plate : MonoBehaviour
    {
        public PhaseBlock[] on = new PhaseBlock[0];
        public PhaseBlock[] off = new PhaseBlock[0];
        public float holdSeconds;
        public bool flip;
        public float radius = 0.9f;
        public Transform cap;

        bool inside;
        float until;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Paused) return;

            if (holdSeconds > 0f && on[0].solid)
            {
                float left = until - Time.time;
                if (left <= 0f) Set(false);
                else if (left < 2f)
                    foreach (var b in on) b.Flash(Mathf.Repeat(left * 5f, 1f) > 0.5f);
            }

            var p = gm.player;
            Vector3 d = p.transform.position - transform.position;
            bool now = gm.Started && !p.Frozen && p.Grounded && Mathf.Abs(d.y) < 0.4f && new Vector2(d.x, d.z).magnitude < radius;
            if (now && !inside)
            {
                if (holdSeconds > 0f)
                {
                    until = Time.time + holdSeconds;
                    Set(true);
                }
                else if (flip)
                    foreach (var b in on) b.Set(!b.solid);
                else Set(!on[0].solid);
                PuzzleSite.Moved();
                Sfx.Play(Sfx.Checkpoint, 0.7f);
                PlayerInput.Rumble(0.3f, 0.3f, 0.1f);
            }
            inside = now;
            if (cap != null)
                cap.localPosition = Vector3.MoveTowards(cap.localPosition, new Vector3(0f, now ? 0.01f : 0.06f, 0f), Time.deltaTime * 0.5f);
        }

        void Set(bool pressed)
        {
            foreach (var b in on) b.Set(pressed);
            foreach (var b in off) b.Set(!pressed);
        }
    }
}
