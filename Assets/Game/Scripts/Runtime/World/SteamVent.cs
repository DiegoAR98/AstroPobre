using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A vent that blows in bursts: while it blows, the hero standing on it is thrown up to <see cref="height"/> metres.</summary>
    public class SteamVent : MonoBehaviour
    {
        public float height = 5.5f;
        public float radius = 1f;
        public float period = 3f;
        public float onSeconds = 1.2f;
        public float phase;
        public ParticleSystem steam;

        public bool On => Mathf.Repeat(Time.time + phase * period, period) < onSeconds;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            bool on = On;
            if (steam != null)
            {
                if (on && !steam.isEmitting) steam.Play();
                if (!on && steam.isEmitting) steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            var player = gm.player;
            if (!on || gm.Paused || player.Frozen || player.Velocity.y > 2f) return;
            Vector3 d = player.transform.position - transform.position;
            if (d.y < -0.2f || d.y > 1.2f || new Vector2(d.x, d.z).magnitude > radius) return;
            player.Launch(height);
            PlayerInput.Rumble(0.3f, 0.5f, 0.12f);
        }
    }
}
