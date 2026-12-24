using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TinkerTrek
{
    /// <summary>Counters, hearts, hints, the title, pause and win cards and the respawn fade. The builder wires the fields.</summary>
    public class Hud : MonoBehaviour
    {
        public Text gears, cells, hint;
        public GameObject title, win;
        public Text winDetail, levelLine, winNext;
        public Image fade;
        public Image hoverBar;
        public Image[] hearts;
        public Text tip;
        public GameObject pause;
        public Text[] pauseLines;

        static readonly string[] PauseNames = { "Resume", "Restart level", "Music", "Sound" };
        Object tipOwner;
        int shownHearts = -1;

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
            if (gm.Hearts != shownHearts && hearts != null)
            {
                shownHearts = gm.Hearts;
                for (int i = 0; i < hearts.Length; i++)
                    hearts[i].color = i < shownHearts ? new Color(1f, 0.32f, 0.3f) : new Color(0.1f, 0.08f, 0.14f, 0.45f);
            }
            if (hoverBar != null)
            {
                hoverBar.fillAmount = gm.player.HoverLeft01;
                hoverBar.enabled = !gm.player.Grounded;
            }
        }

        public void ShowTitle(bool on)
        {
            var gm = GameManager.Instance;
            if (on && gm != null && levelLine != null)
                levelLine.text = gm.levelCount > 1 ? "<   Level " + gm.level + ": " + gm.levelName + "   >" : "";
            title.SetActive(on);
        }

        /// <summary>A hint zone shows its line while the hero is inside it, and only clears its own.</summary>
        public void Tip(Object owner, string text)
        {
            if (tip == null) return;
            if (text != null)
            {
                tipOwner = owner;
                tip.text = text;
            }
            else if (tipOwner == owner)
            {
                tipOwner = null;
                tip.text = "";
            }
        }

        public void ShowPause(bool on, int selected)
        {
            pause.SetActive(on);
            if (tip != null) tip.enabled = !on;
            if (!on) return;
            for (int i = 0; i < pauseLines.Length; i++)
            {
                string line = PauseNames[i];
                if (i == 2) line += "   " + Bar(Sfx.MusicVolume);
                if (i == 3) line += "   " + Bar(Sfx.SfxVolume);
                pauseLines[i].text = line;
                pauseLines[i].color = i == selected ? new Color(1f, 0.8f, 0.35f) : Color.white;
            }
        }

        static string Bar(float v)
        {
            int n = Mathf.RoundToInt(v * 10f);
            return "< " + new string('|', n) + new string('.', 10 - n) + " >";
        }

        public void ShowWin(bool on)
        {
            var gm = GameManager.Instance;
            if (on && gm != null)
            {
                int s = Mathf.RoundToInt(gm.PlayTime);
                int b = Mathf.RoundToInt(gm.BestTime);
                winDetail.text = "Gears " + gm.Gears + " / " + gm.GearsTotal + "     Time " + (s / 60) + ":" + (s % 60).ToString("00")
                    + (gm.NewBest ? "     New best!" : "     Best " + (b / 60) + ":" + (b % 60).ToString("00"));
            }
            if (on && gm != null && winNext != null)
                winNext.text = "Press  A  or  Space  " + (gm.level < gm.levelCount ? "for the next level" : "to play again");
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
