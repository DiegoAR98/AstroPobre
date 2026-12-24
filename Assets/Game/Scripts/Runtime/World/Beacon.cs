using UnityEngine;

namespace TinkerTrek
{
    /// <summary>The goal. With all power cells in hand, walking up to it lights it and wins the level.</summary>
    public class Beacon : MonoBehaviour
    {
        public float radius = 2.2f;
        public Light glow;
        public Renderer lamp;
        public Color lampEmission = new Color(1f, 0.75f, 0.3f) * 8f;
        public ParticleSystem fireworks;

        bool lit;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (lit)
            {
                if (glow) glow.intensity = Mathf.Lerp(glow.intensity, 14f + Mathf.Sin(Time.time * 5f) * 3f, 4f * Time.deltaTime);
                return;
            }
            if (!gm.Started || gm.Paused) return;
            if (Vector3.Distance(gm.player.transform.position, transform.position) < radius && gm.TryWin())
            {
                lit = true;
                if (fireworks) fireworks.Play();
                if (lamp != null)
                {
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_EmissionColor", lampEmission);
                    lamp.SetPropertyBlock(block);
                }
            }
        }
    }
}
