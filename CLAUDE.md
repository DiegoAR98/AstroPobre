# Tinker Trek (project folder: AstroPobre)

An original 3D character platformer for the browser, played with a controller. Unity 6000.6.0f1, URP 17.6,
Input System. The hero is Pip, a small copper scrap robot with a propeller cap. It is its own game: own
name, hero, art and levels. Take the genre's feel as the bar, never another game's characters or levels.

Durable notes live in the Obsidian vault page `AstroPobre.md`.

## How the project is built

- **The levels are generated from code.** Menu `Tinker Trek > Build Level` (`Assets/Game/Scripts/Editor/LevelBuilder*.cs`)
  writes the materials, lighting, post-processing, islands, pickups, enemies, hero, camera, HUD and the four scenes:
  `Level01.unity` (Scrapyard Skies, day), `Level02.unity` (Furnace Night), `Level03.unity` (Frostpipe Heights, dawn
  on frosted rock) and `Level04.unity` (Stormlight Spire, a storm at dusk). Each level is harder than the one before. The title chooses the level with
  left and right; a win goes on to the next level (`GameManager.SkipTitle`). Change the builder and run it again; never hand-edit the scene.
- Layout lives in `LevelBuilder.Level.cs` (level 1) and `LevelBuilder.Level2.cs` (level 2, with its own pieces:
  `Conveyor` (`ConveyorAt`), `SteamVent` (`VentAt`), `FlameJet` (`FlameRow`), `HurtZone` (`MoltenAt`), iron walkways (`Iron`),
  and its puzzles: `PipeGrid` (`PipeGridAt`, `PipeOutlet`: plates turned by a spin until steam reaches a vent or wakes a bridge),
  `Valve` and `Boiler` (`ValveAt`, `BoilerAt`: vents that share one boiler, so each blows higher the fewer are open),
  `CartYard` (`CartYardAt`: carts pushed along rails onto the plates of their colour, with a wheel that sets them back;
  a yard with every cart parked holds its carts, so a walk to its bridge cannot take the bridge away)).
  Level 3 (`LevelBuilder.Level3.cs`) uses the same pieces with harder rules. A pipe yard can have rusted plates that
  never turn (`rusted`, drawn on stone), twin plates that turn together (`twins`, a coloured frame and lamp for each pair)
  and a cracked pipe (`PipeDrain`): while steam reaches it no other outlet has pressure. Its boiler feeds four vents
  with two valves up on ledges, and its cart yard has four carts. Design a pipe yard or cart yard with a solver first:
  the tests solve each one by search (`SteamLevelTests.Solution`, `ShuntSolution`) and fail if it cannot be solved.
  Level 4 (`LevelBuilder.Level4.cs`) has its own puzzles. A light yard (`BeamGrid`, rules in `BeamMath`, built by
  `BeamGridAt` from rows drawn as the solver prints them: `/` and `\` mirrors, `p` and `q` prisms, `C` crystal, `A` alarm
  lamp): a spin turns the nearest mirror, a prism splits the beam, rusted mirrors never turn, twins turn together, and
  an alarm lamp struck by the beam shuts the yard; `BeamGoal` names what all crystals lit wake (a bridge, or a lift
  through `MovingPlatform.running`). Chimes (`ChimeRing`, `ChimeRingAt`): a strike flips a chime and every chime wired
  to it. A wire is a thin cable from foot to foot; the cables of the chime the hero stands beside glow (`Beside`,
  `Glows`), so what a strike will flip is seen before it, and a strike makes them flash and the flipped lamps swell. Arcs between coils (`ArcRow`: a `FlameJet` with a `bolt`) cross a walkway a metre up, so a jump clears them.
  `Level4Tests` solves every yard and ring by search and fails if a yard has no answer or more than one. Put an alarm
  lamp on a square the beam reaches in many settings: one it can never reach is no rule at all.
  Reach to design gaps with: a full jump clears about 4 m, a jump plus hover about 9 m, a jump climbs 2.2 m; a vent
  throws to its `height` above the vent, and the hover with the spin's pop adds about 0.6 m to any of these.
  The longest flight there is (the spin's pop on the way down from the jump, then the hover) is 12 m, and an island's
  rim reaches 8% past its box: a bridge that must stay shut until its puzzle is solved spans 15 m between the boxes
  (three `bridgeSlab`), and `LockedBridges_AreTooWideToJump` jumps each one. Level 1's are narrower (11.3 to 11.75 m of air).
  A hit only costs a heart, so burners and slag never close a way: only a gap or a height does.
  Islands have rounded corners: keep things 1.5 m inside the box.
- Challenge pieces (`Runtime/World`): `BouncePad` (`Pad`), `CrumblePlatform` (`Crumble`), `Sweeper` (`SweeperAt`),
  `Breakable` (`BreakCrate`), `HintZone` (`Hint`), puzzle pieces `PhaseBlock` (`Slab`: solid or ghost), `Plate` (`PlateAt`: swaps, flips or times slabs), `BellLock` (`BellLockAt`) and `ArenaLock` (bridge wakes when its bugs are gone), next to bugs (plain, or spiked: spin only), moving platforms and checkpoints. Each new idea gets its own section
  with a checkpoint before it. The builder counts gears and cells; every cell is needed at the beacon.
- **How a puzzle reads and pays off** (`Runtime/World/PuzzleSite.cs`, `Runtime/Core/Payoff.cs`). Every puzzle has a
  `PuzzleSite`, the ground it is worked from. `Site(...)` makes one over a board: the camera rises, squares up and stands
  back until the whole board is in frame (`OrbitCamera.Lookout`; a hero thrown more than `headroom` over the board takes
  the lookout up with them). `SiteAt(...)` makes one with no board, solved when the hero reaches its `goal`
  with its `prize` fetched (the cell that `PlatesOf` or a boiler room names): left without the cell it stays at work, and
  with nothing left to work its arrow is on the goal. A site with a puzzle follows it: a yard of plates or mirrors turned
  out of place, or carts sent back by the wheel, is at work again with its rule, its help and its clock.
  `Words(puzzle, title, rule, stuck)` gives a site its words. The `rule` is on screen while the hero is at the puzzle
  unsolved and never says the plan. After `stuckAfter` seconds there (60, for every puzzle) the `stuckHint` takes its
  place and an arrow marks the piece to work next (`IGuide.Next`, worked out from the pieces as they stand: the
  shortest way for pipes, mirrors, chimes, carts and valves). A new piece that can be solved wrongly needs a guide, and
  `EveryPuzzle_ShowsItsRule_HelpsAfterAMinute_AndItsArrowLeadsToTheAnswer` follows every arrow to the answer in all four
  levels. A puzzle with something to say about the last try is an `ITells` (the board bells: how many were rung in
  their turn). Lines on screen have ranks (`Hud.Rule`, `Spot` for a `HintZone`, `Told`, `Help`): callers ask every frame
  with `hud.Tip` and `hud.Mark`, and the best line shows. A solved puzzle calls `Payoff.Show`: a chime, the bridge
  waking slab by slab, and one glance of the camera at what woke. `Pips` are the tiles beside a plate that show which
  slabs it flips. The bells of levels 2 and 3 have a board (`BellBoard`, through the `board` of `BellLockAt`): no dots,
  a round rings every bell once, and the board lights a lamp for each bell rung in its turn (`BellLock.InTurn`) without
  saying which. It keeps 2n - 3 rounds, all that a player who rings only orders that fit it can need, and the colours of
  the bells go round the ring by bearing, so they say nothing of the order. Level 1's bells keep their dots.
- **Pass marks.** The puzzle that closes a level (level 3's great yard, level 4's lift yard, grand yard and last chimes)
  is found by a search under fixed marks, and the tests hold the same marks: one answer, no piece there for nothing, and
  a player who never plans (`Fiddled`: always the move that shows most) done within twice the best answer in under 15% of
  tries (25% for the first chimes, which teach). A cart yard is marked by its best answer and by `DeadEnds`, the share of
  settings with no way left but the wheel (level 3's loop yard: 18 pushes, 3%). A ring of chimes leaves one chime with a
  single wire: a closed ring has no place to start reasoning from.
- **The playtest log** (`PlayLog`, "Puzzle log" in the pause menu). A site counts its seconds, moves and resets while the
  hero is at it unsolved. A piece reports a move with `PuzzleSite.Moved()` and a set-back with `Moved(true)`: a new piece
  must do the same, and a new puzzle needs a name (`Title`, or `.title` on a `SiteAt`), which
  `PuzzleLog_NamesEveryPuzzleOfTheLevel` checks. The log of a level is kept in PlayerPrefs when the game is paused or won.
- `GameManager` holds the rules: 3 hearts, a hit costs one and knocks the hero up, 20 gears win one back, a fall or the
  last heart returns to the checkpoint; Start pauses (resume, restart, music and sound volume, the puzzle log; the volumes
  are kept in PlayerPrefs with the best time).
- Movement numbers are all in `MoveTuning.cs`; rules with no scene access are in `MoveMath.cs`;
  `PlayerMotor.cs` is the kinematic motor; `PlayerVisuals.cs` only reads the motor (squash, sway, skid, dust, sound).
- **The body is a weight on a spring** (`BodySway.cs`, numbers under "Body" in `MoveTuning.cs`). It is a look only: the
  motor never reads it. It answers what the feet really did, their move over the world each frame, so a wall, a belt
  or a platform counts: it hangs back when they gain speed, rocks on when they stop, and swings back over them with
  one pass; a turn that is held is leaned into after `bankTime`. `PlayerVisuals.Lean` lays it through the skeleton
  once the Animator has posed it (`HeroRig.spine`, `neck`, `armL`, `armR`): a share about the feet, the rest along the
  spine, the head later and further, the arms against it. The Animator poses the bones again every frame, also at
  `timeScale` 0, so `Lean` runs every frame, paused or not. A skid (`MoveMath.Skids`) is dust, a scrape and planted
  feet while the stick is thrown back at a run. The run clip is a layer over the idle (`Hero.controller`, layer 1):
  its weight and its speed are both `MoveMath.Stride` of the ground speed, so a walk takes shorter, slower steps
  (in one blend tree the idle's four seconds stretched a walk into slow motion).
- The hero model, rig and clips come from Meshy (`Assets/Game/Art/Hero`, sources and task ids in
  `SourceArt/Meshy/README.md`). If those files are missing the builder falls back to a hero made of primitives.
- Scenery, pickups and the enemy are Meshy models in `Assets/Game/Art/Props` (`<name>.fbx` and
  `<name>_BaseColor.png`), placed by `LevelBuilder.Props.cs`: `Model(key, ..., fit)` sizes a model to a
  bounding box, `IslandModel` turns the Meshy island into a flat-topped mesh that is also the collider.
  A missing file falls back to the old primitive. Colliders stay simple shapes; the model is only the look.
- Nothing is a bare shape in a plain colour, and `Nothing_IsABareShapeInAPlainColour` holds that in every level. A slab
  (`Slab`), a cart's plate and the tile under a board bell (`Deck`) are the platform model in their colour: `SlabMat`
  washes its steel in the colour and lights its painted stripes, from one pair of pictures for every colour (`SlabArt`,
  made once into `Generated/T_SlabSteel.png` and `T_SlabGlow.png`). A ghost slab is the same model seen through, with
  no glow: a ghost that glows looks solid at night. A flat face still made of a plain shape (a plate's cap, a twin's
  frame) gets the riveted panel texture (`Panel`, `Panelled`), and a new piece reuses a model from `Art/Props` before
  it uses a primitive.
- Pipes are thin copper shapes, which the owner prefers to the pipe models: `Pipe` lays a thin length with a flange, a
  plate has a `Hub` where its pipes meet, and `PipeGrid` swaps each renderer between `dryMat` and `liveMat`. The pipe
  models stay in `Art/Props`, not used.
- HUD icons are pictures of the game's own models (`LevelBuilder.Icons.cs`: `ModelIcon` renders one with an outline into
  `Generated/T_Icon<name>.png`). A picture is made once: delete the file to draw it again.
- Materials are written by the builder the way the Editor itself would save them, or the Editor changes them when it
  next loads the file and a test run leaves them modified: a see-through material goes through `Ghost()`
  (`_SrcBlend` One with `_ALPHAPREMULTIPLY_ON`); a glowing one needs `globalIlluminationFlags = RealtimeEmissive`
  next to `_EMISSION`, or the glow is switched off on the next load (the belt arrows do both, with plain alpha blending).
- Sound effects and the music loop are Unity AI files in `Assets/Game/Audio/Resources/Audio` (`sfx_<name>.wav`,
  `music_level.mp3`), loaded by `Sfx.cs`; a missing effect falls back to a synthesised one. Originals with prompts and
  job ids are in `UnityCliGeneratedAssets/Generations`; the copies in `Assets` are gained to about -20 LUFS.

## Working with the Editor

- Run it headless: `unity open . --batchmode --until-ready`. After a crash delete `Temp/UnityLockfile` first.
- In Git Bash set `UNITY_PROJECT_PATH=C:/Users/diego/Documents/Development/Unity_Games/AstroPobre` and
  `MSYS_NO_PATHCONV=1` (a `/c/...` path is not accepted).
- Screenshots: Play Mode, then `unity command capture game_view --source camera --overlay true`
  (the default screen capture is black in headless mode). Look at every picture.
- Play Mode tests: `unity command test run --mode playmode --async-tests true`, then poll `test status`.
  Before each run: `unity command asset refresh`, `unity recompile`, then reload scripts
  (`EditorUtility.RequestScriptReload()` through `script eval`). A reload alone runs the code as it was last compiled.
- Builds: `unity command build run --target StandaloneWindows64 --output-path Build/Windows/TinkerTrek.exe --confirm true`
  and `--target WebGL --output-path Build/Web`, then poll `build status` and match the build id (the status
  of the previous build stays up until the new one starts). `Build/` is not committed.
- The web page comes from `Assets/WebGLTemplates/TinkerTrek/index.html` (full window, title and controls while loading).
- The game is published at https://tinker-trek.netlify.app (Netlify site `tinker-trek`, linked through `.netlify/`, which is not committed).
  Publish a new web build with `netlify deploy --prod --no-build --dir Build/Web`, only when the owner asks.
- Check a web build in Chrome from a server that sends `Cache-Control: no-store`; Chrome otherwise keeps
  serving the old build files. Player and web settings and the browser's quality tier are set by the level builder.
- Tests drive the game through `PlayerInput.Override` at a fixed 60 frames a second
  (`Time.captureDeltaTime`). Fades and hit-stop run on the wall clock, so a test waits on the event
  (hero back, enemy gone), never on a number of frames.
  The camera turns to follow the hero: a test that runs in a straight line sets `cam.yaw` along the run and holds the stick up.
  A piece on a timer (an arc, a burner, a vent) runs on `Time.time`, so where it stands depends on the tests run before:
  a test waits for the phase it needs (off, then on), never for the piece as it happens to be.

## Rules

- Commit after each verified step. Never push: the owner pushes by hand.
- Stage by path. `dev/`, the deleted `Assets/Editor/HubForceResolve.cs` and the other pre-existing
  ProjectSettings changes are the owner's; leave them out of commits.
- Meshy and Unity AI spend: say what a step will cost before running it and keep the totals in the report.
- Definition of done for a step: 0 compile errors, console clean, Edit Mode and Play Mode suites green,
  the change looked at in a Play Mode screenshot.
