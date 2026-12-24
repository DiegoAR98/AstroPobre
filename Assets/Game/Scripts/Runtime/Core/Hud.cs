using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TinkerTrek
{
    /// <summary>Counters, the title card, the win card and the respawn fade. The builder wires the fields.</summary>
    public class Hud : MonoBehaviour
    {
        public Text gears, cells, hint;
        public GameObject title, win;
        public Text winDetail;
        public Image fade;
        public Image hoverBar;

        int shownGears = -1, shownCells = -1;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.Gears != shownGears)
            {
                shownGears = gm.Gears;
                gears.text = shownGears + " / " + gm.GearsTotal;
            }
            if (gm.Cells != shownCells)
            {
                shownCells = gm.Cells;
                cells.text = shownCells + " / " + gm.cellsNeeded;
                hint.text = shownCells >= gm.cellsNeeded ? "Take the power cells to the beacon!" : "";
            }
            if (hoverBar != null)
            {
                hoverBar.fillAmount = gm.player.HoverLeft01;
                hoverBar.enabled = !gm.player.Grounded;
            }
        }

        public void ShowTitle(bool on) => title.SetActive(on);

        public void ShowWin(bool on)
        {
            var gm = GameManager.Instance;
            if (on && gm != null)
            {
                int s = Mathf.RoundToInt(gm.PlayTime);
                winDetail.text = "Gears " + gm.Gears + " / " + gm.GearsTotal + "     Time " + (s / 60) + ":" + (s % 60).ToString("00");
            }
            win.SetActive(on);
        }

        public IEnumerator Fade(float to, float seconds)
        {
            float from = fade.color.a;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                fade.color = new Color(0.05f, 0.04f, 0.08f, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            fade.color = new Color(0.05f, 0.04f, 0.08f, to);
        }
    }
}
