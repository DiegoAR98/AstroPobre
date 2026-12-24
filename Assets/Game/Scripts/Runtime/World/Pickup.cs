using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A gear or a power cell. Spins, bobs, drifts to the hero when close, and is collected by distance.</summary>
    public class Pickup : MonoBehaviour
    {
        public bool isCell;
        public float collectRadius = 0.9f;
        public float magnetRadius = 2.2f;
        public ParticleSystem burst;

        Vector3 home;
        float seed;
        bool taken;

        void Start()
        {
            home = transform.position;
            seed = home.x * 0.37f + home.z * 0.53f;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (taken || gm == null) return;

            transform.Rotate(0f, (isCell ? 90f : 180f) * Time.deltaTime, 0f, Space.World);
            Vector3 rest = home + Vector3.up * (Mathf.Sin(Time.time * 2f + seed) * 0.12f);

            Vector3 target = gm.player.transform.position + Vector3.up * 0.5f;
            float d = Vector3.Distance(transform.position, target);
            if (d < collectRadius)
            {
                taken = true;
                if (isCell) gm.AddCell(); else gm.AddGear();
                if (burst != null)
                {
                    burst.transform.SetParent(null, true);
                    burst.Play();
                    Destroy(burst.gameObject, 2f);
                }
                Destroy(gameObject);
                return;
            }
            transform.position = d < magnetRadius && gm.Started
                ? Vector3.MoveTowards(transform.position, target, (magnetRadius - d + 1f) * 7f * Time.deltaTime)
                : Vector3.Lerp(transform.position, rest, 6f * Time.deltaTime);
        }
    }
}
