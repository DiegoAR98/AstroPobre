using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A pool of molten slag: standing in it costs a heart.</summary>
    public class HurtZone : MonoBehaviour
    {
        public float radius = 1.5f;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.Started || gm.Won || gm.Paused || gm.player.Frozen) return;
            Vector3 d = gm.player.transform.position - transform.position;
            if (Mathf.Abs(d.y) < 0.35f && new Vector2(d.x, d.z).magnitude < radius) gm.Hurt();
        }
    }
}
