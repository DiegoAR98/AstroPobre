using UnityEngine;

namespace TinkerTrek
{
    /// <summary>A belt: carries the hero along while they stand on it. Sits at the centre of the belt's surface.</summary>
    [DefaultExecutionOrder(-50)]
    public class Conveyor : MonoBehaviour
    {
        public Vector3 velocity = new Vector3(0f, 0f, 2.5f); // world space
        public Vector2 half = new Vector2(1.5f, 6f);         // half width (x) and half length (z)
        public Renderer arrows;                               // its texture slides with the belt

        float slide;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Paused) return;
            if (arrows != null)
            {
                slide = Mathf.Repeat(slide + velocity.magnitude * Time.deltaTime * 0.5f, 1f);
                var block = new MaterialPropertyBlock();
                arrows.GetPropertyBlock(block);
                block.SetVector("_BaseMap_ST", new Vector4(1f, arrows.transform.lossyScale.y * 0.5f, 0f, -slide));
                arrows.SetPropertyBlock(block);
            }
            var player = gm.player;
            Vector3 d = player.transform.position - transform.position;
            if (player.Grounded && Mathf.Abs(d.y) < 0.3f && Mathf.Abs(d.x) < half.x && Mathf.Abs(d.z) < half.y) player.Belt = velocity;
        }
    }
}
