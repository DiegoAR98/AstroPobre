using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// A vent that blows in bursts: while it blows, the hero standing on it is thrown up to <see cref="height"/> metres
    /// above it. A vent that is not <see cref="open"/> does nothing: a valve shut it, or no steam reaches it.
    /// </summary>
    public class SteamVent : MonoBehaviour
    {
        public float height = 5.5f;
        public float radius = 1f;
        public float period = 3f;
        public float onSeconds = 1.2f;
        public float phase;
        public bool open = true;
        public ParticleSystem steam;

        float shownHeight = -1f;

        public bool On => open && height > 0f && Mathf.Repeat(Time.time + phase * period, period) < onSeconds;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            bool on = On;
            if (steam != null)
            {
                if (shownHeight != height)
                {
                    // The plume is as tall as the throw, so a stronger vent can be seen
                    shownHeight = height;
                    var main = steam.main;
                    main.startSpeed = new ParticleSystem.MinMaxCurve(height * 0.6f, height * 1.5f);
                }
                if (on && !steam.isEmitting) steam.Play();
                if (!on && steam.isEmitting) steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            var player = gm.player;
            if (!on || gm.Paused || player.Frozen || player.Velocity.y > 2f) return;
            Vector3 d = player.transform.position - transform.position;
            if (d.y < -0.2f || d.y > 0.5f || new Vector2(d.x, d.z).magnitude > radius) return;
            // The same top wherever the steam catches the hero, so a vent that never stops throws no higher
            player.Launch(height - Mathf.Max(d.y, 0f));
            PlayerInput.Rumble(0.3f, 0.5f, 0.12f);
        }
    }
}
