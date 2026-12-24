using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// A small enemy that trundles back and forth. Landing on it or spinning into it pops it;
    /// touching it any other way sends the hero back to the checkpoint.
    /// </summary>
    public class RustBug : MonoBehaviour
    {
        public Vector3 patrolOffset = new Vector3(4f, 0f, 0f);
        public float speed = 1.6f;
        public float radius = 0.45f;
        public ParticleSystem burst;

        Vector3 origin;
        bool dead;

        void Start() => origin = transform.position;

        void Update()
        {
            var gm = GameManager.Instance;
            if (dead || gm == null) return;

            float len = patrolOffset.magnitude;
            float k = len > 0.01f ? Mathf.PingPong(Time.time * speed / len, 1f) : 0f;
            float eased = k * k * (3f - 2f * k);
            Vector3 next = origin + patrolOffset * eased;
            Vector3 step = next - transform.position;
            if (step.sqrMagnitude > 0.000001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(step.normalized, Vector3.up), 8f * Time.deltaTime);
            transform.position = next;
            transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 9f) * 0.04f);

            var player = gm.player;
            if (!gm.Started || gm.Won || player.Frozen) return;
            Vector3 p = player.transform.position;
            Vector3 centre = transform.position + Vector3.up * radius;
            Vector3 flat = new Vector3(p.x - centre.x, 0f, p.z - centre.z);

            if (player.Spinning && Vector3.Distance(p + Vector3.up * 0.5f, centre) < player.tuning.spinRadius + radius)
            {
                Pop(gm, false);
                return;
            }
            if (flat.magnitude < radius + 0.32f && p.y < centre.y + radius + 0.15f && p.y + 1f > transform.position.y)
            {
                bool fromAbove = player.Velocity.y < -0.5f && p.y > centre.y - 0.1f;
                if (fromAbove) Pop(gm, true);
                else gm.Hurt();
            }
        }

        void Pop(GameManager gm, bool bounce)
        {
            dead = true;
            if (bounce) gm.player.Bounce(); else Sfx.Play(Sfx.Stomp);
            gm.HitStop(0.05f);
            PlayerInput.Rumble(0.4f, 0.4f, 0.1f);
            if (gm.cam) gm.cam.Shake(0.3f);
            if (burst != null)
            {
                burst.transform.SetParent(null, true);
                burst.Play();
                Destroy(burst.gameObject, 2f);
            }
            Destroy(gameObject);
        }
    }
}
