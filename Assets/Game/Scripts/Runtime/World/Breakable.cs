using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A crate that a spin smashes open, letting out what it holds.</summary>
    public class Breakable : MonoBehaviour
    {
        public float radius = 0.9f;
        public GameObject contents;
        public ParticleSystem burst;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Paused) return;
            var player = gm.player;
            Vector3 centre = transform.position + Vector3.up * 0.7f;
            if (!player.Spinning || Vector3.Distance(player.transform.position + Vector3.up * 0.5f, centre) > player.tuning.spinRadius + radius) return;

            if (contents != null)
            {
                contents.transform.SetParent(transform.parent, true);
                contents.SetActive(true);
            }
            Sfx.Play(Sfx.Stomp);
            gm.HitStop(0.04f);
            PlayerInput.Rumble(0.4f, 0.4f, 0.1f);
            if (gm.cam) gm.cam.Shake(0.25f);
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
