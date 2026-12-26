using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TinkerTrek
{
    /// <summary>Counters, hearts, hints, the title, pause and win cards and the respawn fade. The builder wires the fields.</summary>
    [DefaultExecutionOrder(110)] // after the pieces that ask for a line or the arrow, and after the camera has moved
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
        public RectTransform marker;               // the arrow over the piece a stuck player is shown; it hangs from its tip
        public GameObject pause;
        public Text[] pauseLines;
        public GameObject log;      // the playtest log, a page over the pause card
        public RectTransform logTable;
        public const float LogWidth = 1440f; // the width the table of the log is laid out for
        public Text logTitle;
        public Text[] logColumns;   // puzzle, time, moves, resets, hint

        static readonly string[] PauseNames = { "Resume", "Restart level", "Music", "Sound", "Puzzle log" };
        /// <summary>The ranks of a line of advice: the rule of a puzzle, the hint of a spot, the help for a stuck player.</summary>
        public const int Rule = 0, Spot = 1, Told = 2, Help = 3;
        string tipLine;   // the line asked for this frame, and its rank
        int tipRank;
        bool marked;      // the arrow was asked for this frame
        Vector3 markAt, markPush;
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

            // The line of advice of this frame: whoever wants one on screen asks again every frame
            if (tip != null)
            {
                string line = tipLine ?? "";
                if (tip.text != line) tip.text = line;
            }
            tipLine = null;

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

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (marker != null)
            {
                if (view == null) view = Camera.main;
                bool mark = marked && view != null && !gm.Paused && !gm.Won;
                if (marker.gameObject.activeSelf != mark) marker.gameObject.SetActive(mark);
                if (mark)
                {
                    // A piece to push is pointed at from behind it, along the push: any other from above
                    Vector2 dir = Vector2.down;
                    Vector3 point = markAt;
                    if (markPush != Vector3.zero)
                    {
                        point = markAt - markPush.normalized * 1.1f;
                        Vector2 along = view.WorldToScreenPoint(markAt) - view.WorldToScreenPoint(point);
                        if (along.sqrMagnitude > 1f) dir = along.normalized;
                    }
                    var canvas = (RectTransform)transform;
                    Vector2 half = canvas.rect.size * 0.5f;
                    Vector3 seen = view.WorldToScreenPoint(point);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, seen, null, out Vector2 local);
                    if (seen.z < 0f) local = -local.normalized * 99999f; // behind the camera: off the far edge of the screen
                    if (Mathf.Abs(local.x) > half.x || Mathf.Abs(local.y) > half.y)
                    {
                        // A piece out of sight has the arrow at the edge of the screen, pointing the way to it
                        Vector2 room = half - new Vector2(110f, 110f);
                        var kept = new Vector2(Mathf.Clamp(local.x, -room.x, room.x), Mathf.Clamp(local.y, -room.y, room.y));
                        dir = (local - kept).normalized;
                        local = kept;
                    }
                    else if (markPush == Vector3.zero)
                    {
                        // In sight: the arrow hangs over the piece, and comes down onto it where the top of the screen leaves no room
                        local.x = Mathf.Clamp(local.x, 60f - half.x, half.x - 60f);
                        local.y = Mathf.Min(local.y, half.y - 150f);
                    }
                    marker.anchoredPosition = local - dir * (20f + 12f * Mathf.Sin(Time.unscaledTime * 6f));
                    marker.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f);
                }
            }
            marked = false;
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

        /// <summary>
        /// A line of advice for this frame: it stays on screen for as long as it is asked for every frame. When
        /// several are asked for, the highest <paramref name="rank"/> shows, and of two alike the later.
        /// </summary>
        public void Tip(string text, int rank)
        {
            if (tipLine != null && rank < tipRank) return;
            tipLine = text;
            tipRank = rank;
        }

        /// <summary>
        /// The arrow for this frame, at a piece in the world: down at <paramref name="at"/>, or for a piece to push,
        /// along <paramref name="push"/> from behind it.
        /// </summary>
        public void Mark(Vector3 at, Vector3 push)
        {
            marked = true;
            markAt = at;
            markPush = push;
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

        /// <summary>
        /// The playtest log of a level (<see cref="PlayLog.Now"/>) as a page over the pause card: null puts it away.
        /// A solved puzzle is white, one the hero has stood at is gold, and one not reached yet is grey.
        /// </summary>
        public void ShowLog(int level, string text)
        {
            log.SetActive(text != null);
            if (text == null) return;
            // The table is laid out for a window of 4:3 and wider: in a narrower one it shrinks to fit
            logTable.localScale = Vector3.one * Mathf.Min(1f, ((RectTransform)log.transform).rect.width / LogWidth);
            string[] lines = text.Split('\n');
            logTitle.text = "<   " + (text.Length > 0 ? lines[0] : "Level " + level) + "   >";
            var columns = new System.Text.StringBuilder[logColumns.Length];
            string[] heads = { "Puzzle", "Time", "Moves", "Resets", "Hint" };
            for (int c = 0; c < columns.Length; c++) columns[c] = new System.Text.StringBuilder("<color=#FFCC59>" + heads[c] + "</color>");
            for (int i = 1; i < lines.Length; i++)
            {
                // A kept log is read back from PlayerPrefs: a line that is not one of ours is left out
                string[] f = lines[i].Split('\t');
                if (f.Length < 6 || !int.TryParse(f[1], out int seconds)) continue;
                string colour = f[5] == "1" ? "#FFFFFF" : seconds > 0 ? "#FFCC59" : "#8A869C";
                string[] cells = { f[0], seconds / 60 + ":" + (seconds % 60).ToString("00"), f[2], f[3] == "0" ? "" : f[3], f[4] == "1" ? "shown" : "" };
                for (int c = 0; c < columns.Length; c++) columns[c].Append("\n<color=").Append(colour).Append('>').Append(cells[c]).Append("</color>");
            }
            if (lines.Length < 2) columns[0].Append("\n<color=#8A869C>Not played yet</color>");
            for (int c = 0; c < columns.Length; c++) logColumns[c].text = columns[c].ToString();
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
