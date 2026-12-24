using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A spring pad: landing on it throws the hero up to <see cref="height"/> metres. Sits at the pad's surface.</summary>
    public class BouncePad : MonoBehaviour
    {
        public float height = 6f;
        public float radius = 1f;
        public Transform cap;
        public float stretch = 3f; // how far the cap springs up, as a share of its height

        Vector3 capScale;
        float squash;

        void Start()
        {
            if (cap != null) capScale = cap.localScale;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 3f);
            if (cap != null) cap.localScale = new Vector3(capScale.x, capScale.y * (1f + stretch * squash), capScale.z);

            var player = gm.player;
            if (gm.Paused || player.Frozen || player.Velocity.y > 0.01f) return;
            Vector3 d = player.transform.position - transform.position;
            if (Mathf.Abs(d.y) > 0.3f || new Vector2(d.x, d.z).magnitude > radius) return;
            player.Launch(height);
            squash = 1f;
            PlayerInput.Rumble(0.3f, 0.5f, 0.12f);
        }
    }
}
