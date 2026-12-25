using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A valve wheel: a spin beside it opens or shuts its vent. Sits at the middle of the wheel.</summary>
    public class Valve : MonoBehaviour
    {
        public SteamVent vent;
        public Transform wheel;     // turns a quarter with each change
        public float reach = 0.4f;  // added to the reach of the spin

        float readyAt, angle;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Paused) return;
            var player = gm.player;
            if (gm.Started && player.Spinning && Time.time >= readyAt
                && Vector3.Distance(player.transform.position + Vector3.up * 0.5f, transform.position) < player.tuning.spinRadius + reach)
            {
                vent.open = !vent.open;
                PuzzleSite.Moved();
                readyAt = Time.time + 0.8f; // one change for each spin, and none while the wheel still turns
                Sfx.Play(Sfx.Gear);
                PlayerInput.Rumble(0.3f, 0.3f, 0.1f);
            }
            angle = Mathf.MoveTowards(angle, vent.open ? 0f : 90f, 270f * Time.deltaTime);
            if (wheel != null) wheel.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
