using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A burner that fires in beats along its forward axis. It sputters before each burst; the flame costs a heart.</summary>
    public class FlameJet : MonoBehaviour
    {
        public float length = 3f;
        public float radius = 0.55f;
        public float period = 3f;
        public float onSeconds = 1.1f;
        public float phase;
        public ParticleSystem flame, sputter;
        public LineRenderer bolt; // an arc drawn as a jagged line in place of the flame; its points lie along z in its own space

        float Clock => Mathf.Repeat(Time.time + phase * period, period);
        public bool On => Clock < onSeconds;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            bool on = On, warn = !on && Clock > period - 0.6f;
            Set(flame, on);
            Set(sputter, warn);
            if (bolt != null)
            {
                bolt.enabled = on;
                // A new jagged path each frame, pinned at both coils
                int last = bolt.positionCount - 1;
                for (int i = 0; on && i <= last; i++)
                {
                    Vector3 jitter = i == 0 || i == last ? Vector3.zero : (Vector3)Random.insideUnitCircle * 0.22f;
                    bolt.SetPosition(i, jitter + Vector3.forward * (length * i / last));
                }
            }
            if (!on || !gm.Started || gm.Won || gm.Paused || gm.player.Frozen) return;
            Vector3 p = gm.player.transform.position + Vector3.up * 0.5f - transform.position;
            float along = Mathf.Clamp(Vector3.Dot(p, transform.forward), 0f, length);
            if ((p - transform.forward * along).magnitude < radius + 0.3f) gm.Hurt();
        }

        static void Set(ParticleSystem ps, bool on)
        {
            if (ps == null) return;
            if (on && !ps.isEmitting) ps.Play();
            if (!on && ps.isEmitting) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
