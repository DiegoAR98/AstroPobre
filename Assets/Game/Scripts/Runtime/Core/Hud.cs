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
        public RectTransform hoverRoot, hoverProp; // the gauge follows the hero on screen; its propeller turns while he hovers
        public RectTransform gearIcon, cellIcon;   // each jumps when its count goes up
        public Image[] hearts;
        public Color heartFull = Color.white;
        public Text tip;
        public GameObject pause;
        public Text[] pauseLines;

        static readonly string[] PauseNames = { "Resume", "Restart level", "Music", "Sound" };
        Object tipOwner;
        int shownHearts = -1;

        int shownGears = -1, shownCells = -1;
        float gearPunch, cellPunch, heartPunch;
        int punchedHeart;
        Camera view;

        static readonly Color HoverFull = new Color(1f, 0.85f, 0.4f), HoverLow = new Color(1f, 0.38f, 0.25f);

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.Gears != shownGears)
            {
                if (shownGears >= 0 && gm.Gears > shownGears) gearPunch = 1f;
                shownGears = gm.Gears;
                gears.text = shownGears + " / " + gm.GearsTotal;
            }
            if (gm.Cells != shownCells)
            {
                if (shownCells >= 0 && gm.Cells > shownCells) cellPunch = 1f;
                shownCells = gm.Cells;
                cells.text = shownCells + " / " + gm.cellsNeeded;
                hint.text = shownCells >= gm.cellsNeeded ? "Take the power cells to the beacon!" : "";
            }
            if (gm.Hearts != shownHearts && hearts != null)
            {
                if (shownHearts >= 0)
                {
                    // The heart that was lost, or the one won back, jumps
                    punchedHeart = Mathf.Clamp(Mathf.Min(gm.Hearts, shownHearts), 0, hearts.Length - 1);
                    heartPunch = 1f;
                }
                shownHearts = gm.Hearts;
                for (int i = 0; i < hearts.Length; i++)
                    hearts[i].color = i < shownHearts ? heartFull : new Color(0.16f, 0.13f, 0.22f, 0.7f);
            }

            float dt = Time.unscaledDeltaTime;
            Punch(gearIcon, ref gearPunch, dt);
            Punch(cellIcon, ref cellPunch, dt);
            if (hearts != null && hearts.Length > 0) Punch(hearts[punchedHeart].rectTransform, ref heartPunch, dt);

            if (hoverBar != null && hoverRoot != null)
            {
                bool show = !gm.player.Grounded && gm.Started;
                if (hoverRoot.gameObject.activeSelf != show) hoverRoot.gameObject.SetActive(show);
                if (!show) return;
                float left = gm.player.HoverLeft01;
                hoverBar.fillAmount = left;
                hoverBar.color = Color.Lerp(HoverLow, HoverFull, Mathf.InverseLerp(0.15f, 0.45f, left));
                if (hoverProp != null && gm.player.Hovering) hoverProp.Rotate(0f, 0f, -900f * dt);
                if (view == null) view = Camera.main;
                if (view == null) return;
                Vector3 at = view.WorldToScreenPoint(gm.player.transform.position + Vector3.up * 1.1f);
                if (at.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, at, null, out Vector2 local))
                    hoverRoot.anchoredPosition = local + new Vector2(105f, 25f);
            }
        }

        /// <summary>A quick swell that settles back: the counter that just changed catches the eye.</summary>
        static void Punch(RectTransform icon, ref float punch, float dt)
        {
            if (icon == null || punch <= 0f) return;
            punch = Mathf.Max(0f, punch - dt / 0.28f);
            icon.localScale = Vector3.one * (1f + 0.45f * punch * punch);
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
