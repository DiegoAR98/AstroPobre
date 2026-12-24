# Meshy and Unity connection report

Checked on 2026-12-23 and again on 2026-12-24 after the PC crash and after the tool updates. Both connections work end to end.
No new token or API key is needed for either.

## Verdict

| Connection | State | New key needed? | Proof |
|---|---|---|---|
| Meshy CLI to Meshy API | Working | No | Five paid tasks ran from this project and their files were downloaded |
| Unity CLI to the Unity Editor | Working | No | Compiled, built the level, ran tests, took screenshots and built a player through it |
| Unity account sign-in | Working | No | `unity auth status` reports the signed-in account |
| Unity AI generators | Working, used for sound and music | No | 11 generations on 2026-12-24, all succeeded; `unity ai credits` reports 953 of 1,000 |
| Unity MCP server (editor tools inside Claude) | Works while the Editor is open | No | Answered `editor_status`; it disconnects whenever the Editor closes and returns when it reopens |
| GitHub MCP plugin | **Failing** | Yes, its token | "Authorization header is badly formatted". Not needed for this work (git and `gh` work), but it needs a fresh token |

## Meshy

- CLI version 0.8.7, signed in by browser login (OAuth), profile `default`. `meshy auth status` reports `authenticated: true, verified: true`.
- The stored credential is a short-lived token (15 minutes) that the CLI renews by itself. It renewed across a full day and a reboot with no login prompt, so nothing has to be re-entered.
- Plan: paid. Task creation works (on the free plan the API refuses it with HTTP 402, which is what blocked Frontier in November).
- Balance: 1,500 credits at the start (1,000 monthly + 500 permanent), 1,465 after the first session, 1,102 after the art pass of 2026-12-24 (31 more tasks, all succeeded). The plan runs at most 10 tasks at once; an 11th is refused with HTTP 429 until one finishes. The monthly part resets on the date `meshy balance` reports.

Tasks run from this project (35 credits in total):

| Stage | Result | Credits |
|---|---|---|
| Concept image (text-to-image) | Succeeded | 9 |
| 3D model from the image (smart topology, 12,148 triangles, 2k texture) | Succeeded | 15 |
| Rig (1.0 m, with walk and run clips) | Succeeded | 5 |
| Idle clip, library action 0 | Succeeded, not used (a crouched fighting stance) | 3 |
| Idle clip, library action 243 | Succeeded, in use | 3 |

Task ids and the prompt are in `SourceArt/Meshy/README.md`.

Two things to know:

- In Git Bash, `meshy api GET /balance` fails because the shell rewrites the leading slash into a Windows path. Use `meshy balance`, or prefix the command with `MSYS_NO_PATHCONV=1`.
- The library's clip names do not describe the pose. Look at the preview picture before paying for a clip.

## Unity

- Editor 6000.6.0f1, URP 17.6, project opens and compiles with 0 errors and 0 warnings.
- Unity CLI 1.4.0 and Unity AI plugin 0.4.0-beta.1, both updated on 2026-12-24 with the owner's approval (from 1.0.1 and 0.1.0-beta.1). The Editor, tests and builds were all run again after the update and work.
- The Editor runs headless for unattended work: `unity open . --batchmode --until-ready`. This is how the whole session ran.
- Everything the game needed went through the CLI: recompile, run C# in the Editor, Edit Mode and Play Mode tests, Play Mode with simulated input, camera captures, and a Windows player build.

Problems found, with what to do about each:

| Problem | Effect | What it needs |
|---|---|---|
| Web build module was not installed for 6000.6.0f1 | Fixed: the owner installed it on 2026-12-24 and the browser build now works | Nothing. For the record, the CLI and Hub command line both refused this Editor ("No modules found") and the install needs administrator rights |
| The Editor closed twice (once by itself on the first evening, once in the PC crash) | Work paused until it was reopened | Nothing lost either time. After a crash, delete the stale `Temp/UnityLockfile` and reopen |
| Screen captures in headless mode come out black | Screenshots must use `--source camera` | Already handled; camera captures are soft because the headless Game view is small |
| Play Mode tests report "No selected tests found" on a second run | Second run does nothing | A script reload before each run; the helper used in this session does it |
| With `MSYS_NO_PATHCONV=1`, `$PWD` is not a Windows path | CLI says "Not a Unity project" | Pass the project path as `C:/...` |

## What was not checked

- The gamepad inside a browser. The browser build itself is made and checked with the keyboard.
- Unity AI image, 3D and video generation. Only sound and music generation were run (47 credits).
- Unity Asset Store access (`unity assetlibrary` is not installed). Nothing was bought or downloaded.
