using System.IO;
using UnityEditor;
using UnityEngine;

namespace TinkerTrek.EditorTools
{
    /// <summary>
    /// The layout of level 1, "Scrapyard Skies". Heights are the walkable top of each piece.
    /// Reach used for the gaps: a full jump clears about 4 m, a jump plus hover about 9 m.
    /// </summary>
    public static partial class LevelBuilder
    {
        static void Level()
        {
            if (level == 2) { Level2(); return; }
            if (level == 3) { Level3(); return; }
            if (level == 4) { Level4(); return; }
            // 1. Start island: room to run, turn and jump
            Island("Start", new Vector3(0f, 0f, 0f), new Vector3(14f, 5f, 14f));
            Tree(new Vector3(-4.5f, 0f, 3.5f), 1.2f, leaf);
            Tree(new Vector3(4.8f, 0f, -4f), 1f, leafB);
            Rock(new Vector3(5f, 0f, 4.5f), 1.1f);
            Rock(new Vector3(-5.2f, 0f, -4.6f), 0.8f);
            GearArc(new Vector3(0f, 0.7f, 2.5f), 3.2f, 5);
            Hint(new Vector3(0f, 0f, -1f), 4.5f, "Left stick to move.  A (or Space) to jump: hold it longer to jump higher.");

            // 2. Stepping stones up to the second island
            Block("Step1", new Vector3(0f, 0.6f, 10f), new Vector3(3f, 1f, 3f), stone);
            Block("Step2", new Vector3(2.6f, 1.3f, 14.6f), new Vector3(3f, 1f, 3f), stone);
            Block("Step3", new Vector3(0f, 2f, 19.2f), new Vector3(3f, 1f, 3f), stone);
            Gear(new Vector3(0f, 1.5f, 10f));
            Gear(new Vector3(2.6f, 2.2f, 14.6f));
            Gear(new Vector3(0f, 2.9f, 19.2f));

            // 3. Bug meadow: first enemies, first power cell on a crate stack
            Island("Meadow", new Vector3(0f, 2f, 27.5f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(-3.6f, 2f, 23.6f), 20f);
            Bug(new Vector3(-3f, 2f, 28f), new Vector3(6f, 0f, 0f));
            Hint(new Vector3(-2f, 2f, 24.5f), 3.5f, "Jump on a rust-bug, or press X (or E) to spin into it. A touch costs a heart.");
            Bug(new Vector3(2.5f, 2f, 31f), new Vector3(0f, 0f, -4.5f));
            Block("Crate", new Vector3(-3.4f, 3.5f, 31.2f), new Vector3(2.2f, 1.5f, 2.2f), wood);
            Cell(new Vector3(-3.4f, 4.5f, 31.2f));
            Tree(new Vector3(3.8f, 2f, 24.2f), 1.1f, leaf);
            GearLine(new Vector3(-1f, 2.7f, 26f), new Vector3(1.4f, 0f, 0f), 3);

            // 4. Ferry: a moving platform to the east
            Platform(new Vector3(7.6f, 2f, 27.5f), new Vector3(3f, 0.5f, 3f), new Vector3(8f, 0f, 0f), 6f, 0f);
            GearLine(new Vector3(9f, 3f, 27.5f), new Vector3(2.5f, 0f, 0f), 3);

            // 5. Windy ledge, then the long hover gap with the second cell in the middle of it
            Island("Ledge", new Vector3(23.5f, 2f, 28.5f), new Vector3(9f, 6f, 10f));
            Rock(new Vector3(26.3f, 2f, 25.3f), 0.9f);
            CheckpointAt(new Vector3(21f, 2f, 29.5f), 0f);
            GearLine(new Vector3(23.5f, 3f, 30.5f), new Vector3(0f, 0f, 1.4f), 2);
            Hint(new Vector3(23.5f, 2f, 31.5f), 3f, "Too far for a jump: press A again in the air to hover across.");
            Gear(new Vector3(23.5f, 3.9f, 34.6f));
            Cell(new Vector3(23.5f, 4.1f, 36.7f));
            Gear(new Vector3(23.5f, 3.6f, 38.8f));

            // 6. Workshop island: more bugs, then the climb
            Island("Workshop", new Vector3(23.5f, 2f, 45.5f), new Vector3(11f, 6f, 11f));
            CheckpointAt(new Vector3(20.2f, 2f, 42f), 0f);
            Bug(new Vector3(20.5f, 2f, 46f), new Vector3(6f, 0f, 0f));
            Bug(new Vector3(25.4f, 2f, 48.6f), new Vector3(-5.5f, 0f, 0f));
            Tree(new Vector3(27.6f, 2f, 41.6f), 1.2f, leafB);
            Block("Climb1", new Vector3(28f, 3.5f, 49f), new Vector3(2.6f, 1.5f, 2.6f), wood);
            Block("Climb2", new Vector3(28f, 5f, 53.5f), new Vector3(3f, 1f, 3f), stone);
            Gear(new Vector3(28f, 4.4f, 49f));
            Gear(new Vector3(28f, 5.9f, 53.5f));
            Platform(new Vector3(23.5f, 5f, 55.5f), new Vector3(3f, 0.5f, 3f), new Vector3(0f, 3.5f, 0f), 6f, 0.25f);

            // 7. Lookout, with a cell on a perch that needs the hover
            Island("Lookout", new Vector3(23.5f, 8.5f, 63f), new Vector3(10f, 7f, 10f));
            CheckpointAt(new Vector3(20.6f, 8.5f, 59.6f), 0f);
            Block("Perch", new Vector3(34.5f, 8.5f, 63f), new Vector3(3f, 1f, 3f), stone);
            Cell(new Vector3(34.5f, 9.5f, 63f));
            GearLine(new Vector3(29.6f, 9.8f, 63f), new Vector3(1.5f, 0f, 0f), 3);
            Tree(new Vector3(19.8f, 8.5f, 66.4f), 1f, leaf);
            Bug(new Vector3(26f, 8.5f, 65.6f), new Vector3(-4f, 0f, 0f), true);
            Hint(new Vector3(23.5f, 8.5f, 61f), 3f, "Spiked bugs can't be stomped: spin into them with X (or E).");
            Hint(new Vector3(18.6f, 8.5f, 63f), 2.5f, "Land on a spring pad and it throws you high.");

            // 8. Spring garden: the first bounce pad throws the hero up to the next island
            Block("PadStone", new Vector3(14.5f, 8.5f, 63f), new Vector3(5f, 1f, 3f), stone);
            Pad(new Vector3(13.2f, 8.5f, 63f), 6.5f);
            Gear(new Vector3(13.2f, 10.8f, 63f));
            Gear(new Vector3(12.9f, 12.6f, 63f));
            Gear(new Vector3(12.2f, 14.3f, 63f));
            Island("Springs", new Vector3(6.5f, 13f, 63f), new Vector3(9f, 6f, 9f));
            CheckpointAt(new Vector3(9.3f, 13f, 60.4f), 0f);
            Bug(new Vector3(4f, 13f, 60.8f), new Vector3(3.5f, 0f, 0f));
            Pad(new Vector3(3.8f, 13f, 65f), 5f);
            GearLine(new Vector3(3.8f, 15.5f, 65f), new Vector3(0f, 1.2f, 0f), 3);
            Tree(new Vector3(9.6f, 13f, 65.8f), 0.9f, leafB);

            // 9. Crumble bridge: slabs that drop away, with a cell on a safe stone off to the side
            Hint(new Vector3(6.5f, 13f, 66.6f), 2.6f, "Orange slabs crumble under you: keep moving.");
            Crumble(new Vector3(6.5f, 13f, 70.2f));
            Crumble(new Vector3(8f, 13f, 73.8f));
            Crumble(new Vector3(6.5f, 13f, 77.4f));
            Crumble(new Vector3(5f, 13f, 81f));
            Gear(new Vector3(6.5f, 14f, 70.2f));
            Gear(new Vector3(8f, 14f, 73.8f));
            Gear(new Vector3(6.5f, 14f, 77.4f));
            Gear(new Vector3(5f, 14f, 81f));
            Block("CellStone", new Vector3(12.6f, 13f, 75.6f), new Vector3(2.6f, 1f, 2.6f), stone);
            Cell(new Vector3(12.6f, 14f, 75.6f));

            // 10. Foundry: jump the sweeper's arms, smash the crates, and take the cell off the hub
            Island("Foundry", new Vector3(6.5f, 13f, 89.5f), new Vector3(13f, 6f, 13f));
            CheckpointAt(new Vector3(2.6f, 13f, 84.6f), 0f);
            Hint(new Vector3(4.6f, 13f, 84.4f), 3f, "Jump the sweeper's arms. A spin smashes the glowing crates. Every 20 gears wins back a heart.");
            SweeperAt(new Vector3(6.5f, 13f, 89.5f), 4.6f, 70f, 2, 1.4f);
            Cell(new Vector3(6.5f, 15.4f, 89.5f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Gear(new Vector3(6.5f + Mathf.Sin(a) * 3.2f, 13.7f, 89.5f + Mathf.Cos(a) * 3.2f));
            }
            BreakCrate(new Vector3(2.8f, 13f, 93.2f), 3);
            BreakCrate(new Vector3(10.2f, 13f, 93.2f), 3);
            BreakCrate(new Vector3(10.2f, 13f, 85.8f), 3);

            // 11. The ascent: a rising ferry, one more spring, and the beacon on the summit
            Platform(new Vector3(6.5f, 13f, 98.2f), new Vector3(3f, 0.5f, 3f), new Vector3(0f, 2.5f, 7f), 7f, 0f);
            GearLine(new Vector3(6.5f, 14.6f, 100f), new Vector3(0f, 0.8f, 2.2f), 3);
            Block("PadStone2", new Vector3(6.5f, 15.5f, 109.2f), new Vector3(3f, 1f, 3f), stone);
            Pad(new Vector3(6.5f, 15.5f, 109.2f), 6.5f);
            Gear(new Vector3(6.5f, 18.5f, 109.6f));
            Gear(new Vector3(6.5f, 20.6f, 110.4f));
            Island("Summit", new Vector3(6.5f, 20f, 117.5f), new Vector3(11f, 7f, 11f));
            CheckpointAt(new Vector3(3.4f, 20f, 113.6f), 0f);
            Bug(new Vector3(4f, 20f, 116.5f), new Vector3(5f, 0f, 0f));
            Bug(new Vector3(9f, 20f, 118.5f), new Vector3(-5f, 0f, 0f), true);

            // 12. Quick bridge: a plate at the back of the summit wakes a bridge for a few seconds
            var yellow = Lit("PhaseYellow", new Color(1f, 0.78f, 0.2f), 0.4f, 0f, new Color(1f, 0.7f, 0.1f) * 0.4f);
            var yellowGhost = Ghost("PhaseYellowGhost", new Color(1f, 0.78f, 0.2f));
            var quick = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                quick[i] = Slab(new Vector3(6.5f, 20.05f, 124.75f + 4.5f * i), new Vector3(2.6f, 0.4f, 4.5f), yellow, yellowGhost, false);
            var quickPlate = PlateAt(new Vector3(6.5f, 20f, 113.6f), yellow, quick, new PhaseBlock[0], 6.5f);
            var summit = SiteAt(new Vector3(6.5f, 20f, 117.5f), new Vector2(5.5f, 5.5f), 4f, new Vector3(6.5f, 20f, 138f), 3f);
            Words(summit, "Quick bridge", "The yellow plate wakes the bridge, but not for long.",
                "Not quick enough? Clear the bugs out of your way first, then step on the plate and run.");
            PlatesOf(summit, new[] { quickPlate }, quick);
            GearLine(new Vector3(6.5f, 20.8f, 125f), new Vector3(0f, 0f, 3f), 4);

            // 13. Bell lock: ring three bells in the right order while a sweeper turns
            Island("Yard", new Vector3(6.5f, 20f, 141f), new Vector3(11f, 7f, 11f));
            CheckpointAt(new Vector3(3f, 20f, 137.3f), 0f);
            SweeperAt(new Vector3(6.5f, 20f, 141f), 3.3f, 75f, 2, 1.4f);
            var green = Lit("PhaseGreen", new Color(0.3f, 0.85f, 0.4f), 0.4f, 0f, new Color(0.2f, 0.9f, 0.3f) * 0.4f);
            var greenGhost = Ghost("PhaseGreenGhost", new Color(0.3f, 0.85f, 0.4f));
            var locked = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                locked[i] = Slab(new Vector3(6.5f, 20f, 149f + 3.5f * i), new Vector3(2.5f, 0.4f, 2.5f), green, greenGhost, false);
            const string bellRule = "Bells: press X (or E) beside each one, fewest dots first. A wrong bell puts them all out.";
            Words(BellLockAt(new[] { new Vector3(6.5f, 20f, 145f), new Vector3(10.2f, 20f, 143.5f), new Vector3(2.8f, 20f, 143.5f) }, locked), "First bells", bellRule,
                "Count the small bells over each one: ring the bell with one first, then two, then three. The arrow shows the next.");
            Hint(new Vector3(6.5f, 20f, 137f), 2.6f, bellRule);
            Cell(new Vector3(6.5f, 21f, 152.5f));
            Tree(new Vector3(10.6f, 20f, 137.4f), 1f, leafB);

            // 14. Red and blue: a plate swaps which colour is solid. The cell needs a detour and a swap back
            Island("Fork", new Vector3(6.5f, 20f, 162f), new Vector3(7f, 6f, 7f));
            CheckpointAt(new Vector3(4.6f, 20f, 160f), 0f);
            var red = Lit("PhaseRed", new Color(0.95f, 0.3f, 0.3f), 0.4f, 0f, new Color(1f, 0.2f, 0.2f) * 0.4f);
            var redGhost = Ghost("PhaseRedGhost", new Color(0.95f, 0.3f, 0.3f));
            var blue = Lit("PhaseBlue", new Color(0.3f, 0.5f, 1f), 0.4f, 0f, new Color(0.2f, 0.4f, 1f) * 0.4f);
            var blueGhost = Ghost("PhaseBlueGhost", new Color(0.3f, 0.5f, 1f));
            var size = new Vector3(2.5f, 0.4f, 2.5f);
            var reds = new[]
            {
                Slab(new Vector3(12.5f, 20f, 162f), size, red, redGhost, true),
                Slab(new Vector3(16f, 20f, 162f), size, red, redGhost, true),
                Slab(new Vector3(19.5f, 20f, 162f), size, red, redGhost, true),
            };
            var blues = new[]
            {
                Slab(new Vector3(6.5f, 20f, 168f), size, blue, blueGhost, false),
                Slab(new Vector3(6.5f, 20f, 171.5f), size, blue, blueGhost, false),
                Slab(new Vector3(6.5f, 20f, 175f), size, blue, blueGhost, false),
                Slab(new Vector3(24f, 21.5f, 167f), size, blue, blueGhost, false),
                Slab(new Vector3(24f, 23f, 170.5f), size, blue, blueGhost, false),
            };
            var forkPlate = PlateAt(new Vector3(6.5f, 20f, 163.5f), metal, blues, reds, 0f);
            Block("SwapStone", new Vector3(24f, 20f, 162f), new Vector3(4f, 1f, 4f), stone);
            var eastPlate = PlateAt(new Vector3(24f, 20f, 161.4f), metal, blues, reds, 0f);
            var eastCell = Cell(new Vector3(24f, 24f, 170.5f));
            // The fork itself: done with once the hero has gone on north. Its arrow leads to the cell in the east first
            var fork = SiteAt(new Vector3(6.5f, 20f, 162f), new Vector2(3.5f, 3.5f), 4f, new Vector3(6.5f, 20f, 179.5f), 2.5f);
            Words(fork, "Red and blue", "A plate swaps red and blue: red leads east to a power cell, blue leads on north.",
                "Fetch the cell in the east while red is solid. Then step on the plate here: blue wakes, and the way north with it.");
            PlatesOf(fork, new[] { forkPlate }, new[] { blues[0], blues[1], blues[2] }, eastCell, reds);
            // The stone in the east and the blue steps above it: a hero who is still out there after a while is stranded
            var east = SiteAt(new Vector3(24f, 20f, 166f), new Vector2(2f, 6f), 7f, new Vector3(6.5f, 20f, 162f), 3.5f);
            Words(east, "East stone", "The plate here swaps them too: blue steps climb to the power cell.",
                "A plate works every time you step onto it. Step on for the blue steps up to the cell, then off and on again to bring red back.");
            PlatesOf(east, new[] { eastPlate }, reds, eastCell, new[] { blues[3], blues[4] });
            GearLine(new Vector3(12.5f, 20.8f, 162f), new Vector3(3.5f, 0f, 0f), 3);
            GearLine(new Vector3(6.5f, 20.8f, 168f), new Vector3(0f, 0f, 3.5f), 3);

            // 15. The arena: the bridge wakes when every bug is gone
            Island("Arena", new Vector3(6.5f, 20f, 183f), new Vector3(11f, 7f, 11f));
            CheckpointAt(new Vector3(3f, 20f, 178.8f), 0f);
            var arena = new[]
            {
                Bug(new Vector3(3f, 20f, 181.6f), new Vector3(7f, 0f, 0f)),
                Bug(new Vector3(10f, 20f, 183.6f), new Vector3(-7f, 0f, 0f), true),
                Bug(new Vector3(3.5f, 20f, 186.4f), new Vector3(6f, 0f, 0f)),
                Bug(new Vector3(8.5f, 20f, 180.4f), new Vector3(0f, 0f, 6f), true),
            };
            arena[0].speed = 2.6f;
            arena[1].speed = 2.2f;
            arena[2].speed = 3f;
            arena[3].speed = 2f;
            var arenaBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                arenaBridge[i] = Slab(new Vector3(6.5f, 20f, 191f + 3.5f * i), size, green, greenGhost, false);
            var arenaLock = new GameObject("ArenaLock").AddComponent<ArenaLock>();
            arenaLock.transform.SetParent(world, false);
            arenaLock.bugs = arena;
            arenaLock.opens = arenaBridge;
            Words(ArenaSite(arenaLock, new Vector3(6.5f, 20f, 183f), new Vector2(5f, 5f)), "Arena", ArenaRule, ArenaStuck);
            GearLine(new Vector3(6.5f, 20.8f, 191f), new Vector3(0f, 0f, 3.5f), 3);

            // 16. Switchboard: each plate flips part of the bridge; two of the three make it whole
            Island("Switchboard", new Vector3(6.5f, 20f, 205f), new Vector3(9f, 7f, 9f));
            CheckpointAt(new Vector3(3.4f, 20f, 202f), 0f);
            var violet = Lit("PhaseViolet", new Color(0.7f, 0.4f, 1f), 0.4f, 0f, new Color(0.6f, 0.3f, 1f) * 0.4f);
            var violetGhost = Ghost("PhaseVioletGhost", new Color(0.7f, 0.4f, 1f));
            var board = new PhaseBlock[5];
            for (int i = 0; i < 5; i++)
                board[i] = Slab(new Vector3(6.5f, 20f, 213f + 4.5f * i), size, violet, violetGhost, i == 2);
            // Which slabs each plate flips, the nearest slab being 0. The pips beside a plate show its row of this table.
            int[][] wiring = { new[] { 0, 1, 2 }, new[] { 2, 3, 4 }, new[] { 1, 2, 3 } };
            Vector3[] plateAt = { new Vector3(3.6f, 20f, 205.5f), new Vector3(9.4f, 20f, 205.5f), new Vector3(6.5f, 20f, 202.6f) };
            float[] pipSide = { 1.35f, -1.35f, 1.35f }; // towards the middle of the island
            var flips = new Plate[wiring.Length];
            for (int i = 0; i < wiring.Length; i++)
            {
                var flip = flips[i] = PlateAt(plateAt[i], violet, System.Array.ConvertAll(wiring[i], k => board[k]), new PhaseBlock[0], 0f);
                flip.flip = true;
                flip.name = "FlipPlate" + (i + 1);
                Pips(flip.transform, new Vector3(pipSide[i], 0f, 0f), board.Length, wiring[i], violet);
            }
            var switchboard = SiteAt(new Vector3(6.5f, 20f, 205f), new Vector2(4.5f, 4.5f), 4f, new Vector3(6.5f, 20f, 236.5f), 2.5f);
            Words(switchboard, "Switchboard", "Each plate flips part of the bridge: the tiles beside it show which slabs. Make all five solid.",
                "Two plates do it. A slab flipped twice ends as it began, so pick the two plates that share only the middle slab. Follow the arrow.");
            PlatesOf(switchboard, flips, board);
            Tree(new Vector3(10f, 20f, 208f), 1f, leaf);

            // 17. Gauntlet: crumbling slabs, then a short timed bridge
            Island("Gauntlet", new Vector3(6.5f, 20f, 238f), new Vector3(7f, 6f, 7f));
            CheckpointAt(new Vector3(4.6f, 20f, 236f), 0f);
            Cell(new Vector3(8.6f, 21f, 237f));
            Crumble(new Vector3(6.5f, 20f, 244.5f));
            Crumble(new Vector3(8.5f, 20f, 248f));
            Crumble(new Vector3(6.5f, 20f, 251.5f));
            Crumble(new Vector3(4.5f, 20f, 255f));
            Crumble(new Vector3(6.5f, 20f, 258.5f));
            Gear(new Vector3(8.5f, 21f, 248f));
            Gear(new Vector3(4.5f, 21f, 255f));
            Block("RestStone", new Vector3(6.5f, 20f, 263.5f), new Vector3(4f, 1f, 4f), stone);
            CheckpointAt(new Vector3(5.1f, 20f, 262.3f), 0f);
            var dash = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                dash[i] = Slab(new Vector3(6.5f, 20f, 268f + 4f * i), size, yellow, yellowGhost, false);
            var dashPlate = PlateAt(new Vector3(7.4f, 20f, 264.3f), yellow, dash, new PhaseBlock[0], 5.5f);
            var rest = SiteAt(new Vector3(6.5f, 20f, 263.5f), new Vector2(2f, 2f), 4f, new Vector3(6.5f, 20f, 280.5f), 2.5f);
            Words(rest, "Dash bridge", "Another yellow plate: the bridge it wakes is gone in a few seconds.",
                "Step on the plate, then run and hop from slab to slab without stopping. Leave the gears: they will still be there.");
            PlatesOf(rest, new[] { dashPlate }, dash);
            GearLine(new Vector3(6.5f, 20.8f, 268f), new Vector3(0f, 0f, 4f), 3);

            // 18. The tower: a spring, a ledge, a rising ferry and one more spring
            Island("Tower", new Vector3(6.5f, 20f, 283f), new Vector3(9f, 7f, 9f));
            CheckpointAt(new Vector3(3.5f, 20f, 280f), 0f);
            Bug(new Vector3(4f, 20f, 283f), new Vector3(5f, 0f, 0f), true).speed = 2.4f;
            Pad(new Vector3(6.5f, 20f, 285.3f), 6.5f);
            Block("Ledge1", new Vector3(6.5f, 24.5f, 289.5f), new Vector3(4f, 1f, 4f), stone);
            Platform(new Vector3(6.5f, 24.5f, 293.7f), new Vector3(3f, 0.5f, 3f), new Vector3(0f, 2.5f, 7f), 7f, 0f);
            GearLine(new Vector3(6.5f, 26.1f, 295.5f), new Vector3(0f, 0.8f, 2.2f), 3);
            Block("Ledge2", new Vector3(6.5f, 27f, 304.7f), new Vector3(3f, 1f, 3f), stone);
            Pad(new Vector3(6.5f, 27f, 304.7f), 6.5f);

            // 19. The spire: four bells under a fast sweeper, then the beacon
            Island("Spire", new Vector3(6.5f, 31.5f, 313f), new Vector3(11f, 7f, 11f));
            CheckpointAt(new Vector3(3.4f, 31.5f, 309.2f), 0f);
            SweeperAt(new Vector3(6.5f, 31.5f, 313f), 3.3f, 75f, 2, 1.4f);
            Cell(new Vector3(6.5f, 33.9f, 313f));
            var last = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                last[i] = Slab(new Vector3(6.5f, 31.5f, 321f + 3.5f * i), size, green, greenGhost, false);
            const string lastRule = "Four bells this time: X (or E) beside each, fewest dots first.";
            Words(BellLockAt(new[] { new Vector3(2.5f, 31.5f, 313f), new Vector3(6.5f, 31.5f, 317f), new Vector3(9.3f, 31.5f, 310.2f), new Vector3(10.5f, 31.5f, 313.6f) }, last), "Last bells", lastRule,
                "Count the small bells over each one and ring them in that order, one to four. The arrow shows the next. Mind the arm.");
            Hint(new Vector3(6.5f, 31.5f, 308.6f), 2.4f, lastRule);
            Island("BeaconRock", new Vector3(6.5f, 31.5f, 335f), new Vector3(9f, 7f, 9f));
            BeaconAt(new Vector3(6.5f, 31.5f, 337f));
            Tree(new Vector3(3.2f, 31.5f, 337.4f), 1f, leaf);
            Tree(new Vector3(10f, 31.5f, 333f), 1f, leafB);
            Cloud(new Vector3(-14f, 16f, 190f), 10f);
            Cloud(new Vector3(28f, 24f, 230f), 11f);
            Cloud(new Vector3(-16f, 26f, 270f), 9f);
            Cloud(new Vector3(26f, 34f, 310f), 10f);
            FarIsland(new Vector3(-20f, 22f, 215f), 7f);
            FarIsland(new Vector3(30f, 28f, 285f), 8f);
            FarIsland(new Vector3(-18f, 36f, 330f), 7f);
            Tree(new Vector3(10.4f, 20f, 114f), 1.1f, leaf);

            // Scenery with no collision
            Decor("bush", new Vector3(-5.6f, -0.1f, 0.6f), 1.1f, 20f);
            Decor("bush", new Vector3(3f, -0.1f, 5.6f), 0.9f, 140f);
            Decor("scrap_pile", new Vector3(5.3f, -0.05f, -0.8f), 1.3f, 200f);
            Decor("bush", new Vector3(4.3f, 1.9f, 30.8f), 1f, 80f);
            Windmill(new Vector3(26.6f, 2f, 31.6f), 5.5f, 215f);
            Decor("bush", new Vector3(20.6f, 1.9f, 25.6f), 0.9f, 10f);
            Decor("scrap_pile", new Vector3(19.8f, 1.95f, 49.3f), 1.5f, 60f);
            Decor("bush", new Vector3(27f, 1.9f, 44.5f), 1f, 300f);
            Decor("scrap_pile", new Vector3(26.6f, 8.45f, 60.3f), 1.2f, 120f);
            Decor("bush", new Vector3(20.2f, 8.4f, 63.4f), 1f, 45f);
            Decor("bush", new Vector3(3f, 12.9f, 59.6f), 1f, 70f);
            Decor("scrap_pile", new Vector3(1.6f, 12.95f, 86f), 1.4f, 30f);
            Windmill(new Vector3(1.4f, 13f, 91.5f), 5f, 90f);
            Decor("bush", new Vector3(10.6f, 19.9f, 121f), 1f, 200f);
            Decor("scrap_pile", new Vector3(2.4f, 19.95f, 120.4f), 1.3f, 310f);
            Cloud(new Vector3(-18f, 8f, 84f), 9f);
            Cloud(new Vector3(30f, 14f, 100f), 10f);
            Cloud(new Vector3(-10f, 22f, 132f), 11f);
            Cloud(new Vector3(26f, 6f, 120f), 8f);
            FarIsland(new Vector3(-22f, 10f, 104f), 7f);
            FarIsland(new Vector3(30f, 20f, 138f), 8f);
            Cloud(new Vector3(-22f, -4f, 18f), 7f);
            Cloud(new Vector3(42f, 1f, 30f), 9f);
            Cloud(new Vector3(8f, -8f, 52f), 10f);
            Cloud(new Vector3(-12f, 10f, 70f), 8f);
            Cloud(new Vector3(48f, 12f, 78f), 11f);
            Cloud(new Vector3(-30f, 6f, 45f), 9f);
            FarIsland(new Vector3(-28f, 3f, 40f), 5f);
            FarIsland(new Vector3(52f, -3f, 55f), 7f);
            FarIsland(new Vector3(-8f, 12f, 92f), 8f);
            FarIsland(new Vector3(48f, 15f, 96f), 6f);
        }

        // ---------- pieces ----------

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (!collider) Object.DestroyImmediate(col);
            else if (type == PrimitiveType.Cylinder)
            {
                Object.DestroyImmediate(col);
                go.AddComponent<MeshCollider>();
            }
            return go;
        }

        /// <summary>A grass-topped slab over an earth body that tapers into rock. <paramref name="top"/> is the walkable centre.</summary>
        static void Island(string name, Vector3 top, Vector3 size)
        {
            var root = new GameObject(name).transform;
            root.SetParent(world, false);
            root.position = top;
            if (IslandModel(root, name, size)) return;
            Prim(PrimitiveType.Cube, "Grass", root, new Vector3(0f, -0.25f, 0f), new Vector3(size.x, 0.5f, size.z), grass, true).isStatic = true;
            Prim(PrimitiveType.Cube, "Earth", root, new Vector3(0f, -0.5f - size.y * 0.3f, 0f), new Vector3(size.x - 0.5f, size.y * 0.6f, size.z - 0.5f), earth, true).isStatic = true;
            Prim(PrimitiveType.Sphere, "Root", root, new Vector3(0f, -0.5f - size.y * 0.6f, 0f), new Vector3(size.x * 0.8f, size.y * 0.9f, size.z * 0.8f), stone, false).isStatic = true;
        }

        static void Block(string name, Vector3 top, Vector3 size, Material mat)
        {
            var go = Prim(PrimitiveType.Cube, name, world, top + Vector3.down * (size.y * 0.5f), size, mat, true);
            go.isStatic = true;
            if (mat == wood && Model("crate", name + "Model", world, top + Vector3.down * size.y, size) != null) Hide(go);
            if (mat == stone && Model("stone_slab", name + "Model", world, top, new Vector3(size.x * 1.06f, 0f, size.z * 1.06f), hang: true) != null) Hide(go);
            else if (mat == stone)
                Prim(PrimitiveType.Sphere, "Under", go.transform, new Vector3(0f, -0.6f, 0f), new Vector3(0.85f, 1.4f, 0.85f), earth, false);
        }

        static MovingPlatform Platform(Vector3 top, Vector3 size, Vector3 offset, float period, float phase)
        {
            var go = Prim(PrimitiveType.Cube, "MovingPlatform", world, top + Vector3.down * (size.y * 0.5f), size, platformMat, true);
            // The model hangs from the walkable top; its parent is the stretched collider box, so undo that stretch
            var model = Model("hover_platform", "Model", go.transform, new Vector3(0f, 0.5f, 0f), new Vector3(size.x, 0f, size.z), hang: true);
            if (model != null)
            {
                model.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
                Hide(go);
            }
            else Prim(PrimitiveType.Cube, "Trim", go.transform, new Vector3(0f, -0.6f, 0f), new Vector3(0.8f, 0.5f, 0.8f), dark, false);
            var mp = go.AddComponent<MovingPlatform>();
            mp.offset = offset;
            mp.period = period;
            mp.phase = phase;
            return mp;
        }

        /// <summary>A spring pad lying on the ground at <paramref name="ground"/>.</summary>
        static void Pad(Vector3 ground, float height)
        {
            var root = new GameObject("BouncePad").transform;
            root.SetParent(world, false);
            const float tall = 0.45f;
            root.position = ground + Vector3.up * tall;
            var pad = root.gameObject.AddComponent<BouncePad>();
            pad.height = height;
            var body = Prim(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, -tall * 0.5f, 0f), new Vector3(1.8f, tall * 0.5f, 1.8f), dark, true);
            var model = Model("bounce_pad", "Model", root, new Vector3(0f, -tall, 0f), new Vector3(1.9f, tall, 1.9f), 0f, PropMat("bounce_pad", 0.4f, 0.1f, new Color(0.3f, 1f, 0.9f) * 0.25f));
            if (model != null)
            {
                Hide(body);
                pad.cap = model;
                pad.stretch = 0.6f;
                return;
            }
            var padMat = Lit("Pad", new Color(0.2f, 0.85f, 0.8f), 0.5f, 0f, new Color(0.2f, 0.9f, 0.8f) * 1.5f);
            pad.cap = Prim(PrimitiveType.Cylinder, "Cap", root, new Vector3(0f, 0.01f, 0f), new Vector3(1.6f, 0.03f, 1.6f), padMat, false).transform;
        }

        /// <summary>A slab that drops away shortly after it is stood on.</summary>
        static void Crumble(Vector3 top)
        {
            var size = new Vector3(2.6f, 0.6f, 2.6f);
            var root = new GameObject("Crumble").transform;
            root.SetParent(world, false);
            root.position = top;
            var box = Prim(PrimitiveType.Cube, "Body", root, Vector3.down * (size.y * 0.5f), size, earth, true);
            var mat = PropMat("stone_slab", 0.1f, 0f, null, "Crumble");
            mat.SetColor("_BaseColor", new Color(1f, 0.6f, 0.42f));
            if (Model("stone_slab", "Model", root, Vector3.zero, new Vector3(size.x * 1.06f, 0f, size.z * 1.06f), 0f, mat, hang: true) != null) Hide(box);
            var c = root.gameObject.AddComponent<CrumblePlatform>();
            c.half = new Vector2(size.x, size.z) * 0.5f;
        }

        /// <summary>A hub the hero can stand on, with arms sweeping round it just above the ground.</summary>
        static void SweeperAt(Vector3 at, float length, float speed, int arms, float hubHeight)
        {
            var root = new GameObject("Sweeper").transform;
            root.SetParent(world, false);
            root.position = at;
            var hazard = Lit("Hazard", new Color(0.9f, 0.25f, 0.15f), 0.4f, 0.3f, new Color(1f, 0.25f, 0.1f) * 1.2f);
            var hub = Prim(PrimitiveType.Cylinder, "Hub", root, new Vector3(0f, hubHeight * 0.5f, 0f), new Vector3(1.8f, hubHeight * 0.5f, 1.8f), metal, true);
            if (Model("sweeper_hub", "HubModel", root, Vector3.zero, new Vector3(1.9f, hubHeight, 1.9f), 0f, PropMat("sweeper_hub", 0.4f, 0.4f)) != null) Hide(hub);

            // Which way the beam model lies decides how it is turned to point outwards
            bool alongX = false;
            var probe = Model("sweeper_arm", "Probe", world, Vector3.zero, new Vector3(0f, 1f, 0f));
            bool hasArm = probe != null;
            if (hasArm)
            {
                Vector3 sz = BoundsOf(probe.gameObject).size;
                alongX = sz.x > sz.z;
                Object.DestroyImmediate(probe.gameObject);
            }
            const float inner = 0.8f;
            var armMat = hasArm ? PropMat("sweeper_arm", 0.4f, 0.1f, new Color(1f, 0.4f, 0.3f) * 0.35f) : null;
            var rotor = new GameObject("Rotor").transform;
            rotor.SetParent(root, false);
            rotor.localPosition = new Vector3(0f, 0.45f, 0f);
            for (int i = 0; i < arms; i++)
            {
                var rot = Quaternion.Euler(0f, i * 360f / arms, 0f);
                if (hasArm)
                {
                    float len = length - inner;
                    var beam = Model("sweeper_arm", "Arm", rotor, rot * Vector3.forward * (inner + len * 0.5f) + Vector3.down * 0.2f,
                        alongX ? new Vector3(len, 0.4f, 0.4f) : new Vector3(0.4f, 0.4f, len), 0f, armMat);
                    beam.localRotation = rot * Quaternion.Euler(0f, alongX ? 90f : 0f, 0f);
                    continue;
                }
                var arm = Prim(PrimitiveType.Cube, "Arm", rotor, rot * Vector3.forward * (length * 0.5f), new Vector3(0.4f, 0.3f, length), hazard, false);
                arm.transform.localRotation = rot;
            }
            var sw = root.gameObject.AddComponent<Sweeper>();
            sw.rotor = rotor;
            sw.arms = arms;
            sw.length = length;
            sw.speed = speed;
        }

        /// <summary>A crate a spin smashes open; the gears inside count towards the level total.</summary>
        /// <summary>A see-through version of a colour, for a block that is not there yet.</summary>
        static Material Ghost(string name, Color color)
        {
            color.a = 0.22f;
            var m = Lit(name, color, 0.2f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            // The Lit shader multiplies a see-through colour by its alpha itself, so the blend adds it whole: this is
            // how the Editor writes such a material. Written as SrcAlpha, the Editor changed it in memory when it
            // loaded the file and wanted to save it again after every test run.
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return m;
        }

        static PhaseBlock Slab(Vector3 top, Vector3 size, Material solid, Material ghost, bool startSolid)
        {
            var go = Prim(PrimitiveType.Cube, "PhaseSlab", world, top + Vector3.down * (size.y * 0.5f), size, startSolid ? solid : ghost, true);
            go.GetComponent<Collider>().enabled = startSolid;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = go.AddComponent<PhaseBlock>();
            // The platform model in the slab's colour; as a ghost it is the same shape, see-through
            Material body = PropPrefab("hover_platform") != null ? SlabMat(solid) : solid;
            var model = Model("hover_platform", "PhaseSlabModel", world, top, new Vector3(size.x, 0f, size.z), 0f, startSolid ? body : ghost, hang: true);
            if (model != null)
            {
                Hide(go);
                block.rend = model.GetComponentInChildren<Renderer>();
                block.rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // The colour and its ghost are bare colours: both once carried the picture of the old tile model
                solid.SetTexture("_BaseMap", null);
                ghost.SetTexture("_BaseMap", null);
                EditorUtility.SetDirty(solid);
                EditorUtility.SetDirty(ghost);
            }
            block.solidMat = body;
            block.ghostMat = ghost;
            block.solid = startSolid;
            return block;
        }

        /// <summary>
        /// A flat plate with its top at <paramref name="local"/>: the deck of the platform model in a slab's
        /// <paramref name="look"/>, with the rest of the model under the ground.
        /// </summary>
        static Renderer Deck(string name, Transform parent, Vector3 local, float size, Material look)
        {
            var rend = Model("hover_platform", name, parent, local, new Vector3(size, 0f, size), 0f, look, hang: true).GetComponentInChildren<Renderer>();
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return rend;
        }

        static Material SlabMat(Material colour, float glow = 1f) => SlabMat(colour.name.Substring(2), colour.GetColor("_BaseColor"), glow);

        /// <summary>
        /// The look of a solid slab in a colour: the platform model with its steel washed in that colour and its painted
        /// stripes and pads glowing in it, <paramref name="glow"/> times as bright. One pair of pictures serves every colour.
        /// </summary>
        static Material SlabMat(string name, Color colour, float glow = 1f)
        {
            Color tint = Strong(colour);
            SlabArt(out Texture2D steel, out Texture2D glowMap);
            var m = Lit(name + "Slab", Color.Lerp(Color.white, tint, 0.7f), 0.45f, 0.35f, tint * glow);
            m.SetTexture("_BaseMap", steel);
            m.SetTexture("_EmissionMap", glowMap);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A colour made a quarter more saturated: paint on steel and light through bloom both wash a colour out.</summary>
        static Color Strong(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            return Color.HSVToRGB(h, Mathf.Min(1f, s * 1.25f), v);
        }

        /// <summary>
        /// The platform model's picture taken apart for the slabs: its steel in greys with the paint gone dark, and how
        /// brightly each painted spot glows. The pictures are made once: delete the files to make them again.
        /// </summary>
        static void SlabArt(out Texture2D steel, out Texture2D glow)
        {
            string steelPath = Gen + "/T_SlabSteel.png", glowPath = Gen + "/T_SlabGlow.png";
            if (!File.Exists(steelPath) || !File.Exists(glowPath))
            {
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                source.LoadImage(File.ReadAllBytes(PropDir + "/hover_platform_BaseColor.png"));
                Color[] from = source.GetPixels(), greys = new Color[from.Length], lights = new Color[from.Length];
                for (int i = 0; i < from.Length; i++)
                {
                    Color p = from[i];
                    float lum = p.r * 0.299f + p.g * 0.587f + p.b * 0.114f, max = Mathf.Max(p.r, p.g, p.b), min = Mathf.Min(p.r, p.g, p.b);
                    // Paint is what has a colour of its own: the yellow stripes and the blue pads. Steel has none.
                    float paint = Mathf.Clamp01(((max > 0.0001f ? (max - min) / max : 0f) - 0.25f) / 0.25f);
                    float grey = lum * (1f - 0.75f * paint), light = paint * Mathf.Clamp01(lum * 1.6f);
                    greys[i] = new Color(grey, grey, grey, 1f);
                    lights[i] = new Color(light, light, light, 1f);
                }
                foreach (var (path, pixels) in new[] { (steelPath, greys), (glowPath, lights) })
                {
                    var picture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                    picture.SetPixels(pixels);
                    File.WriteAllBytes(path, picture.EncodeToPNG());
                    Object.DestroyImmediate(picture);
                    AssetDatabase.ImportAsset(path);
                }
                Object.DestroyImmediate(source);
            }
            steel = AssetDatabase.LoadAssetAtPath<Texture2D>(steelPath);
            glow = AssetDatabase.LoadAssetAtPath<Texture2D>(glowPath);
        }

        static Plate PlateAt(Vector3 at, Material capMat, PhaseBlock[] on, PhaseBlock[] off, float holdSeconds)
        {
            var root = new GameObject("Plate").transform;
            root.SetParent(world, false);
            root.position = at;
            var rim = Prim(PrimitiveType.Cylinder, "Rim", root, new Vector3(0f, 0.02f, 0f), new Vector3(2f, 0.02f, 2f), dark, false);
            if (Model("sweeper_hub", "RimModel", root, Vector3.zero, new Vector3(2.1f, 0.05f, 2.1f), 0f, PropMat("sweeper_hub", 0.4f, 0.4f)) != null) Hide(rim);
            var plate = root.gameObject.AddComponent<Plate>();
            plate.cap = Prim(PrimitiveType.Cylinder, "Cap", root, new Vector3(0f, 0.06f, 0f), new Vector3(1.6f, 0.04f, 1.6f), Panelled(capMat), false).transform;
            plate.on = on;
            plate.off = off;
            plate.holdSeconds = holdSeconds;
            return plate;
        }

        /// <summary>A copy of a plain coloured material with the riveted panel drawn on it, for the flat face of a plate.</summary>
        static Material Panelled(Material from)
        {
            bool glows = from.IsKeywordEnabled("_EMISSION");
            var m = Lit(from.name.Substring(2) + "Panel", from.GetColor("_BaseColor"), 0.4f, 0f, glows ? from.GetColor("_EmissionColor") : (Color?)null);
            Panel(m);
            return m;
        }

        /// <summary>Draws the riveted panel on a material: a frame, a ring and four rivets, in greys the material's colour tints.</summary>
        static void Panel(Material m)
        {
            string path = Gen + "/T_Panel.png";
            if (!File.Exists(path))
            {
                const int n = 128;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n - 0.5f, v = (y + 0.5f) / n - 0.5f;
                        float edge = 0.5f - Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)), r = Mathf.Sqrt(u * u + v * v);
                        float rivet = new Vector2(Mathf.Abs(u) - 0.36f, Mathf.Abs(v) - 0.36f).magnitude;
                        float g = 1f;
                        if (edge < 0.05f) g = 0.5f;
                        else if (edge < 0.08f) g = 0.78f;
                        if (r > 0.27f && r < 0.31f) g = 0.6f;
                        if (r < 0.06f) g = 0.6f;
                        if (rivet < 0.035f) g = 0.45f;
                        if (Mathf.Abs(Mathf.Abs(u) - Mathf.Abs(v)) < 0.012f && r > 0.31f && edge > 0.08f) g = 0.8f;
                        t.SetPixel(x, y, new Color(g, g, g, 1f));
                    }
                File.WriteAllBytes(path, t.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            m.SetTexture("_BaseMap", tex);
            m.SetTexture("_EmissionMap", tex);
            EditorUtility.SetDirty(m);
        }

        /// <summary>
        /// Bells in the order they must be rung. Each shows its place as a row of dots, unless the lock has a board:
        /// with its middle at <paramref name="board"/>, turned by <paramref name="boardYaw"/>, the bells show nothing
        /// and the board counts the bells rung in their turn (<see cref="BellBoard"/>).
        /// </summary>
        static BellLock BellLockAt(Vector3[] bells, PhaseBlock[] opens, Vector3? board = null, float boardYaw = 0f)
        {
            var root = new GameObject("BellLock").transform;
            root.SetParent(world, false);
            root.position = bells[0];
            bool hasModel = PropPrefab("bell") != null;
            var off = hasModel ? PropMat("bell", 0.6f, 0.5f) : Lit("BellOff", new Color(0.75f, 0.6f, 0.25f), 0.7f, 0.8f);
            var lit = hasModel ? PropMat("bell", 0.6f, 0.2f, new Color(1f, 0.85f, 0.5f) * 1.6f, "Lit") : Lit("BellLit", new Color(1f, 0.85f, 0.3f), 0.7f, 0.2f, new Color(1f, 0.8f, 0.2f) * 2.5f);
            var lockComp = root.gameObject.AddComponent<BellLock>();
            lockComp.bells = new Transform[bells.Length];
            lockComp.lamps = new Renderer[bells.Length];
            lockComp.litMat = lit;
            lockComp.offMat = off;
            lockComp.opens = opens;
            for (int i = 0; i < bells.Length; i++)
            {
                var bell = new GameObject("Bell" + (i + 1)).transform;
                bell.SetParent(root, false);
                bell.position = bells[i];
                var post = Prim(PrimitiveType.Cylinder, "Post", bell, new Vector3(0f, 0.55f, 0f), new Vector3(0.22f, 0.55f, 0.22f), dark, true);
                var model = Model("bell", "Model", bell, Vector3.zero, new Vector3(0f, 1.75f, 0f), 0f, off);
                if (model != null)
                {
                    Hide(post);
                    lockComp.lamps[i] = model.GetComponentInChildren<Renderer>();
                }
                else lockComp.lamps[i] = Prim(PrimitiveType.Sphere, "Head", bell, new Vector3(0f, 1.35f, 0f), Vector3.one * 0.75f, off, false).GetComponent<Renderer>();
                // The place of the bell in the order: one small bell for the first, two for the second...
                for (int d = 0; d <= i && board == null; d++)
                {
                    var dotAt = new Vector3((d - i * 0.5f) * 0.4f, 2.25f, 0f);
                    if (Model("bell", "Dot", bell, dotAt + Vector3.down * 0.17f, new Vector3(0f, 0.38f, 0f), 0f, lit) == null)
                        Prim(PrimitiveType.Sphere, "Dot", bell, dotAt, Vector3.one * 0.3f, gold, false);
                }
                lockComp.bells[i] = bell;
            }
            if (board != null) BellBoard(lockComp, board.Value, boardYaw);
            else
            {
                // No board to look over: the ground of the lock only runs the clock and the counts of the playtest log
                Vector3 low = bells[0], top = bells[0];
                foreach (var b in bells)
                {
                    low = Vector3.Min(low, b);
                    top = Vector3.Max(top, b);
                }
                Site(root, low - root.position, top - root.position, 2f, lockComp).lookPitch = 0f;
            }
            return lockComp;
        }

        static void BreakCrate(Vector3 at, int gears)
        {
            var size = Vector3.one * 1.4f;
            var root = new GameObject("BreakCrate").transform;
            root.SetParent(world, false);
            root.position = at;
            var box = Prim(PrimitiveType.Cube, "Body", root, Vector3.up * (size.y * 0.5f), size, wood, true);
            var mat = PropMat("crate", 0.15f, 0f, new Color(1f, 0.8f, 0.4f) * 0.3f, "Break");
            if (Model("crate", "Model", root, Vector3.zero, size, 0f, mat) != null) Hide(box);
            var contents = new GameObject("Contents").transform;
            contents.SetParent(root, false);
            for (int i = 0; i < gears; i++)
            {
                float a = i * Mathf.PI * 2f / gears;
                Gear(at + new Vector3(Mathf.Sin(a) * 0.5f, 0.7f, Mathf.Cos(a) * 0.5f)).SetParent(contents, true);
            }
            contents.gameObject.SetActive(false);
            var b = root.gameObject.AddComponent<Breakable>();
            b.contents = contents.gameObject;
            b.burst = Burst(root, dustMat, 14, 0.3f, 3.5f);
        }

        static void Tree(Vector3 at, float s, Material canopy)
        {
            bool pine = canopy == leafB;
            var model = Model(pine ? "tree_pine" : "tree_round", "Tree", world, at + Vector3.down * 0.05f, new Vector3(0f, (pine ? 4.6f : 3.9f) * s, 0f), at.x * 53f);
            if (model != null)
            {
                var trunk = model.gameObject.AddComponent<CapsuleCollider>();
                trunk.center = new Vector3(0f, 0.9f * s, 0f);
                trunk.radius = 0.3f * s;
                trunk.height = 1.8f * s;
                return;
            }
            var root = new GameObject("Tree").transform;
            root.SetParent(world, false);
            root.position = at;
            Prim(PrimitiveType.Cylinder, "Trunk", root, new Vector3(0f, 0.9f * s, 0f), new Vector3(0.35f * s, 0.9f * s, 0.35f * s), wood, true);
            Prim(PrimitiveType.Sphere, "Canopy", root, new Vector3(0f, 2.3f * s, 0f), new Vector3(2.1f, 1.8f, 2.1f) * s, canopy, false);
            Prim(PrimitiveType.Sphere, "Canopy2", root, new Vector3(0.6f * s, 2.9f * s, 0.2f * s), new Vector3(1.3f, 1.2f, 1.3f) * s, canopy, false);
        }

        static void Rock(Vector3 at, float s)
        {
            var model = Model("rocks", "Rock", world, at + Vector3.down * 0.06f, new Vector3(1.9f * s, 0f, 0f), at.x * 37f);
            if (model != null)
            {
                var col = model.gameObject.AddComponent<SphereCollider>();
                col.center = new Vector3(0f, 0.3f * s, 0f);
                col.radius = 0.65f * s;
                return;
            }
            var go = Prim(PrimitiveType.Sphere, "Rock", world, at + Vector3.up * (0.25f * s), new Vector3(1.2f, 0.8f, 1f) * s, stone, true);
            go.transform.rotation = Quaternion.Euler(8f, at.x * 37f, -6f);
        }

        static void Cloud(Vector3 at, float s)
        {
            var model = Model("cloud", "Cloud", world, at + Vector3.down * 0.25f * s, new Vector3(1.9f * s, 0f, 0f), at.x * 37f + at.z * 11f,
                PropMat("cloud", 0f, 0f, new Color(0.5f, 0.48f, 0.5f)));
            if (model != null)
            {
                foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return;
            }
            var root = new GameObject("Cloud").transform;
            root.SetParent(world, false);
            root.position = at;
            Prim(PrimitiveType.Sphere, "A", root, Vector3.zero, new Vector3(1f, 0.45f, 0.7f) * s, cloud, false);
            Prim(PrimitiveType.Sphere, "B", root, new Vector3(0.45f, 0.1f, 0.1f) * s, new Vector3(0.7f, 0.4f, 0.55f) * s, cloud, false);
            Prim(PrimitiveType.Sphere, "C", root, new Vector3(-0.42f, 0.02f, -0.05f) * s, new Vector3(0.6f, 0.32f, 0.5f) * s, cloud, false);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void FarIsland(Vector3 at, float s)
        {
            if (Model("island_base", "FarIsland", world, at, new Vector3(s, s * 0.8f, s), at.z * 31f, hang: true) != null)
            {
                Decor("tree_round", at + new Vector3(s * 0.1f, -0.03f * s, 0f), s * 0.5f, at.x * 17f);
                return;
            }
            var root = new GameObject("FarIsland").transform;
            root.SetParent(world, false);
            root.position = at;
            Prim(PrimitiveType.Cylinder, "Grass", root, Vector3.zero, new Vector3(s, 0.2f, s), grass, false);
            Prim(PrimitiveType.Sphere, "Root", root, new Vector3(0f, -s * 0.35f, 0f), new Vector3(s * 0.9f, s * 0.9f, s * 0.9f), earth, false);
            Prim(PrimitiveType.Sphere, "Canopy", root, new Vector3(s * 0.15f, s * 0.35f, 0f), Vector3.one * (s * 0.45f), leaf, false);
        }

        static Transform Gear(Vector3 at)
        {
            gearCount++;
            var root = new GameObject("Gear").transform;
            root.SetParent(world, false);
            root.position = at;
            var gearMat = PropMat("gear", 0.6f, 0.4f, new Color(1f, 0.75f, 0.3f) * 0.3f);
            if (Model("gear", "Model", root, new Vector3(0f, -0.36f, 0f), new Vector3(0f, 0.72f, 0f), 0f, gearMat, upright: true) == null)
            {
                var disc = Prim(PrimitiveType.Cylinder, "Disc", root, Vector3.zero, new Vector3(0.5f, 0.05f, 0.5f), gold, false);
                disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                for (int i = 0; i < 4; i++)
                {
                    var tooth = Prim(PrimitiveType.Cube, "Tooth", root, Vector3.zero, new Vector3(0.68f, 0.14f, 0.09f), gold, false);
                    tooth.transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
                }
            }
            var p = root.gameObject.AddComponent<Pickup>();
            p.burst = Burst(root, sparkMat, 8, 0.12f, 3f);
            return root;
        }

        static void GearLine(Vector3 from, Vector3 step, int count)
        {
            for (int i = 0; i < count; i++) Gear(from + step * i);
        }

        static void GearArc(Vector3 centre, float radius, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(-60f, 60f, i / (float)(count - 1)) * Mathf.Deg2Rad;
                Gear(centre + new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius));
            }
        }

        static Pickup Cell(Vector3 at)
        {
            cellCount++;
            var root = new GameObject("PowerCell").transform;
            root.SetParent(world, false);
            root.position = at;
            var cellModelMat = PropMat("power_cell", 0.5f, 0.1f, new Color(0.5f, 1f, 1f) * 1.2f);
            if (Model("power_cell", "Model", root, new Vector3(0f, -0.5f, 0f), new Vector3(0f, 1f, 0f), 0f, cellModelMat) == null)
            {
                Prim(PrimitiveType.Capsule, "Core", root, Vector3.zero, new Vector3(0.42f, 0.42f, 0.42f), cellMat, false);
                Prim(PrimitiveType.Cylinder, "CapTop", root, new Vector3(0f, 0.36f, 0f), new Vector3(0.36f, 0.06f, 0.36f), metal, false);
                Prim(PrimitiveType.Cylinder, "CapBottom", root, new Vector3(0f, -0.36f, 0f), new Vector3(0.36f, 0.06f, 0.36f), metal, false);
            }
            var p = root.gameObject.AddComponent<Pickup>();
            p.isCell = true;
            p.collectRadius = 1f;
            p.magnetRadius = 1.6f;
            p.burst = Burst(root, sparkMat, 24, 0.18f, 5f);
            return p;
        }

        static void Hint(Vector3 at, float radius, string text)
        {
            var go = new GameObject("Hint");
            go.transform.SetParent(world, false);
            go.transform.position = at;
            var zone = go.AddComponent<HintZone>();
            zone.radius = radius;
            zone.text = text;
        }

        const string ArenaRule = "The bridge wakes when every bug here is gone.";
        const string ArenaStuck = "Jump on the plain bugs. The spiked ones only fall to a spin (X or E). The arrow shows the nearest bug left.";

        /// <summary>
        /// The ground of a puzzle that has a board: <paramref name="half"/> each way round <paramref name="centre"/>,
        /// measured from <paramref name="at"/>. The camera rises over it as a lookout, and its clock runs while the
        /// hero is on it, for a line kept until the player has been stuck a while.
        /// </summary>
        static PuzzleSite Site(Transform at, Vector3 centre, Vector2 half, float margin, MonoBehaviour puzzle)
        {
            var site = at.gameObject.AddComponent<PuzzleSite>();
            site.centre = centre;
            site.half = half;
            site.margin = margin;
            site.lookPitch = 56f;
            site.puzzle = puzzle;
            return site;
        }

        /// <summary>The site of a board whose corners, from its own object, are <paramref name="low"/> and <paramref name="top"/>.</summary>
        static PuzzleSite Site(Transform at, Vector3 low, Vector3 top, float margin, MonoBehaviour puzzle) =>
            Site(at, (low + top) * 0.5f, new Vector2(top.x - low.x, top.z - low.z) * 0.5f, margin, puzzle);

        /// <summary>
        /// The ground of a puzzle with no board: the camera stays as it is, and the puzzle counts as solved once the
        /// hero has been here and then comes within <paramref name="goalRadius"/> of <paramref name="goal"/>, with
        /// the prize of the puzzle fetched if it has one (<see cref="PlatesOf"/>).
        /// </summary>
        static PuzzleSite SiteAt(Vector3 ground, Vector2 half, float height, Vector3 goal, float goalRadius)
        {
            var go = new GameObject("PuzzleSite");
            go.transform.SetParent(world, false);
            go.transform.position = ground;
            var site = go.AddComponent<PuzzleSite>();
            site.half = half;
            site.height = height;
            site.goal = goal;
            site.goalRadius = goalRadius;
            return site;
        }

        /// <summary>
        /// The words of a puzzle: the name it goes by in the playtest log; <paramref name="rule"/>, what it asks, on
        /// screen while the hero is at it; and <paramref name="stuck"/>, what to do, which takes the rule's place
        /// together with the arrow once a player has been at it for a minute.
        /// </summary>
        static void Words(Component puzzle, string title, string rule, string stuck)
        {
            var site = puzzle.GetComponent<PuzzleSite>();
            site.title = title;
            site.rule = rule;
            site.stuckHint = stuck;
        }

        /// <summary>The arrow of a site worked by plates: see <see cref="PlateGuide"/>.</summary>
        static void PlatesOf(PuzzleSite site, Plate[] plates, PhaseBlock[] want, Pickup prize = null, PhaseBlock[] prizeWant = null)
        {
            var guide = site.gameObject.AddComponent<PlateGuide>();
            guide.plates = plates;
            guide.want = want;
            guide.prize = prize;
            guide.prizeWant = prizeWant ?? new PhaseBlock[0];
            site.guide = guide;
            site.prize = prize;
        }

        /// <summary>The ground of an arena, <paramref name="half"/> each way round <paramref name="centre"/>: nothing to look over, and done with when its bugs are gone.</summary>
        static PuzzleSite ArenaSite(ArenaLock arena, Vector3 centre, Vector2 half)
        {
            var site = Site(arena.transform, centre - arena.transform.position, half, 0.5f, arena);
            site.lookPitch = 0f;
            return site;
        }

        /// <summary>
        /// A row of small tiles beside a plate, one for each slab of its bridge with the nearest slab first. The
        /// bright ones are the slabs this plate flips, so the board can be worked out before a plate is pressed.
        /// </summary>
        static void Pips(Transform plate, Vector3 middle, int count, int[] flips, Material bright)
        {
            const float step = 0.5f, tile = 0.42f;
            float length = step * count + 0.14f;
            if (Model("catwalk", "PipBed", plate, middle, new Vector3(tile + 0.2f, 0.05f, length)) == null)
                Prim(PrimitiveType.Cube, "PipBed", plate, middle + Vector3.up * 0.025f, new Vector3(tile + 0.2f, 0.05f, length), dark, false);
            for (int k = 0; k < count; k++)
            {
                Material mat = System.Array.IndexOf(flips, k) >= 0 ? bright : dark;
                Vector3 at = middle + new Vector3(0f, 0.05f, (k - (count - 1) * 0.5f) * step);
                if (Model("phase_slab", "Pip" + k, plate, at, new Vector3(tile, 0.09f, tile), 0f, mat) == null)
                    Prim(PrimitiveType.Cube, "Pip" + k, plate, at + Vector3.up * 0.045f, new Vector3(tile, 0.09f, tile), mat, false);
            }
        }

        static RustBug Bug(Vector3 at, Vector3 patrol, bool spiked = false)
        {
            var root = new GameObject("RustBug").transform;
            root.SetParent(world, false);
            root.position = at;
            // Level 2 builds the bug from parts so that the legs can step: a body, and one leg model used six
            // times. Level 1 keeps the one-piece crab, which the owner prefers there.
            string bodyKey = spiked ? "bug_body_spiked" : "bug_body";
            var legs = new Transform[6];
            bool parts = level >= 2 && PropPrefab(bodyKey) != null && PropPrefab("bug_leg") != null;
            if (parts)
            {
                Model(bodyKey, "Model", root, new Vector3(0f, 0.2f, 0f), new Vector3(spiked ? 1.3f : 1.1f, 0f, 0f), 0f, PropMat(bodyKey, 0.3f, 0.2f));
                var legMat = PropMat("bug_leg", 0.3f, 0.3f);
                for (int i = 0; i < 6; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f;
                    var hip = new GameObject("Leg" + i).transform;
                    hip.SetParent(root, false);
                    hip.localPosition = new Vector3(side * 0.36f, 0.36f, (1 - i / 2) * 0.3f);
                    hip.localRotation = Quaternion.Euler(0f, 0f, side * 22f);
                    Model("bug_leg", "Model", hip, Vector3.zero, new Vector3(0f, 0.4f, 0f), 0f, legMat, true);
                    legs[i] = hip;
                }
            }
            var shell = PropMat("rust_bug", 0.3f, 0.2f, null, spiked ? "Spiked" : "");
            if (spiked) shell.SetColor("_BaseColor", new Color(0.55f, 0.75f, 1f));
            if (!parts && Model("rust_bug", "Model", root, Vector3.zero, new Vector3(1.25f, 0f, 0f), 0f, shell) == null)
            {
                Prim(PrimitiveType.Sphere, "Shell", root, new Vector3(0f, 0.38f, 0f), new Vector3(0.9f, 0.7f, 0.95f), bugMat, false);
                Prim(PrimitiveType.Cylinder, "Bolt", root, new Vector3(0f, 0.76f, 0f), new Vector3(0.3f, 0.05f, 0.3f), metal, false);
                Prim(PrimitiveType.Sphere, "EyeL", root, new Vector3(-0.17f, 0.42f, 0.4f), Vector3.one * 0.16f, bugEye, false);
                Prim(PrimitiveType.Sphere, "EyeR", root, new Vector3(0.17f, 0.42f, 0.4f), Vector3.one * 0.16f, bugEye, false);
                Prim(PrimitiveType.Sphere, "FootL", root, new Vector3(-0.3f, 0.08f, 0f), new Vector3(0.25f, 0.16f, 0.4f), dark, false);
                Prim(PrimitiveType.Sphere, "FootR", root, new Vector3(0.3f, 0.08f, 0f), new Vector3(0.25f, 0.16f, 0.4f), dark, false);
            }
            if (spiked && !parts)
            {
                var hazard = Lit("Hazard", new Color(0.9f, 0.25f, 0.15f), 0.4f, 0.3f, new Color(1f, 0.25f, 0.1f) * 1.2f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    Vector3 dir = i == 0 ? Vector3.up : new Vector3(Mathf.Sin(a) * 0.55f, 0.83f, Mathf.Cos(a) * 0.55f);
                    var spike = Prim(PrimitiveType.Capsule, "Spike", root, new Vector3(0f, 0.5f, 0f) + dir * 0.32f, new Vector3(0.11f, 0.2f, 0.11f), hazard, false);
                    spike.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
                }
            }
            var bug = root.gameObject.AddComponent<RustBug>();
            bug.spiked = spiked;
            if (parts) bug.legs = legs;
            bug.patrolOffset = patrol;
            bug.burst = Burst(root, dustMat, 14, 0.3f, 3.5f);
            return bug;
        }

        static void CheckpointAt(Vector3 at, float yaw)
        {
            var root = new GameObject("Checkpoint").transform;
            root.SetParent(world, false);
            root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var post = Prim(PrimitiveType.Cylinder, "Post", root, new Vector3(0f, 0.9f, 0f), new Vector3(0.12f, 0.9f, 0.12f), metal, true);
            var cp = root.gameObject.AddComponent<Checkpoint>();
            // The whole lamp post lights up through its texture when the checkpoint is reached
            var model = Model("checkpoint_lamp", "Model", root, Vector3.zero, new Vector3(0f, 2.3f, 0f), 0f, PropMat("checkpoint_lamp", 0.4f, 0.2f, Color.black));
            if (model != null)
            {
                Hide(post);
                cp.lamp = model.GetComponentInChildren<Renderer>();
                cp.litColor = new Color(0.45f, 1f, 0.85f) * 1.6f;
                return;
            }
            Prim(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, 0.08f, 0f), new Vector3(0.7f, 0.08f, 0.7f), dark, false);
            var lamp = Prim(PrimitiveType.Sphere, "Lamp", root, new Vector3(0f, 1.95f, 0f), Vector3.one * 0.45f, lampOff, false);
            cp.lamp = lamp.GetComponent<Renderer>();
        }

        static void BeaconAt(Vector3 at)
        {
            var root = new GameObject("Beacon").transform;
            root.SetParent(world, false);
            root.position = at;
            var baseCol = Prim(PrimitiveType.Cylinder, "Base", root, new Vector3(0f, 0.3f, 0f), new Vector3(2.4f, 0.3f, 2.4f), stone, true);
            var towerCol = Prim(PrimitiveType.Cylinder, "Tower", root, new Vector3(0f, 2.6f, 0f), new Vector3(1.1f, 2f, 1.1f), copper, true);
            Renderer lampRenderer;
            Color? lampEmission = null;
            var model = Model("beacon_tower", "Model", root, Vector3.zero, new Vector3(0f, 7f, 0f), 180f, PropMat("beacon_tower", 0.35f, 0.2f, Color.black));
            if (model != null)
            {
                Hide(baseCol);
                Hide(towerCol);
                lampRenderer = model.GetComponentInChildren<Renderer>();
                lampEmission = new Color(1f, 0.8f, 0.45f) * 1.3f;
            }
            else
            {
                Prim(PrimitiveType.Cylinder, "Band", root, new Vector3(0f, 3.2f, 0f), new Vector3(1.2f, 0.12f, 1.2f), teal, false);
                Prim(PrimitiveType.Cylinder, "Gallery", root, new Vector3(0f, 4.7f, 0f), new Vector3(1.7f, 0.1f, 1.7f), dark, false);
                lampRenderer = Prim(PrimitiveType.Sphere, "Lamp", root, new Vector3(0f, 5.5f, 0f), Vector3.one * 1.3f, lampOff, false).GetComponent<Renderer>();
                Prim(PrimitiveType.Cylinder, "Roof", root, new Vector3(0f, 6.35f, 0f), new Vector3(1.5f, 0.12f, 1.5f), teal, false);
            }

            var lightGo = new GameObject("Glow");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, 5.5f, 0f);
            var glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.8f, 0.45f);
            glow.range = 22f;
            glow.intensity = 0f;

            var fireworks = Particles("Fireworks", root, sparkMat, 1.6f, 0.6f, 0.3f, 9f, 0.6f, true);
            fireworks.transform.localPosition = new Vector3(0f, 6f, 0f);
            var shape = fireworks.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;

            var beacon = root.gameObject.AddComponent<Beacon>();
            beacon.glow = glow;
            beacon.lamp = lampRenderer;
            if (lampEmission.HasValue) beacon.lampEmission = lampEmission.Value;
            beacon.fireworks = fireworks;
        }
    }
}
