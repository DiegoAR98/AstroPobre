using UnityEngine;

namespace TinkerTrek
{
    /// <summary>Shows a line of advice at the bottom of the screen while the hero is near.</summary>
    public class HintZone : MonoBehaviour
    {
        [TextArea] public string text;
        public float radius = 4f;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.hud == null) return;
            bool inside = gm.Started && !gm.Won && Vector3.Distance(gm.player.transform.position, transform.position) < radius;
            gm.hud.Tip(this, inside ? text : null);
        }
    }
}
