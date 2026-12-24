using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// A small enemy that waddles back and forth. Landing on it or spinning into it pops it;
    /// touching it any other way costs a heart. A spiked one can only be spun into.
    /// </summary>
    public class RustBug : MonoBehaviour
    {
        public Vector3 patrolOffset = new Vector3(4f, 0f, 0f);
        public float speed = 1.6f;
        public float radius = 0.45f;
        public bool spiked;
        public ParticleSystem burst;
        public Transform[] legs = new Transform[0]; // hips, in pairs from front to back: left, right

        Vector3 origin;
        Quaternion[] legRest;
        bool dead;

        void Start()
        {
            origin = transform.position;
            legRest = new Quaternion[legs.Length];
            for (int i = 0; i < legs.Length; i++) legRest[i] = legs[i].localRotation;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (dead || gm == null) return;

            float len = patrolOffset.magnitude;
            float k = len > 0.01f ? Mathf.PingPong(Time.time * speed / len, 1f) : 0f;
            float eased = k * k * (3f - 2f * k);
            Vector3 next = origin + patrolOffset * eased;
            Vector3 step = next - transform.position;
            step.y = 0f;
            if (step.sqrMagnitude > 0.000001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(step.normalized, Vector3.up), 8f * Time.deltaTime);
            transform.position = next;
            transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 9f) * 0.04f);
            // Waddle: rock from side to side with a little hop on each step
            float beat = Time.time * 9f + origin.x;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, Mathf.Sin(beat) * 7f);
            transform.position = next + Vector3.up * (Mathf.Abs(Mathf.Cos(beat)) * 0.05f);
            // Legs step in two groups of three, like an insect; a parked bug stands still
            float stride = speed > 0f && len > 0.01f ? 30f : 0f;
            for (int i = 0; i < legs.Length; i++)
                legs[i].localRotation = Quaternion.Euler(Mathf.Sin(beat + ((i / 2 + i) % 2) * Mathf.PI) * stride, 0f, 0f) * legRest[i];

            var player = gm.player;
            if (!gm.Started || gm.Won || gm.Paused || player.Frozen) return;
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
                bool fromAbove = !player.Knocked && player.Velocity.y < -0.5f && p.y > centre.y - 0.1f;
                if (fromAbove && !spiked) Pop(gm, true);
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
