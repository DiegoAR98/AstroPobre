# Tinker Trek: validation report

2026-12-25, branch `feature/vertical-slice`. The puzzle pass and the body physics of 2026-12-25 are pushed to GitHub (`main` and `feature/vertical-slice`) and published on Netlify (the web build of `4ab9ff1`, deployed 2026-12-25). The hints, the chime cables, the new look of the coloured platforms and the thin pipes came after that, and then the fixes from a review of them: they are committed on this PC only, not pushed and not published.

## What this is

You asked for a game in the style of a console robot platformer, playable in the browser with a controller.
I built an **original** game in that genre instead of a copy of an existing one: its own name
(**Tinker Trek**), its own hero (Pip, a dented copper scrap robot with one amber lens and a propeller cap),
its own art and its own level. The bar taken from the genre is how it feels to move, not anyone's
characters or levels.

## State in one table

| Area | State |
|---|---|
| Playable loop (title, collect 9 power cells, light the beacon, win, restart) | Built and tested |
| Game rules (2026-12-24 finishing pass) | 3 hearts, a hit costs one and knocks the hero up with 1.5 s of safety, 20 gears win one back; pause menu (resume, restart, music and sound volume); saved best time; on-screen hints at each new idea; a spiked bug that only a spin beats |
| Movement (run, jump, hover, spin, stomp, moving platforms) | Built, tuned from research, measured by tests |
| Camera | Built; not judged by a person yet |
| Hero | Meshy model, rigged; idle, run, jump (scrubbed by vertical speed) and a win celebration clip |
| Level 1 "Scrapyard Skies" | 16 islands in 19 sections, 74 gears, 9 cells, 12 enemies, 4 moving platforms, 15 checkpoints. After the owner timed a run at 1:18 and rated the difficulty 5 of 10, a second half was added (arena that opens when its four bugs are gone, three flip plates over a five-slab bridge, five crumbling slabs into a 5.5 s timed bridge, a tower climb, four bells under a fast sweeper) and the earlier hazards were sped up. Before that: three puzzle sections added on 2026-12-24 (a timed bridge woken by a plate, three bells to ring in order beside a sweeper, red and blue platforms swapped by plates), 3 bounce pads, 4 crumbling slabs, a sweeper hazard and 3 breakable crates (2026-12-24 extension). The spring pads and the sweeper are Meshy models; the crumbling slabs and crates reuse earlier ones |
| Level 2 "Furnace Night" | A night foundry: 14 islands and 9 iron walkways in 15 sections, 60 gears, 8 cells, chosen on the title with left and right. Its own pieces are belts, steam vents, burners and slag. On 2026-12-24 its middle became puzzles the player has to work out: a dry vent fed by turning four pipe plates; a boiler room where three vents share one boiler, so shutting a valve makes the others blow harder, and one valve sits out of reach until another is shut; a pipe yard of nine plates where one branching pipe has to feed a vent and a bridge at once; a shunting yard where three carts are pushed along rails onto the plates of their own colour. Bells, an arena bridge and a timed bridge stay from before (since 2026-12-25 the bells show no dots: their order is worked out from a board of lamps); the burners, the third belt and both sweepers were sped up. The four bridges that a puzzle wakes (bells, arena, pipe yard, cart yard) cross 13.3 to 14.2 m of open air, wider than the longest jump the hero has (12.1 m), so none of them can be jumped past |
| Level 3 "Frostpipe Heights" (2026-12-24) | Dawn on frosted rock: 10 islands and 6 iron walkways in 12 sections, 44 gears, 8 cells. Built to be harder than level 2, with puzzles first: four pipe yards (plates rusted solid, twin plates that turn together, a cracked pipe that must stay dry, and a 16-plate yard with all three at once), a boiler with four vents where two valves sit on ledges only the right vents reach, a yard of four carts (18 pushes at best since 2026-12-25; it was 28), four bells round a sweeper whose order is worked out from a board of lamps, and five locked bridges of 15 m. No new art was generated: it reuses the models of levels 1 and 2 |
| Level 4 "Stormlight Spire" (2026-12-25) | A storm at dusk on mossy rock: 10 islands and 5 iron walkways in 10 sections, 36 gears, 7 cells. New puzzles made of light and sound: three light yards where a spin turns a mirror to lead a lamp's beam to crystals (3x3, then 4x4 with a prism, a rusted mirror and an alarm lamp, then 5x5 with two prisms, three crystals, two rusted mirrors, two pairs of twin mirrors and two alarm lamps), and two rings of chimes wired so that a strike flips its neighbours too (five, then six round a sweeper; since 2026-12-25 each ring has one chime on a single wire, an end to reason from). Also arcs that leap between coils and can be jumped, a lift that only its light yard starts, an arena of four bugs, and five locked bridges of 15 m. Ten new Meshy models |
| Puzzle pass (2026-12-25) | After an audit of the puzzles of levels 2 to 4 (the yards and rings solved by search and played by a simulated player who never plans), six steps, one commit each. (1) Every puzzle shows its whole board (the camera rises over it) and its reward (a chime, the bridge waking slab by slab, a glance at what woke); hints state the rule, and the plan waits until the player has been stuck 45 s. (2) The three yards that close a level were chosen by a search under fixed marks, which the tests now hold: one answer, no idle piece, not solved by fiddling. (3) Both rings of chimes have an end to reason from. (4) Level 3's cart yard is a loop beside the line: 18 pushes instead of 28, dead ends down from 17% to 3% of settings. (5) The bells of levels 2 and 3 have no dots: a board lights one lamp for each bell rung in its turn, and the order is worked out from the rounds it keeps. (6) A puzzle log in the pause menu: time, moves, resets and whether the stuck hint came up, for each puzzle, kept across levels. Level 2's layouts and the hero's movement were not touched. No credits spent |
| Body physics (2026-12-25, one commit, `4ab9ff1`) | Only the look of the hero changed: the motor, its numbers and the levels are as they were. The body is a weight on a spring over the feet. It hangs back about 6° when the hero starts, rocks on about 14° when it stops, is thrown back about 10° while a run is turned round, and swings back over the feet with one pass; a turn that is held is leaned into (about 5° on a circle of two seconds). The lean goes through the skeleton (a share about the feet, the rest along the spine, the head later and further, the arms against it) where the model used to tilt as one piece. The stick thrown back at a run is a skid: dust, a scrape, the feet planted until they have stopped. A walk on part of the stick takes shorter, slower steps where it played the run in slow motion. Every strength is one number under "Body" in `MoveTuning.cs`. Judged by me from the spring's numbers and from frames frozen at set moments; then played by the owner, who kept it ("it looks really good the new movement"). No credits spent |
| Hints, chimes, platforms and pipes (2026-12-25, from the owner's notes before a play test; two commits, local only) | For all four levels. **Solvable:** a test stands at each of the 28 puzzles (8, 7, 7 and 6), reads its rule, waits out the minute, then follows the arrow through the real pieces (spins, pushes, rides on vents) until the puzzle is solved and what it opens holds; level 1's two timed bridges are run on foot from their plates. **Hints:** the rule of a puzzle stays on screen while the hero is at it unsolved; after 60 s there a line says what to do and an arrow marks the piece to work next, worked out from the pieces as they stand (the shortest way for pipes, mirrors, chimes, carts and valves). **Chimes:** the owner could not tell what a strike does. The wires are now thin cables from foot to foot; those of the chime the hero stands beside glow, so what a strike will flip is seen before it; a strike makes them flash, the lamps that flipped swell, and each chime rings its own note. **Platforms:** the coloured slabs (green, violet, red, blue, yellow, cyan) are the platform model in their colour, steel panels with lit stripes, where they were a blank tinted tile; a sleeping one is the same shape seen through. The plates under the carts and the tiles under the board bells are the same deck. **Pipes:** the thin copper pipes are back, as the owner asked; the pipe models are no longer used. No credits spent |
| Review of the hints (2026-12-25, a second reader on that round's code before the play test; one commit, local only) | Eight findings, each checked against the code before anything was changed. **Fixed, five.** One more turn of a plate or a mirror undoes a solved yard and takes its bridge back, and its rule, its help and its arrow then stayed off for good: a puzzle's ground now follows its puzzle, so they come back. A puzzle that is done by getting somewhere counted as done with its power cell still there (level 1's fork and east stone, level 2's boiler room), so a player who came back for the cell had no help: it now stays at work until the cell is fetched. With a bridge whole and nothing left to press, the help line stood there with no arrow: the arrow is now on the place to get to. In level 2's cart yard the straight way to the bridge runs into the parked yellow cart with an empty siding behind it, so a walk at the bridge took the bridge away: a yard with every cart parked now holds its carts, and the wheel still sets them back. The arrow test passed where a guide gave up at a puzzle with a place to reach, and steered by a camera it had not set: it now asks the guide itself, checks that the way is open before it goes on, turns the camera for every push and ride, and undoes and solves again every yard of pipes and mirrors. **Left as they are, three, all small.** In level 3's boiler room the arrow can sit on a wheel across the room until the hero drops to the floor, where it moves to the vent that throws up to it. The pipe arrow reads its stored answers again every frame: measured at 0.013 ms a call for the largest yard (256 answers). The builder would stop if the platform model's picture and both pictures made from it were missing at once; all three are committed. The reader found nothing wrong in the state codes, the half-worked states of every guide, the HUD's lines and arrow, the chimes' bookkeeping, per-frame allocations or the materials |
| Automated tests | 31 Edit Mode + 152 Play Mode (34 for level 1, 37 for level 2, 34 for level 3, 27 for level 4, 14 on the motor, 6 on the body), all passing |
| Windows build | Built, starts cleanly (headless smoke run) |
| Browser build | Built (31 MB), own full-window page with title and controls while loading. Checked in Chrome on 2026-12-24: loads, starts, pause menu works with the keyboard, no console errors, 144 frames a second at 3841x1836 on the owner's PC. Rebuilt 2026-12-25 with four levels (47 MB) and checked in Chrome from a local server: the title shows the new icons, left from level 1 goes round to level 4, level 4 starts and runs, no console errors; that build was the one on Netlify until the last one below. Rebuilt again after the puzzle pass (47 MB) and checked the same way: it loads, starts, pauses, and the puzzle log opens and fits a window narrower than 4:3; no console errors. Rebuilt once more with the body physics (47 MB) and published on Netlify on 2026-12-25 at the owner's word: the live site loads that build, starts and plays in Chrome with the new movement, no console errors |
| Played by a person with a controller | Windows build: done by the owner, "feels really good so far". Published browser build: played by the owner with a controller. Body physics build: played by the owner on 2026-12-25, "it looks really good the new movement". No report yet from a playthrough of levels 3 and 4 |

## Movement investigation

Method: a research pass over published sources (the Psychonauts 2 jump write-up from Double Fine, the
Game Developer articles on thumbstick dead zones, movement design and camera free-move zones, Unity's
CharacterController and Web performance pages, and several jump-maths references), then a controller
written to those findings, then tests that measure what the player would feel.

Honest limit of the research: most published numbers are for 2D games. For a 3D game the only detailed
source found was the Psychonauts 2 write-up. Acceleration times, hover tuning, squash amounts and camera
damping had no source, so those values are my starting points and are the first things to adjust once
you play it.

What the research said matters most, and what the game does about it:

| Finding | In the game |
|---|---|
| Response beats realism: the hero must react at once and turn with the stick | Full speed in 0.13 s, stop in 0.09 s, facing turns at 1000 degrees a second |
| Tune the jump by what the player sees, then derive gravity | You set height (2.2 m) and time to the top (0.36 s); gravity and launch speed are computed |
| Heavier fall than rise, a short hang at the top | Fall gravity 1.6x, half gravity near the top while the button is held |
| Short press, short hop | Releasing early cuts the rise to 45% |
| Forgive late and early presses | Jump still works 0.12 s after leaving a ledge, and a press 0.12 s before landing is remembered |
| A press just before landing must be a jump, not the air move | A press within 0.4 m of the ground waits for the landing instead of spending the hover |
| An air move should extend the jump, not replace it | Hover lasts 1 s at 85% speed and adds about 5 m of distance but almost no height |
| Stick dead zone must not step at its edge | Scaled radial dead zone 0.2 to 0.95 with a gentle curve |
| Standing jumps should not feel sluggish | A standing jump with the stick pushed starts at 80% of run speed |
| Do not follow every jump with the camera | Camera height holds the last ground level until the hero leaves a dead zone |
| The camera should turn where the player is going | It drifts behind the hero after 1 s without camera input, never when running at the camera |
| Kinematic controller, not a physics body; own ground check | CharacterController with a sphere-cast ground probe and snapping on slopes |
| Browser builds: let the browser pace the frames; gamepads appear only after a button press | Frame rate left uncapped for the browser; the title card waits for a button, which also unlocks audio |

Feel layer on top (`PlayerVisuals`): squash on landing and stretch on take-off that keep volume, lean
into speed and turns, dust on jump, landing and at a run, hover sparks, controller rumble on landing,
hover, spin and hits, a short hit-stop and camera shake on stomps and damage, and sounds on the same
frame as the action.

### Measured results

Measured by Play Mode tests that drive the real controller at a fixed 60 frames a second.

| Measurement | Target | Result |
|---|---|---|
| Held jump height | 2.2 m | within 2.1 to 2.5 m |
| Held jump air time | about 0.7 s | within 0.6 to 0.95 s |
| Tapped jump height | well under half | within 0.3 to 1.1 m |
| Time to top speed, time to stop | 0.13 s, 0.09 s | at top speed by 0.25 s, stopped by 0.15 s |
| Running jump distance | about 4 m | within 3.5 to 5.5 m |
| Running jump with hover | several metres more | 3.5 to 7 m more than the plain jump |
| Longest flight there is (jump, the spin's lift on the way down, then the hover) | under the width of every locked bridge of level 2 (13.3 m and up) | 11.8 m from a jump at the edge, 12.1 m from a jump five frames after it |
| Height added by hover | almost none | under 0.6 m |
| Jump just after a ledge (0.07 s) | works | works |
| Press 0.3 s after a ledge | becomes a hover | becomes a hover |
| Press just before landing | full jump on touchdown, hover not spent | passes |
| Hover per airtime | one, refilled on landing | passes |
| Air spin | one upward pop per airtime | passes |
| Riding a moving platform | no slide | under 2 cm over a full trip |
| Riding a rising platform | feet stay on it | within 10 cm |
| Running down a 25 degree ramp | no hopping | 0 airborne frames |
| Stick direction | relative to the camera | passes |

The tests found real faults along the way, which is what they are for:

- The hover first added about 0.6 m of height, enough to skip jumps the level meant to be hard. The
  starting lift went from 2.0 to 1.2 m/s.
- A teleport (respawn) left the late-jump window open, so the first press after a respawn in mid-air was
  a full jump. Fixed.
- One enemy's patrol began right against a crate. Moved.

## Graphics

URP with HDR, 4x MSAA plus SMAA, soft shadows with 4 cascades at 4096, neutral tone mapping, bloom,
colour grading, vignette, distance fog and a procedural sky. The browser uses the same tier as Windows.

Art pass of 2026-12-24 (all Meshy, one shared style): the hero plus 15 models now replace the
primitives: floating island, stone slab, two trees, rocks, bush, gear, power cell, checkpoint lamp,
beacon tower, rust-bug, crate, hover platform, scrap pile and windmill. Islands are built from the Meshy
island, stretched to the planned size with the top pressed flat, and that same mesh is the collider, so
what the hero stands on is what is drawn. Every piece falls back to its old primitive if a file is missing.

My honest read of the look now: a coherent stylised game, a large step up from the blockout. Still
plain: the clouds (primitive blobs), the grass top (one flat tiling texture), and nothing in the scenery
moves (windmill blades, platform propellers and bug legs are static).

## Tests

- Edit Mode, 7 tests (`MoveMathTests`): dead zone, jump maths, gravity phases, acceleration times, hover curve, camera-relative input.
- Play Mode, 29 tests: 14 on the motor in a bare arena (`MotorTests`), 15 on the generated level (`LevelTests`: title card, pickup counts, falling, a hit costing a heart, stomp, losing the last heart, spiked bug, pause, hints, gears healing, both pad jumps, crumbling slab, sweeper, crate, win condition).
- Final runs (2026-12-24, finishing pass): Edit Mode 7 of 7. Play Mode 32 of 32, twice in a row, after the code review fixes (pause with a direction held, knock-back no longer a stomp, nothing fires while paused, volumes saved on closing the pause menu, wrapping hint lines).
- Level 2 (2026-12-24, puzzle pass): 3 more Edit Mode tests on the pipe rules (`PipeMathTests`) and 31 Play Mode tests (`Level2Tests`). The puzzle tests press the real stick and buttons: spins on the plates until the vent blows and the hero rides it to the ledge; a search over every way to turn the plates that proves each pipe room starts dry, can be solved, and takes at least six spins; valves opened and shut by a spin; the high valve tried from a weak vent and from a jump (out of reach) and then from its own vent with another shut (reached); two open vents reaching neither the cell nor the step, one alone reaching both; a search for the shortest way to park the carts (12 pushes), then those pushes made one by one until the bridge wakes; a cart stopping at another cart and at the end of its rails; the wheel that sets the carts back. One of the last two tests takes the longest jump the hero has to each of the four locked bridges while it is asleep, and checks that the hero comes down more than half a metre short and falls past the far island without a foothold; the other wakes each bridge and walks the hero across it from one island to the next, and fails if the bridge is left asleep. That jump is not the obvious one: a hover from the top of the jump with a spin after it flies 10 to 11 m, while the spin's lift 45 frames after the jump and the hover 27 frames after that flies 11.8 m, and 12.1 m when the jump itself comes five frames after the edge. Those frames are the best of every pair of timings in a simulation of the motor's rules, and the game gave the same distances. Before this pass a plain jump and hover crossed the cart yard's bridge, and a good long jump crossed the bells' and the arena's. Two more tests cover links of the route that had none: the gantry's timed bridge (5.5 s) is crossed by a run that starts half a second after the plate is pressed, with 0.77 s left (the run itself takes 4.2 s, and the test fails when the start is two seconds late), and the mill's four crumbling slabs carry a straight run to the pipe yard. Run after the last change: Edit Mode 10 of 10, Play Mode 68 of 68, console clean.
- Materials (2026-12-24): the builder now writes its see-through and glowing materials the way the Editor itself writes them. Before, the files disagreed with what the Editor held in memory: it corrected the blend of the see-through ones when it loaded them and then wanted to save them again, so a test run left material files changed; and it switched the glow of level 2's belt arrows off whenever it reloaded that material (reproduced: a web build made after a reload showed dull arrows, while the published game shows them glowing). The arrows now use plain alpha blending with the glow declared, so the glow shows on the arrows only. Checked after the fix: every generated material reimported, none left for the Editor to rewrite, the arrows glow and the sleeping bridges are clearly visible in Play Mode pictures, and a full test run changes no file.
- Level 3 (2026-12-24): 22 Play Mode tests (`Level3Tests`); what levels 2 and 3 share moved to `SteamLevelTests`. A search over every way to turn the plates proves each pipe yard can be solved with every outlet fed and the cracked pipe dry, and that it takes 7 to 11 spins at best (rust yard 10, twin yard 11, leaking yard 7, great yard 9). Other tests spin on a rusted plate (it stays), on a twin (both turn), open the leak (the bridge loses its pressure) and ride the two vents the yards feed. In the boiler room each ledge is reached from its vent in the right state and stays out of reach with one more vent open. The cart yard is solved by search and then pushed through with the real stick. All five locked bridges are jumped at with the longest jump there is, and walked once awake.
- Puzzle pass (2026-12-25): 3 more Edit Mode tests (`BellLockTests`: the lamp rule, and that a player who rings only orders that fit the board needs exactly 2n - 2 rounds at worst, four for three bells and six for four, while ringing blind takes 12.5 on average for four) and 20 more Play Mode tests. Every lookout is entered, checked to hold its whole board in frame, and left again. A solved light yard pays off once. The stuck line waits its time and goes when the puzzle is done. The great yard has one answer among 262,144 settings, no idle plate, and a player who always takes the move that shows most is done within twice the best answer in under 15% of tries; the same mark holds for level 4's lift and grand yards and its last chimes (25% for the first chimes, which teach). Each ring of chimes has a chime with one wire and exactly one set of strikes. The loop yard's best answer is 16 to 20 pushes and under 5% of its settings are dead ends. The lamp bells are rung by colour (which must not open them), the board is read back, and the right order opens the bridge. The log counts a push, the wheel, plate turns and bells, stops counting at a solved puzzle, opens from the pause menu, lists every puzzle in order, fits a page 1000 wide, and is still there from the next level. Run after the last change: Edit Mode 19 of 19, Play Mode 131 of 131, console clean.
- Level 4 (2026-12-25): 6 Edit Mode tests on the beam rules (`BeamMathTests`) and 18 Play Mode tests (`Level4Tests`). A search over every way to turn the mirrors proves each light yard has exactly one answer, that it starts with no crystal lit, and that an alarm lamp can be struck (in half of all settings of the two larger yards). The chimes are solved by search and struck. A spin beside a mirror turns it, a rusted one stays, twins turn together. The lift stands still until its yard is solved, then carries the hero to the top; a jump from its foot reaches under 5 m. An arc costs a heart and a hero 1.6 m up is clear of it. All five locked bridges are jumped at with the longest jump and walked once awake. Three more tests joined level 3 after its code review (the boiler lamps and the boiler cell).
- Body physics (2026-12-25): 12 Edit Mode tests (`BodySwayTests`) drive the spring with the speeds the motor's own rules give the feet: a start (the body hangs back while the feet gain speed, swings past the lean of the run once, settles into it), a stop, a run turned round, a side step from a stand, a circle held either way (the body leans to the inside), the head against the body (further and later), the same sway at 30 and at 240 frames a second, the jump of a respawn (no lurch), the skid rule and the stride. 6 Play Mode tests (`BodyTests`) use the real hero in level 1. The same start is run with a weightless body and with the tuned one, the animation at the same point in both: the neck is left more than 3 cm further behind, and the two agree again once the run is steady. A pause in the middle of a lean leaves a spine bone turned from the Animator's pose by its share (this failed before a fix: the Animator poses the bones again while time stands still, which straightened the hero in the pause menu). Two seconds of wiggling and two of rest leave the neck within 3 mm of where it stood. A teleport does not throw the body. The stick thrown back at a run skids (dust, legs planted), and the hero is at full speed the other way in the motor's own 0.4 s. The run layer's weight and pace follow the square root of the speed and are nil in the air. Run after the last change: Edit Mode 31 of 31, Play Mode 137 of 137, console clean.
- Hints and looks (2026-12-25): 14 more Play Mode tests. `EveryPuzzle_ShowsItsRule_HelpsAfterAMinute_AndItsArrowLeadsToTheAnswer` runs in each level: at every puzzle it checks the rule on screen, the help line and the arrow after 60 s, then does what the arrow says with the real pieces until the puzzle is solved, so a puzzle that could not be solved, or an arrow that led nowhere, fails it. Level 1 joined the tests the other levels share (lookouts, the puzzle log) and its two timed bridges are run from their plates with a second to spare. A chime test holds the cables: one for each wire, glowing for the chime the hero is beside and for a strike. `Nothing_IsABareShapeInAPlainColour` runs in each level: every slab is the platform model with its steel and its glow, every ghost is see-through, and no flat face of a plain shape is left without a picture. Final run: Edit Mode 31 of 31, Play Mode 151 of 151.
- Review fixes (2026-12-25): one more Play Mode test, and four made stricter. `EastStone_IsNotDoneWith_UntilItsCellIsFetched_AndTheHeroIsBack` walks back to the fork without the cell, finds the stone still at work with its help, and only calls it done with the cell taken and the hero back. The arrow test now fails a guide that gives up with work left, checks the blocks of the way on before it goes there, and at every yard of pipes and mirrors turns pieces out of place and follows the arrow to the answer a second time. Level 2's cart test walks into the parked yellow cart (nothing moves, the bridge stays) and then spins the wheel (the carts go back, the bridge goes, the rule returns). Level 3's log test holds that a solved yard's clock stands still and runs on once the yard is undone. Final run: Edit Mode 31 of 31, Play Mode 152 of 152.
- Two old tests had been passing by luck and were rewritten in that pass. The walk against level 2's belt held the stick to the right while the camera turned to follow, so the hero curved off the belt and the test read his place in mid fall. The arc test of level 4 could meet a burst in its last frames. Both showed up only when new tests moved the clock that belts, burners and arcs share.

Earlier runs were not all green, and it is worth knowing why. After the PC crash the machine ran faster
and three tests began failing: they counted frames while the respawn fade and hit-stop run on the wall
clock. Those tests now wait on the event itself. One more intermittent failure was the enemy against the
crate, above.

## Build

- Windows 64-bit player: **built**, `Build/Windows/TinkerTrek.exe`, 134 MB, 0 errors, about 6 minutes (first build; shader variants). The 510 warnings are Unity's own shaders being stripped for this render pipeline, none from game code.
- Smoke run: the executable started headless and ran 12 seconds with 0 errors or exceptions in its log. That proves it starts, not that it plays well; it was not run with graphics or a controller.
- `Build/` is git-ignored, so the build is on this PC only.
- Browser build: **built**, `Build/Web`, 28 MB download (gzip) with the new art, 0 errors, about 2 minutes after the first one.
  Command: `unity command build run --target WebGL --output-path Build/Web --confirm true`.
- Checked in Chrome (WebGL 2) from a local server: title card, start, running, jumping, gear pickup (4 of 23
  collected), falling and respawn all work with the keyboard; no console errors; about 144 frames a second
  on this PC; post-processing confirmed on (switching it off visibly flattens the picture).
- The browser uses the same PC quality tier as Windows. It defaulted to the mobile tier (80% resolution);
  the level builder now sets the tier.
- One harmless console warning remains: Unity's FSR upscaling shader is not available in WebGL 2. Nothing uses it.
- **Unexplained:** the very first browser build, made right after the module was installed, drew the sky and
  HUD but no world. Every build since draws correctly and I could not reproduce it, so the cause is not
  pinned down. If it comes back, rebuild once and tell me.
- To serve it locally: `python -m http.server 8766 --directory Build/Web`, then open `http://127.0.0.1:8766`.
  Opening `index.html` from disk does not work. Chrome caches the build files hard; reload with Ctrl+F5.

## What I could not check

- **The gamepad inside a browser.** I can press keys in Chrome but not controller buttons. Unity's notes say
  a pad only appears after a button press on the page, and that pad support in browsers should be tested early.
- Browsers other than Chrome.
- Rumble on your controller; the code calls it, nothing confirmed it.
- Frame rate on a weaker machine or a phone. The browser holds 144 frames a second on the owner's PC; the page renders at the screen's full pixel density, which a slow device may not keep up with. Windows was not measured.
- The pause menu with a controller (d-pad or stick, A, Start): tested through the input override and with the keyboard in Chrome, not with a real pad.
- The camera in tight spaces; the level is open, so camera collision has had little to do.
- Screenshots were taken through the camera in a headless Editor and are soft; they show layout and colour, not final sharpness.
- Level 2 from start to beacon. Every piece and every puzzle solution is driven by a test, and each room was looked at in Play Mode pictures, but nobody has played the level through, so how hard the puzzles feel and how long a run takes are not known. Three guesses of mine to check by playing: whether the weak vents' quick bounce is pleasant, whether the reach to the high valve is fair, and whether the cart yard explains itself.
- Level 3 from start to beacon. As with level 2, every puzzle is solved by a test and every room was looked at in Play Mode pictures, but nobody has played it through. Unknown until someone does: how hard the puzzles feel, whether the hints say enough, how long a run takes, and whether the belt against two burners is fair. A cell missed in the boiler room cannot be fetched after leaving by the way out, since both need the same vent; it hangs in that vent's path so it is hard to miss.
- Level 4 from start to beacon. Every puzzle is solved by a test and every room was looked at in Play Mode pictures, but nobody has played it. Unknown until someone does: how hard the three light yards and the chimes feel (the yards have 3, 4 and 5 turns to find among 8, 32 and 64 settings), whether jumping an arc feels fair, and how the lift rides with a real player on it.
- **Whether the puzzles are fun.** The puzzle pass was judged by search, by simulated players and by pictures. Those can say a puzzle has one answer, cannot be fiddled through and shows its whole board; they cannot say it is enjoyable, that the lamp bells explain themselves, or that a minute (two, before 2026-12-25's hint pass) is the right wait before the help. Only play tells that, and the puzzle log in the pause menu is there to bring the numbers back: time, moves, resets and hints for each puzzle.
- The simulated player takes the move that shows the most progress and never looks ahead. A real player looks ahead a little, so the 0 to 4% measured for the exam yards is a floor for how often fiddling works, not a forecast.
- The new hover gauge while it drains (the ring emptying, turning red, the propeller spinning): the pictures show it full beside the hero. The hit clip was looked at in one frame.
- **The chimes with a player at them.** The cables, the flash and the help were looked at in pictures and walked by tests; whether they make the rule plain is for a player to say.
- Levels 1 and 2 after their rails and clouds became models (the pipes went back to thin shapes): the tests pass, but I only looked at pictures of level 3.

## Known gaps

- Animation: idle, run, jump, hover, the flinch after a hit and the win celebration are real clips; spin and landing have no clips of their own (they use squash, lean and rotation). The propeller on the model does not spin. The enemy waddles (rocks and hops) but its legs do not move.
- Sound (2026-12-24): 10 effects and one 60 s music loop generated with Unity AI (ElevenLabs Sound Effects V3 and Music v2.5), style "toy robot, metallic" and "funky junkyard band", chosen by the owner. Effects are loudness-matched copies (about -20 LUFS) in `Assets/Game/Audio/Resources/Audio`; originals, prompts and job ids are in `UnityCliGeneratedAssets/Generations`. The hover whirr loops while hovering. Checked by measurement (length, clipping, loudness) and in Play Mode; only the jump pilot was listened to by the owner, the rest has not been judged by ear. The music file ends with 0.19 s of silence, so the loop point may be audible.
- Movement and camera were slowed on 2026-12-24 at the owner's request (run 6 to 5 m/s, longer acceleration and turn, slower jump arc with the same height and reach, gentler camera); not yet played by the owner. The new sections are covered by Play Mode tests for each piece and for both bounce-pad jumps, but nobody has played the whole route from start to beacon.
- The length of a run has not been timed by a person: the target is about five minutes. The owner's run of the 15-section version took 1:18 and of the 19-section version 11 minutes (first play, published build).
- Puzzle pieces: the bells and the dots over them are the bell model; a coloured slab, a cart's plate and the tile under a board bell are the platform model in their colour (2026-12-25; the slabs were a blank white tile, tinted); the floor plates reuse the sweeper hub model as a rim with a coloured, riveted disc; the small tiles of the bell board and beside the flip plates are still the tile model in one colour.
- The help comes after the same minute at every puzzle. A long one (level 3's cart yard takes 18 pushes at best) will show its arrow to most players before they are done, and at the board bells the arrow gives the order outright. The wait is one number for each puzzle (`stuckAfter`) if some should hold back longer.
- A yard of pipes or mirrors can still be undone after it is solved, by a spin on a plate or beside a mirror, and its bridge goes with it. The rule, and the help of a player who was already stuck there, come back at once; only the carts are held once parked.
- In level 3's boiler room a hero up on one ledge can be shown the wheel on the other ledge, which they cannot reach from there. The arrow moves to the vent below that wheel as soon as they drop to the floor.
- Four levels, all open from the title; none is locked behind the one before, and all play level 1's music. Saving covers the best time of each level and the two volumes only.
- Plain shapes (2026-12-24 pass, no new art bought): the plates under the pipes are now the walkway model (stone slabs where rusted), the pole under a high valve is the windmill tower, the pressure lamps are small bells on a walkway bar, and the flat coloured faces (floor plate caps, cart plates, twin frames) carry a riveted panel texture. On 2026-12-25 the pipes (straight, elbow and cross pieces with flanges), the rails and the clouds became Meshy models; later that day the pipes went back to thin copper shapes at the owner's word, and the pipe models stay in the project unused. Still built from plain shapes: the pipes and the chime cables, the slag, the belt arrows, the beam and the arcs (drawn lines), the caps of the floor plates and the frames of twins (with the riveted panel), and the five small spikes on level 1's spiked crab.
- Level 2's cart yard can be shunted into a corner (30 of its 210 reachable positions have no way out), which is why a wheel beside it sets the carts back. Level 3's loop yard: 48 of 1,680, all of them four carts in a square.
- Bells and carts are told apart by colour alone (red, yellow, blue, green), which a colour-blind player may not manage. A mark or a shape on each would fix it.
- The notes of the lamp bells and the board's count are synthesised, like the solve chime; they were not generated with Unity AI.
- The plain follow camera loses the hero off the top of the picture for about half a second on the first bounce of a 7 m pad. It was so before the puzzle pass; the lookouts have their own lift for a hero thrown high.
- The skid's scrape is synthesised noise, not a recorded sound (no Unity AI credits were spent on it), and there is no skid pose: the legs stand still under the dust while the body is thrown back.
- At a full run the feet still cover less ground than the body: at its pace the run clip's feet travel about 1.1 m a second over the ground, and the hero runs 5. The model's legs are short; `stepRate` in `MoveTuning.cs` quickens the patter. What changed is the walk, which no longer plays the run in slow motion.
- In level 1 the log's "Red and blue" covers the stone in the east only, where a player can be stranded: presses of the west plate are not counted.
- Level 1's locked bridges are narrower than the longest jump. They were sized against a jump and hover (9 m). Measured on 2026-12-24 they cross 11.3 to 11.75 m of open air (the arena's, both bell bridges and two plate bridges), and the longest jump flies 11.8 to 12.1 m, so a player who finds that jump can pass those puzzles without solving them. I measured the widths; I did not try the jump in level 1. Level 2's bridges were widened for this; level 1 was left as the owner played it.
- The bridge test covers the hero's own moves. A stomp bounce and the hop after a hit are both weaker than a jump and need something to touch, and nothing stands over a locked gap, so I do not expect either to add reach; no test tries them.
- HUD (2026-12-25): the gear, cell and heart icons are pictures of the game's own models with a dark outline, and they pop when a count changes. The hover gauge is a ring with a small propeller that follows the hero.
- The HUD and title use the Fredoka font. The title has no logo art: the name is set in that font.

## What would lift it next

| # | What | How | Why |
|---|---|---|---|
| 1 | Listen to the sound set and music in play; redo any that do not fit | Unity AI (about 2 credits an effect, 27 a track) | Generated 2026-12-24, judged by measurement only |
| 2 | Music for levels 2, 3 and 4 | Unity AI (about 27 credits each) | They all play level 1's loop |
| 3 | Moving scenery: spinning windmill and propellers, walking bug legs | Split or rig the models | Nothing in the scenery moves |
| 4 | Grass detail | Meshy or shader work | The island tops are flat textures |
| 6 | Widen level 1's locked bridges to 15 m, as in level 2 | Level builder and `LevelTests` | The longest jump (12 m) clears their 11.3 to 11.75 m, so its bells, arena and plates can be skipped |

## Licences for a public release (checked 2026-12-24)

- **Meshy.** The account has monthly credits, so it is on a paid plan. Meshy's help pages say paid plans own
  their models and may use them commercially without a credit line; free-plan models are CC BY 4.0 and need
  one. I read the help pages and a search summary, not the full Terms of Use.
- **Unity AI.** Unity's third-party AI terms say Unity and the model providers claim no ownership of what is
  generated, and its guiding principles say you own your outputs. I found no page naming ElevenLabs
  specifically, and no plain "commercial use" sentence, so read the current terms before selling the game.
  A free browser release is the low-risk case.
- Nothing in the game uses another game's name, characters, art, music or levels.

## Decisions waiting for you

1. Say whether to publish the build with the hints, the chime cables, the new platforms and the thin pipes (a Netlify deploy and a push). Until then the published game is the one before them.
2. Play levels 2 to 4 and say which puzzles were fun, which were a chore and which were unclear, and whether a minute is the right wait before the help. The puzzle log in the pause menu has the numbers (left and right turn to the other levels).
3. Look at the new platforms and plates and say what else still looks unfinished.
4. A cart yard with every cart parked now holds its carts until its wheel is spun (level 2's took its bridge back from a player walking straight at it). Say if you would rather the carts stayed loose.

Done since the first version of this report: Web Build Support installed by the owner, Windows build played
with a controller, Unity CLI updated to 1.4.0 and the AI plugin to 0.4.0-beta.1, branch pushed.

## Spend

Meshy: 1,274 credits in total (1,500 to 226). On 2026-12-25 the owner set the limit to the whole balance; that round spent 411: 17 concept images 153, 17 models 255 (heart, cloud, four pipe pieces, rail, and ten pieces for level 4; the tee pipe is not used, since a tee is built from two straight pieces) and one hit clip 3. Before that: 863 credits (1,500 to 637). First session 35; art 828 of the ceiling (raised by the owner from 500 to 1,000 on 2026-12-24): 34 concept images 306, 34 models 510 (the valve wheel and the cart for level 2's puzzles are the last two, 48 credits), four clips 12 (the hover clip is the newest; jump and celebration are in the game, the first air clip was not used). Unity AI: 47 credits (1,000 to 953): 10 sound effects at 2 each, one music track 27. Nothing bought. The puzzle pass of 2026-12-25 spent no credits of either, and neither did the hints, chimes, platforms and pipes after it.
