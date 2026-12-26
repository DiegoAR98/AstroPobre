using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TinkerTrek.EditorTools
{
    /// <summary>
    /// Level 3, Frostpipe Heights: the pieces of level 2 on frosted rock at first light, with harder puzzles.
    /// Pipe yards gain plates that are rusted solid, plates geared together in pairs and a cracked pipe that
    /// must stay dry (<see cref="PipeGrid"/>); the boiler feeds four vents with two of its valves up on ledges;
    /// the cart yard holds four carts.
    /// </summary>
    public static partial class LevelBuilder
    {
        static Material snowTop;

        static Material FrostRock()
        {
            var m = PropMat("island_base", 0.3f, 0f, null, "Frost");
            m.SetColor("_BaseColor", new Color(0.72f, 0.86f, 1f));
            return m;
        }

        /// <summary>Level 3: a low pink sun, cold blue shade and pale fog.</summary>
        static void DawnLighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.8f, 0.68f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
            sunGo.transform.rotation = Quaternion.Euler(34f, 205f, 0f);
            RenderSettings.sun = sun;

            string skyPath = Gen + "/M_SkyDawn.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            sky.SetFloat("_SunSize", 0.06f);
            sky.SetFloat("_AtmosphereThickness", 0.72f);
            sky.SetColor("_SkyTint", new Color(0.72f, 0.56f, 0.82f));
            sky.SetColor("_GroundColor", new Color(0.78f, 0.78f, 0.95f));
            sky.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.6f, 0.7f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.74f, 0.64f, 0.72f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.4f, 0.52f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.86f, 0.8f, 0.9f);
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 180f;

            string profilePath = Gen + "/LevelVolumeDawn.asset";
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            Add<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.85f);
            bloom.scatter.Override(0.74f);
            var grade = Add<ColorAdjustments>(profile);
            grade.postExposure.Override(0.1f);
            grade.contrast.Override(12f);
            grade.saturation.Override(14f);
            Add<WhiteBalance>(profile).temperature.Override(-4f);
            var vig = Add<Vignette>(profile);
            vig.intensity.Override(0.24f);
            vig.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);

            var vol = new GameObject("PostProcessing").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        static void Level3()
        {
            NightMaterials();
            snowTop = Lit("SnowTop", new Color(0.86f, 0.92f, 1f), 0.35f);
            snowTop.SetTexture("_BaseMap", Mottle("Snow", 13, 0.14f));
            snowTop.SetTextureScale("_BaseMap", new Vector2(4f, 4f));

            // A locked bridge spans 15 m, as in level 2: three slabs of 5 m
            var bridgeZ = new Vector3(2.6f, 0.4f, 5f);
            var bridgeX = new Vector3(5f, 0.4f, 2.6f);
            var none = new PhaseBlock[0];
            var green = Lit("PhaseGreen", new Color(0.3f, 0.85f, 0.4f), 0.4f, 0f, new Color(0.2f, 0.9f, 0.3f) * 0.4f);
            var greenGhost = Ghost("PhaseGreenGhost", new Color(0.3f, 0.85f, 0.4f));
            var violet = Lit("PhaseViolet", new Color(0.7f, 0.4f, 1f), 0.4f, 0f, new Color(0.6f, 0.3f, 1f) * 0.4f);
            var violetGhost = Ghost("PhaseVioletGhost", new Color(0.7f, 0.4f, 1f));
            var cyan = Lit("PhaseCyan", new Color(0.3f, 0.85f, 0.95f), 0.4f, 0f, new Color(0.2f, 0.8f, 0.95f) * 0.4f);
            var cyanGhost = Ghost("PhaseCyanGhost", new Color(0.3f, 0.85f, 0.95f));
            var yellow = Lit("PhaseYellow", new Color(1f, 0.78f, 0.2f), 0.4f, 0f, new Color(1f, 0.7f, 0.1f) * 0.4f);
            var yellowGhost = Ghost("PhaseYellowGhost", new Color(1f, 0.78f, 0.2f));
            const float lip = 0.03f, pipeY = 0.13f;
            const float high = 15.4f; // the height of the second half of the level
            const int Straight = PipeMath.North | PipeMath.South, Elbow = PipeMath.North | PipeMath.East, Tee = PipeMath.North | PipeMath.East | PipeMath.South, Cross = 15;

            // 1. Landing
            Island("H_Landing", new Vector3(0f, 0f, 0f), new Vector3(14f, 5f, 14f));
            GearArc(new Vector3(0f, 0.7f, 2.5f), 3.2f, 5);
            Hint(new Vector3(0f, 0f, -1f), 4.5f, "First light on the high works. The pipes up here are older, and meaner.");
            FurnaceAt(new Vector3(4.6f, 0f, 3.8f), 4f, 215f);
            Decor("chimney", new Vector3(-5f, 0f, 4.4f), 7f, 0f);
            Decor("pipe_cluster", new Vector3(-4.6f, 0f, -3.8f), 1.8f, 40f);

            // 2. Two platforms that pass each other, then the first yard: three of its plates are rusted solid
            Platform(new Vector3(-3f, 0f, 10.5f), new Vector3(3f, 0.6f, 3f), new Vector3(6f, 0f, 0f), 5f, 0f);
            Platform(new Vector3(3f, 0f, 15.5f), new Vector3(3f, 0.6f, 3f), new Vector3(-6f, 0f, 0f), 5f, 0f);
            Gear(new Vector3(0f, 0.9f, 10.5f));
            Gear(new Vector3(0f, 0.9f, 15.5f));
            Island("H_Rust", new Vector3(0f, 0f, 27f), new Vector3(15f, 6f, 15f));
            CheckpointAt(new Vector3(5f, 0f, 22f), 0f);
            FurnaceAt(new Vector3(-5.6f, 0f, 27f), 3.2f, 90f);
            var rustBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                rustBridge[i] = Slab(new Vector3(0f, 0f, 37f + 5f * i), bridgeZ, green, greenGhost, false);
            var rustYard = PipeGridAt(new Vector3(-2.2f, 0f, 24.8f), 3, 3,
                new[] { Elbow, Elbow, Tee, Elbow, Elbow, Tee, Elbow, Elbow, Tee },
                new[] { 3, 1, 0, 1, 1, 1, 3, 1, 3 }, 3, PipeMath.West, new[] { 2, 4, 6 });
            const string rustRule = "A plate that lies on stone is rusted solid: it will never turn. Lead the steam through it as it lies.";
            Words(rustYard, "Rust yard", rustRule, "The rusted plates fix where the steam can pass: work out from them." + PipeStuck);
            Pipe(world, new Vector3(-4.2f, pipeY, 27f), new Vector3(-3.3f, pipeY, 27f), pipeLive);
            PipeOutlet(rustYard, 7, PipeMath.North, null, rustBridge, new Vector3(0f, pipeY, 33.9f));
            Hint(new Vector3(4.2f, 0f, 25.5f), 2.4f, rustRule);
            GearLine(new Vector3(0f, 0.9f, 37f), new Vector3(0f, 0f, 5f), 3);
            Decor("ingot_stack", new Vector3(5.4f, 0f, 31.6f), 1.2f, 60f);

            // 3. Fork: bugs, a cell up on crates, then a belt that runs against the hero through two burners
            Island("H_Fork", new Vector3(0f, 0f, 56f), new Vector3(13f, 6f, 13f));
            CheckpointAt(new Vector3(-4f, 0f, 52f), 0f);
            Bug(new Vector3(-3f, 0f, 57f), new Vector3(6f, 0f, 0f)).speed = 2.4f;
            Bug(new Vector3(3f, 0f, 60.2f), new Vector3(-5.5f, 0f, 0f), true);
            Block("Crate", new Vector3(-4.2f, 1.5f, 59.8f), new Vector3(2.2f, 1.5f, 2.2f), wood);
            Block("Crate", new Vector3(-4.2f, 3f, 59.8f), new Vector3(1.6f, 1.5f, 1.6f), wood);
            Cell(new Vector3(-4.2f, 4f, 59.8f));
            BreakCrate(new Vector3(4f, 0f, 52.4f), 3);
            ConveyorAt("H_Belt1", new Vector3(13.75f, lip, 56f), new Vector3(14.5f, 1f, 3f), new Vector3(-2.8f, 0f, 0f));
            FlameRow(new Vector3(11f, lip, 56f), Vector3.forward, 2.8f, 1.3f, 0f);
            FlameRow(new Vector3(16.5f, lip, 56f), Vector3.forward, 2.8f, 1.3f, 0.5f);
            GearLine(new Vector3(8.5f, 0.9f, 56f), new Vector3(2.75f, 0f, 0f), 4);
            Hint(new Vector3(5f, 0f, 56f), 1.6f, "This belt runs against you, and the burners keep their own time. Pick your moment.");

            // 4. The twin yard: two pairs of plates are geared together, so a turn of one turns its twin as well
            Island("H_Twin", new Vector3(28f, 0f, 56f), new Vector3(14f, 6f, 14f));
            CheckpointAt(new Vector3(23f, 0f, 51.2f), 0f);
            FurnaceAt(new Vector3(22.7f, 0f, 54.8f), 3.2f, 90f);
            var twinVent = VentAt(new Vector3(28f, 0f, 60.6f), 6.5f, 0f);
            var twinYard = PipeGridAt(new Vector3(25.8f, 0f, 52.6f), 3, 3,
                new[] { Elbow, Tee, Tee, Straight, Elbow, Straight, Tee, Elbow, Elbow },
                new[] { 3, 0, 1, 0, 1, 3, 1, 1, 0 }, 3, PipeMath.West, null, new[] { 0, 4, 1, 5 });
            const string twinRule = "Plates with a lamp of the same colour are geared together. Turn one and its twin turns too.";
            Words(twinYard, "Twin yard", twinRule, "Set a pair of twins first, then the plates that turn alone." + PipeStuck);
            Pipe(world, new Vector3(23.9f, pipeY, 54.8f), new Vector3(24.7f, pipeY, 54.8f), pipeLive);
            PipeOutlet(twinYard, 7, PipeMath.North, twinVent, none, new Vector3(28f, pipeY, 59.65f));
            Hint(new Vector3(32.2f, 0f, 53f), 2.2f, twinRule);
            Iron("H_High", new Vector3(28f, 5f, 66.4f), new Vector3(5f, 1f, 5f));
            Cell(new Vector3(28f, 6f, 66.4f));
            Gear(new Vector3(28f, 4.4f, 61.8f));
            Gear(new Vector3(28f, 6.2f, 63.1f));
            Decor("chimney", new Vector3(33f, 0f, 60.6f), 7f, 0f);

            // 5. Crumbling slabs up at the ledge's height, with a cell in the air between them
            for (int i = 0; i < 4; i++)
            {
                Crumble(new Vector3(28f, 5f, 72.2f + 3.5f * i));
                if (i != 1) Gear(new Vector3(28f, 5.9f, 72.2f + 3.5f * i));
            }
            Cell(new Vector3(28f, 6.6f, 77.45f));

            // 6. The boiler room: one boiler, four vents. Only the west vent blowing alone throws to the cell and the
            //    way out. Valves A and B stand on the ground. The valve of C is up on a ledge by vent B, reached
            //    while B blows with at most three open; the valve of D is on a higher ledge by vent C, reached
            //    while C blows with at most two open. So D is shut from C, then C from B, then B from the ground.
            Island("H_Boil", new Vector3(28f, 5f, 93f), new Vector3(16f, 6f, 16f));
            CheckpointAt(new Vector3(33.4f, 5f, 87.4f), 0f);
            var ventA = VentAt(new Vector3(22.6f, 5f, 93f), 2.2f, 0f);
            var ventB = VentAt(new Vector3(27f, 5f, 98f), 2.2f, 0f);
            var ventC = VentAt(new Vector3(33.8f, 5f, 95f), 2.2f, 0f);
            var ventD = VentAt(new Vector3(29f, 5f, 89.6f), 2.2f, 0f);
            var boiler = BoilerAt(new[] { ventA, ventB, ventC, ventD }, new[] { 12f, 12f, 12f, 12f }, new[] { 12f, 8f, 4.8f, 2.2f });
            // The room with its two ledges, done with once the hero stands on the way out
            var room = SiteAt(new Vector3(30.5f, 5f, 95.25f), new Vector2(9.5f, 9.25f), 14f, new Vector3(17f, high, 93f), 2.6f);
            Words(room, "Boiler room", "One boiler, four vents: the fewer are open, the harder each blows. Two of the valves are up on ledges.",
                "Only the west vent blowing alone throws to the way out. A valve on a ledge is reached from the vent below it. Follow the arrow: spin beside a marked valve, ride a marked vent.");
            Iron("H_LedgeLow", new Vector3(27f, 8.4f, 103.1f), new Vector3(4f, 1f, 4f));
            Iron("H_LedgeHigh", new Vector3(38.9f, 11.4f, 95f), new Vector3(4f, 1f, 4f));
            // For the arrow: the valve of C is reached from vent B once that throws four metres, the valve of D from
            // vent C once that throws seven, and the west vent throws to the way out from eleven
            boiler.valves = new[]
            {
                ValveAt(new Vector3(22f, 5f, 90.2f), ventA), ValveAt(new Vector3(24.4f, 5f, 98.8f), ventB),
                ValveAt(new Vector3(27f, 8.4f, 104.2f), ventC), ValveAt(new Vector3(40f, 11.4f, 95f), ventD),
            };
            boiler.ride = new[] { -1, -1, 1, 2 };
            boiler.need = new[] { 0f, 0f, 4f, 7f };
            boiler.exitNeed = 11f;
            room.guide = boiler;
            Hint(new Vector3(27f, 8.4f, 102.6f), 1.6f, "This wheel shuts the east vent.");
            Hint(new Vector3(38.4f, 11.4f, 95f), 1.6f, "This wheel shuts the south vent.");
            // The cell draws itself in from 2.2 m, and two vents open throw the hero's middle to 13.5 (14.1 with a spin):
            // only the west vent alone, which throws to 17, brings it within reach
            Cell(new Vector3(22.6f, 16.6f, 93f));
            Gear(new Vector3(22.6f, 9f, 93f));
            Gear(new Vector3(29f, 12.5f, 89.6f));
            Gear(new Vector3(29f, 15f, 89.6f));
            Gear(new Vector3(27f, 9.6f, 99.6f));
            Gear(new Vector3(35.4f, 12.6f, 95f));
            FurnaceAt(new Vector3(33f, 5f, 99.2f), 3.4f, 225f);
            Iron("H_Exit", new Vector3(17f, high, 93f), new Vector3(5f, 1f, 5f));

            // 7. Carried into three burners
            ConveyorAt("H_Belt2", new Vector3(7.9f, high + lip, 93f), new Vector3(13.2f, 1f, 3f), new Vector3(-3.4f, 0f, 0f));
            Hint(new Vector3(17f, high, 93f), 2f, "The belt carries you into three burners. Run against it and slip through one beat at a time.");
            for (int i = 0; i < 3; i++)
            {
                FlameRow(new Vector3(11.5f - 3.5f * i, high + lip, 93f), Vector3.forward, 2.7f, 1.2f, i / 3f);
                Gear(new Vector3(9.75f - 3.5f * i, high + 0.9f, 93f));
            }

            // 8. The leaking yard: a cracked pipe on the east side. While steam reaches it, nothing else has pressure.
            Island("H_Leak", new Vector3(-6f, high, 93f), new Vector3(15f, 6f, 15f));
            CheckpointAt(new Vector3(-1f, high, 88.3f), 270f);
            FurnaceAt(new Vector3(-11.5f, high, 93f), 3.2f, 90f);
            var leakBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                leakBridge[i] = Slab(new Vector3(-6f, high, 103f + 5f * i), bridgeZ, violet, violetGhost, false);
            var leakYard = PipeGridAt(new Vector3(-8.2f, high, 90.8f), 3, 3,
                new[] { Elbow, Tee, Elbow, Straight, Cross, Tee, Straight, Elbow, Elbow },
                new[] { 1, 2, 3, 0, 0, 3, 0, 0, 3 }, 3, PipeMath.West, new[] { 4, 7 });
            const string leakRule = "That cracked pipe leaks. While steam reaches it, nothing else has any pressure.";
            Words(leakYard, "Leaking yard", leakRule, "Keep the steam off the crack: no pipe may lead to it." + PipeStuck);
            Pipe(world, new Vector3(-10.1f, high + pipeY, 93f), new Vector3(-9.3f, high + pipeY, 93f), pipeLive);
            PipeOutlet(leakYard, 7, PipeMath.North, null, leakBridge, new Vector3(-6f, high + pipeY, 99.9f));
            PipeDrain(leakYard, 5, PipeMath.East, new Vector3(-1.4f, high + pipeY, 93f));
            Hint(new Vector3(-2.6f, high, 96.4f), 2f, leakRule);
            MoltenAt(new Vector3(-10.6f, high, 97.6f), 1.3f);
            Cell(new Vector3(-10.6f, high + 1.7f, 97.6f));
            GearLine(new Vector3(-6f, high + 0.9f, 103f), new Vector3(0f, 0f, 5f), 3);
            Decor("pipe_cluster", new Vector3(-11f, high, 88f), 1.8f, 130f);

            // 9. The long yard: four carts to turn end for end on one line, with a loop of three squares beside it.
            //    The loop holds three carts while the fourth runs the length of the line, and they come down from it
            //    in any order, so the plan is who runs first. Three sidings apart from each other made the same job
            //    28 pushes with a dead end in every sixth setting; the loop makes it 18, and the only dead end is
            //    four carts in a square.
            Island("H_Yard", new Vector3(-6f, high, 124f), new Vector3(17f, 6f, 17f));
            CheckpointAt(new Vector3(-12f, high, 118.2f), 0f);
            var yardBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                yardBridge[i] = Slab(new Vector3(-6f, high, 135f + 5f * i), bridgeZ, cyan, cyanGhost, false);
            var longYard = CartYardAt(new Vector3(-10f, high, 121.5f), 5, 3, new[] { 5, 6, 7, 8, 9, 11, 12, 13 }, new[] { 5, 6, 8, 9 }, new[] { 9, 8, 6, 5 },
                new[] { new Color(1f, 0.25f, 0.2f), new Color(1f, 0.8f, 0.15f), new Color(0.25f, 0.5f, 1f), new Color(0.3f, 0.85f, 0.4f) },
                yardBridge, new Vector3(0.6f, high, 119f));
            const string loopRule = "Four carts now, and a loop beside the line to pass them in. Each cart to the plate of its own colour.";
            Words(longYard, "Long cart yard", loopRule, "The loop holds three carts. Which cart has furthest to go? Let it run first, while the others wait up there." + CartStuck);
            Hint(new Vector3(-6f, high, 118.6f), 1.8f, loopRule);
            Hint(new Vector3(0.6f, high, 119f), 1.7f, "Stuck? Spin (X or E) beside this wheel to send the carts back.");
            Bug(new Vector3(-12f, high, 129.6f), new Vector3(11f, 0f, 0f), true).speed = 2.2f;
            Cell(new Vector3(-12.4f, high + 1f, 130.4f));
            GearLine(new Vector3(-6f, high + 0.9f, 135f), new Vector3(0f, 0f, 5f), 3);
            Decor("ingot_stack", new Vector3(0.4f, high, 129.8f), 1.2f, 20f);
            Decor("chimney", new Vector3(-13f, high, 124f), 7f, 0f);

            // 10. Four bells round a sweeper
            Island("H_Bells", new Vector3(-6f, high, 154f), new Vector3(13f, 6f, 13f));
            CheckpointAt(new Vector3(-10.6f, high, 149.4f), 0f);
            SweeperAt(new Vector3(-6f, high, 154f), 3.3f, 110f, 2, 1.4f);
            Cell(new Vector3(-6f, high + 2.4f, 154f));
            var bellBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                bellBridge[i] = Slab(new Vector3(3f + 5f * i, high, 154f), bridgeX, yellow, yellowGhost, false);
            // The board again, with four bells: twenty-four orders, which a player who reads the board works out in
            // four rounds as a rule and six at most. The order crosses the arm's circle, and ends at the bell by the bridge
            var lastBells = BellLockAt(new[] { new Vector3(-9.8f, high, 158.4f), new Vector3(-2.2f, high, 149.8f), new Vector3(-10.4f, high, 152f), new Vector3(-2f, high, 158.2f) }, bellBridge,
                new Vector3(-6f, high, 159f));
            const string bellRule = "Four bells and no dots: ring them all, read the lamps, and work out the order. Mind the arm as you go round.";
            Words(lastBells, "Bells", bellRule, "Change the turns of two bells only, and ring again. If the lamps go up or down by two, you know about both." + BellStuck);
            Hint(new Vector3(-6f, high, 149.2f), 1.8f, bellRule);
            GearLine(new Vector3(3f, high + 0.9f, 154f), new Vector3(5f, 0f, 0f), 3);

            // 11. The great yard: sixteen plates, four rusted, two pairs of twins and a cracked pipe to keep dry. Its vent
            //     throws to a ledge and its bridge leaves from up there, so the two need steam at the same time: that
            //     leaves one setting of the plates, and each pair of twins has a plate on either way.
            Island("H_Great", new Vector3(24.5f, high, 154f), new Vector3(18f, 6f, 18f));
            CheckpointAt(new Vector3(17.6f, high, 157.6f), 90f);
            FurnaceAt(new Vector3(17.9f, high, 151.2f), 3.2f, 60f);
            const float ledge = high + 5f;
            var lastVent = VentAt(new Vector3(31f, high, 157.3f), 6.5f, 0f);
            Iron("H_Last", new Vector3(31f, ledge, 163.1f), new Vector3(5f, 1f, 5f));
            Cell(new Vector3(31f, ledge + 1f, 163.1f));
            Gear(new Vector3(31f, high + 4.4f, 158.5f));
            Gear(new Vector3(31f, high + 6.2f, 159.8f));
            var lastBridge = new PhaseBlock[3];
            for (int i = 0; i < 3; i++)
                lastBridge[i] = Slab(new Vector3(31f, ledge, 168.1f + 5f * i), bridgeZ, green, greenGhost, false);
            var greatYard = PipeGridAt(new Vector3(21.2f, high, 150.7f), 4, 4,
                new[] { Elbow, Tee, Elbow, Elbow, Tee, Elbow, Elbow, Tee, Straight, Elbow, Elbow, Straight, Elbow, Elbow, Straight, Elbow },
                new[] { 1, 3, 2, 0, 1, 2, 0, 1, 1, 3, 1, 0, 2, 3, 0, 1 }, 4, PipeMath.West, new[] { 1, 3, 5, 14 }, new[] { 0, 12, 4, 2 });
            Pipe(world, new Vector3(19.1f, high + pipeY, 152.9f), new Vector3(20.1f, high + pipeY, 152.9f), pipeLive);
            // The bridge's pipe runs round to the foot of the ledge and up to it
            PipeOutlet(greatYard, 14, PipeMath.North, null, lastBridge, new Vector3(25.6f, high + pipeY, 161.3f),
                new Vector3(29.4f, high + pipeY, 161.3f), new Vector3(29.4f, ledge - 1f, 161.3f));
            PipeOutlet(greatYard, 15, PipeMath.East, lastVent, none, new Vector3(30.05f, high + pipeY, 157.3f));
            PipeDrain(greatYard, 7, PipeMath.East, new Vector3(30.4f, high + pipeY, 152.9f));
            const string greatRule = "The vent throws you to the ledge, and the bridge leaves from up there: feed both at once. Mind the rust, the twins and the leak.";
            Hint(new Vector3(18.4f, high, 155.4f), 2.2f, greatRule);
            Words(greatYard, "Great yard", greatRule, "Work back from each outlet: which plate has to feed it, and which plate feeds that one?" + PipeStuck);
            GearLine(new Vector3(31f, ledge + 0.9f, 168.1f), new Vector3(0f, 0f, 5f), 3);
            Decor("chimney", new Vector3(31.2f, high, 147.6f), 8f, 0f);
            Decor("pipe_cluster", new Vector3(18.2f, high, 160.4f), 1.8f, 300f);

            // 12. The beacon, on a rock as high as the ledge
            Island("H_BeaconRock", new Vector3(31f, ledge, 185.6f), new Vector3(10f, 7f, 10f));
            BeaconAt(new Vector3(31f, ledge, 187.6f));
            Decor("chimney", new Vector3(34.4f, ledge, 188.2f), 7f, 0f);
            Decor("ingot_stack", new Vector3(27.6f, ledge, 183.2f), 1.2f, 100f);

            Cloud(new Vector3(-24f, 4f, 40f), 9f);
            Cloud(new Vector3(46f, -2f, 30f), 10f);
            Cloud(new Vector3(52f, 10f, 80f), 11f);
            Cloud(new Vector3(-30f, 20f, 110f), 10f);
            Cloud(new Vector3(48f, 22f, 130f), 9f);
            Cloud(new Vector3(-28f, 12f, 170f), 11f);
            Cloud(new Vector3(8f, 8f, 120f), 8f);
        }
    }
}
