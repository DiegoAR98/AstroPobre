using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A slab that shakes when stood on, drops away, and comes back a little later. Sits at the walkable top.</summary>
    public class CrumblePlatform : MonoBehaviour
    {
        public float delay = 0.8f;
        public float respawn = 3f;
        public Vector2 half = new Vector2(1.3f, 1.3f);

        enum State { Idle, Shaking, Falling }
        State state;
        Vector3 home;
        float timer, fall;
        Collider body;

        void Start()
        {
            home = transform.position;
            body = GetComponentInChildren<Collider>();
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            timer += Time.deltaTime;
            switch (state)
            {
                case State.Idle:
                    var player = gm.player;
                    Vector3 d = player.transform.position - home;
                    if (player.Grounded && Mathf.Abs(d.y) < 0.25f && Mathf.Abs(d.x) < half.x + 0.2f && Mathf.Abs(d.z) < half.y + 0.2f)
                    {
                        state = State.Shaking;
                        timer = 0f;
                    }
                    break;
                case State.Shaking:
                    transform.position = home + new Vector3(Mathf.Sin(timer * 70f), 0f, Mathf.Cos(timer * 57f)) * 0.03f;
                    if (timer >= delay)
                    {
                        state = State.Falling;
                        timer = fall = 0f;
                        body.enabled = false;
                    }
                    break;
                case State.Falling:
                    fall += 25f * Time.deltaTime;
                    transform.position += Vector3.down * (fall * Time.deltaTime);
                    if (timer >= respawn)
                    {
                        transform.position = home;
                        body.enabled = true;
                        state = State.Idle;
                    }
                    break;
            }
        }
    }
}
