using UnityEngine;

namespace TinkerTrek
{
    /// <summary>Arms that sweep round a hub just above the ground. Jump them; a touch sends the hero back to the checkpoint.</summary>
    public class Sweeper : MonoBehaviour
    {
        public Transform rotor;
        public int arms = 2;
        public float length = 4.5f;
        public float speed = 60f;       // degrees per second
        public float armTop = 0.7f;     // feet above this are clear
        public float halfWidth = 0.2f;
        public float hubRadius = 1f;

        void Update()
        {
            rotor.Rotate(0f, speed * Time.deltaTime, 0f, Space.World);
            var gm = GameManager.Instance;
            if (gm == null || !gm.Started || gm.Won || gm.Paused || gm.player.Frozen) return;

            Vector3 d = gm.player.transform.position - transform.position;
            if (d.y > armTop || d.y < -1.2f) return;
            Vector3 flat = new Vector3(d.x, 0f, d.z);
            float r = flat.magnitude;
            if (r > length + 0.3f || r < hubRadius) return;
            for (int i = 0; i < arms; i++)
            {
                Vector3 dir = rotor.rotation * Quaternion.Euler(0f, i * 360f / arms, 0f) * Vector3.forward;
                float along = Vector3.Dot(flat, dir);
                if (along > 0f && (flat - dir * along).magnitude < halfWidth + 0.3f)
                {
                    gm.Hurt();
                    return;
                }
            }
        }
    }
}
