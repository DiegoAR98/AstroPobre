using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TinkerTrek
{
    /// <summary>
    /// The loop: collect every power cell and carry them to the beacon. A hit costs a heart, and gears
    /// win hearts back; falling, or losing the last heart, returns the hero to the last checkpoint.
    /// Start pauses. After the win, any button restarts.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public PlayerMotor player;
        public OrbitCamera cam;
        public Hud hud;
        public int cellsNeeded = 3;
        public float killY = -12f;
        public int maxHearts = 3;
        public int gearsPerHeart = 20;
        public int level = 1;
        public int levelCount = 1;
        public string levelName = "";

        /// <summary>Set before loading a level to start it at once, as after a win.</summary>
        public static bool SkipTitle;
        public static string SceneName(int level) => "Level" + level.ToString("00");
        public static string BestTimeKey(int level) => level <= 1 ? "bestTime" : "bestTime" + level;

        public int Hearts { get; private set; }
        public bool Paused { get; private set; }
        public bool Invulnerable => Time.time < invulnerableUntil;
        public float BestTime { get; private set; }
        public bool NewBest { get; private set; }

        public int Gears { get; private set; }
        public int GearsTotal;
        public int Cells { get; private set; }
        public bool Won { get; private set; }
        public bool Started { get; private set; }
        public float PlayTime { get; private set; }

        Vector3 checkpointPos;
        Quaternion checkpointRot;
        bool respawning;
        float wonAt, invulnerableUntil;
        int pauseIndex, logLevel; // the level whose playtest log is open over the pause menu, or 0 for none
        Vector2Int lastNav;
        const int PauseItems = 5; // resume, restart, music, sound, puzzle log

        void Awake()
        {
            Instance = this;
            Hearts = maxHearts;
            Application.targetFrameRate = -1; // the browser paces a web build; vsync paces the rest
            Sfx.Init(gameObject);
        }

        void Start()
        {
            checkpointPos = player.transform.position;
            checkpointRot = player.transform.rotation;
            player.Frozen = true;
            lastNav = Nav(PlayerInput.Read()); // a direction held while the level loaded is not a new press
            if (SkipTitle)
            {
                SkipTitle = false;
                if (hud) hud.ShowTitle(false);
                Begin();
            }
            else if (hud) hud.ShowTitle(true);
        }

        void Update()
        {
            PlayerInput.Tick();
            InputFrame input = PlayerInput.Read();

            if (!Started)
            {
                // A first press also lets the browser hand over the gamepad and unlock audio
                if (input.anyDown || input.jumpDown) { Begin(); return; }
                // Left and right on the title choose the level
                var nav = Nav(input);
                if (levelCount > 1 && nav.x != 0 && nav.x != lastNav.x)
                    SceneManager.LoadScene(SceneName((level - 1 + nav.x + levelCount) % levelCount + 1));
                lastNav = nav;
                return;
            }

            if (Won)
            {
                if (Time.unscaledTime - wonAt > 1.5f && (input.anyDown || input.jumpDown))
                {
                    // On to the next level; after the last one, back to the first title
                    SkipTitle = level < levelCount;
                    SceneManager.LoadScene(levelCount > 1 ? SceneName(level < levelCount ? level + 1 : 1) : SceneManager.GetActiveScene().name);
                }
                return;
            }

            if (input.pauseDown)
            {
                SetPaused(!Paused);
                lastNav = Nav(input); // a direction already held is not a menu press
            }
            if (Paused)
            {
                PauseMenu(input);
                return;
            }

            PlayTime += Time.deltaTime;
            // A fall ends 14 m below the last ground stood on, so the high islands do not mean a long wait
            if (!respawning && player.transform.position.y < Mathf.Max(killY, player.LastGroundedY - 14f))
            {
                Hearts--;
                StartCoroutine(Respawn());
            }
        }

        void SetPaused(bool on)
        {
            Paused = on;
            Time.timeScale = on ? 0f : 1f;
            pauseIndex = logLevel = 0;
            if (on) Sfx.SetHover(false);
            if (hud)
            {
                hud.ShowPause(on, pauseIndex);
                hud.ShowLog(0, null);
            }
            if (on) PlayLog.Keep();
            else PlayerPrefs.Save(); // a web page never quits, so the volumes and the log are written here
        }

        static Vector2Int Nav(InputFrame input) => new Vector2Int(
            input.menu.x > 0.5f ? 1 : input.menu.x < -0.5f ? -1 : 0,
            input.menu.y > 0.5f ? 1 : input.menu.y < -0.5f ? -1 : 0);

        void PauseMenu(InputFrame input)
        {
            var nav = Nav(input);
            if (logLevel > 0)
            {
                // The playtest log: left and right turn to the other levels, and the button goes back to the menu
                if (nav.x != 0 && nav.x != lastNav.x) logLevel = (logLevel - 1 + nav.x + levelCount) % levelCount + 1;
                if (input.jumpDown) logLevel = 0;
                lastNav = nav;
                if (hud) hud.ShowLog(logLevel, logLevel > 0 ? PlayLog.Of(logLevel) : null);
                return;
            }
            if (nav.y != 0 && nav.y != lastNav.y) pauseIndex = (pauseIndex - nav.y + PauseItems) % PauseItems;
            if (nav.x != 0 && nav.x != lastNav.x)
            {
                if (pauseIndex == 2) Sfx.MusicVolume += nav.x * 0.1f;
                if (pauseIndex == 3) { Sfx.SfxVolume += nav.x * 0.1f; Sfx.Play(Sfx.Gear); }
            }
            lastNav = nav;
            if (hud) hud.ShowPause(true, pauseIndex);

            if (!input.jumpDown) return;
            if (pauseIndex == 0) SetPaused(false);
            else if (pauseIndex == 1)
            {
                PlayerPrefs.Save();
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            else if (pauseIndex == 4)
            {
                logLevel = level;
                if (hud) hud.ShowLog(logLevel, PlayLog.Of(logLevel));
            }
        }

        public void Begin()
        {
            Started = true;
            player.Frozen = false;
            if (hud) hud.ShowTitle(false);
        }

        public void AddGear()
        {
            Gears++;
            Sfx.Play(Sfx.Gear, 0.7f);
            if (Gears % gearsPerHeart == 0 && Hearts < maxHearts)
            {
                Hearts++;
                Sfx.Play(Sfx.Checkpoint, 0.8f);
            }
        }

        public void AddCell()
        {
            Cells++;
            Sfx.Play(Sfx.Cell);
            PlayerInput.Rumble(0.3f, 0.6f, 0.15f);
            HitStop(0.06f);
        }

        public void SetCheckpoint(Vector3 pos, Quaternion rot)
        {
            checkpointPos = pos;
            checkpointRot = rot;
        }

        public bool TryWin()
        {
            if (Won || Cells < cellsNeeded) return false;
            Won = true;
            wonAt = Time.unscaledTime;
            BestTime = PlayerPrefs.GetFloat(BestTimeKey(level), 0f);
            NewBest = BestTime <= 0f || PlayTime < BestTime;
            if (NewBest)
            {
                BestTime = PlayTime;
                PlayerPrefs.SetFloat(BestTimeKey(level), BestTime);
            }
            PlayLog.Keep();
            PlayerPrefs.Save();
            player.Frozen = true;
            Sfx.Play(Sfx.Win);
            PlayerInput.Rumble(0.5f, 0.5f, 0.4f);
            if (hud) hud.ShowWin(true);
            return true;
        }

        public void Hurt()
        {
            if (respawning || Won || Invulnerable) return;
            Sfx.Play(Sfx.Hurt);
            PlayerInput.Rumble(0.8f, 0.5f, 0.15f);
            if (cam) cam.Shake(0.6f);
            HitStop(0.08f);
            Hearts--;
            if (Hearts <= 0)
            {
                StartCoroutine(Respawn());
                return;
            }
            invulnerableUntil = Time.time + 1.5f;
            player.Knock();
        }

        IEnumerator Respawn()
        {
            respawning = true;
            player.Frozen = true;
            if (hud) yield return hud.Fade(1f, 0.25f);
            player.Teleport(checkpointPos, checkpointRot);
            if (Hearts <= 0) Hearts = maxHearts;
            invulnerableUntil = Time.time + 1f;
            if (cam) { cam.yaw = checkpointRot.eulerAngles.y; cam.SnapTo(); }
            if (hud) yield return hud.Fade(0f, 0.25f);
            player.Frozen = false;
            respawning = false;
        }

        public void HitStop(float seconds)
        {
            if (!Paused) StartCoroutine(HitStopRoutine(seconds));
        }

        IEnumerator HitStopRoutine(float seconds)
        {
            Time.timeScale = 0.05f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
            Time.timeScale = Paused ? 0f : 1f;
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }
    }
}
