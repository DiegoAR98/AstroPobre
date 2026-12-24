using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A lamp post that becomes the respawn point when the hero walks up to it.</summary>
    public class Checkpoint : MonoBehaviour
    {
        public float radius = 1.8f;
        public Renderer lamp;
        public Color litColor = new Color(0.3f, 1f, 0.8f) * 4f;

        bool lit;

        void Update()
        {
            var gm = GameManager.Instance;
            if (lit || gm == null || !gm.Started) return;
            if (Vector3.Distance(gm.player.transform.position, transform.position) > radius) return;
            lit = true;
            gm.SetCheckpoint(transform.position + transform.forward * 0.9f + Vector3.up * 0.05f, transform.rotation);
            Sfx.Play(Sfx.Checkpoint);
            if (lamp != null)
            {
                var block = new MaterialPropertyBlock();
                block.SetColor("_EmissionColor", litColor);
                block.SetColor("_BaseColor", new Color(0.6f, 1f, 0.9f));
                lamp.SetPropertyBlock(block);
            }
        }
    }
}
