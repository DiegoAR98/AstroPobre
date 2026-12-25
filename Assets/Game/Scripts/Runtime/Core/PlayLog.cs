using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TinkerTrek
{
    /// <summary>
    /// The playtest log: for each puzzle of a level, how long the hero stood at it unsolved, the moves made, the times
    /// it was set back, and whether the line kept for a stuck player came up. The level being played is read from its
    /// puzzle sites. A level played before is kept in PlayerPrefs, as it stood when it was last paused or won.
    /// </summary>
    public static class PlayLog
    {
        static string Key(int level) => "playLog" + level;

        /// <summary>
        /// The level being played: its name, then a line for each puzzle in the order the level has them. A line is the
        /// puzzle's name, seconds, moves, resets, hint (- when it keeps none, else 0 or 1) and solved (0 or 1), with
        /// tabs between.
        /// </summary>
        public static string Now()
        {
            var gm = GameManager.Instance;
            var sites = new List<PuzzleSite>(PuzzleSite.All);
            sites.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
            var text = new StringBuilder("Level " + gm.level + ": " + gm.levelName);
            foreach (var site in sites)
                text.Append('\n').Append(site.title).Append('\t').Append(Mathf.RoundToInt(site.Seconds)).Append('\t').Append(site.Moves)
                    .Append('\t').Append(site.Resets).Append('\t').Append(string.IsNullOrEmpty(site.stuckHint) ? "-" : site.Hinted ? "1" : "0")
                    .Append('\t').Append(site.Solved ? 1 : 0);
            return text.ToString();
        }

        /// <summary>Keeps the log of the level being played, to be read from another level or another day.</summary>
        public static void Keep() => PlayerPrefs.SetString(Key(GameManager.Instance.level), Now());

        /// <summary>The log of a level: as it stands for the one being played, as it was kept for another, and empty for one never played.</summary>
        public static string Of(int level) => level == GameManager.Instance.level ? Now() : PlayerPrefs.GetString(Key(level), "");
    }
}
