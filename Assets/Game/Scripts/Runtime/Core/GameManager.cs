using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TinkerTrek
{
    /// <summary>
    /// The loop: collect the three power cells and carry them to the beacon. Falling or touching a
    /// rust-bug sends the hero back to the last checkpoint. After the win, any button restarts.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public PlayerMotor player;
        public OrbitCamera cam;
        public Hud hud;
        public int cellsNeeded = 3;
        public float killY = -12f;

        public int Gears { get; private set; }
        public int GearsTotal;
        public int Cells { get; private set; }
        public bool Won { get; private set; }
        public bool Started { get; private set; }
        public float PlayTime { get; private set; }

        Vector3 checkpointPos;
        Quaternion checkpointRot;
        bool respawning;
        float wonAt;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = -1; // the browser paces a web build; vsync paces the rest
            Sfx.Init(gameObject);
        }

        void Start()
        {
            checkpointPos = player.transform.position;
            checkpointRot = player.transform.rotation;
            player.Frozen = true;
            if (hud) hud.ShowTitle(true);
        }

        void Update()
        {
            PlayerInput.Tick();
            InputFrame input = PlayerInput.Read();

            if (!Started)
            {
                // A first press also lets the browser hand over the gamepad and unlock audio
                if (input.anyDown || input.jumpDown) Begin();
                return;
            }

            if (Won)
            {
                if (Time.unscaledTime - wonAt > 1.5f && (input.anyDown || input.jumpDown))
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }

            PlayTime += Time.deltaTime;
            if (!respawning && player.transform.position.y < killY) StartCoroutine(Respawn());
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
            player.Frozen = true;
            Sfx.Play(Sfx.Win);
            PlayerInput.Rumble(0.5f, 0.5f, 0.4f);
            if (hud) hud.ShowWin(true);
            return true;
        }

        public void Hurt()
        {
            if (respawning || Won) return;
            Sfx.Play(Sfx.Hurt);
            PlayerInput.Rumble(0.8f, 0.5f, 0.15f);
            if (cam) cam.Shake(0.6f);
            HitStop(0.08f);
            StartCoroutine(Respawn());
        }

        IEnumerator Respawn()
        {
            respawning = true;
            player.Frozen = true;
            if (hud) yield return hud.Fade(1f, 0.25f);
            player.Teleport(checkpointPos, checkpointRot);
            if (cam) { cam.yaw = checkpointRot.eulerAngles.y; cam.SnapTo(); }
            if (hud) yield return hud.Fade(0f, 0.25f);
            player.Frozen = false;
            respawning = false;
        }

        public void HitStop(float seconds) => StartCoroutine(HitStopRoutine(seconds));

        IEnumerator HitStopRoutine(float seconds)
        {
            Time.timeScale = 0.05f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
            Time.timeScale = 1f;
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }
    }
}
