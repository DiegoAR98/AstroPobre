using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TinkerTrek.Tests
{
    /// <summary>Level 4, Stormlight Spire: light yards, wired chimes, arcs and the lift.</summary>
    public class Level4Tests : SteamLevelTests
    {
        protected override string Scene => "Level04";

        const float High = 13f;
        static readonly Vector3 FirstYard = new Vector3(-1.6f, 0f, 24.4f), LiftYard = new Vector3(24.6f, 0f, 83.1f), GrandYard = new Vector3(-19f, High, 130.9f);
        static readonly Vector3 Lift = new Vector3(28f, 0f, 98.6f);

        static BeamGrid Yard(Vector3 at) => Near<BeamGrid>(at);

        /// <summary>The leans a yard has after the mirrors in <paramref name="turned"/> are turned once each.</summary>
        static int[] Leans(BeamGrid g, List<int> turned)
        {
            var lean = (int[])g.lean.Clone();
            foreach (int cell in turned)
            {
                lean[cell] ^= 1;
                if (g.Partner(cell) >= 0) lean[g.Partner(cell)] ^= 1;
            }
            return lean;
        }

        /// <summary>
        /// Every way to turn the mirrors of a yard, each mirror once or not at all and one mirror of each pair only,
        /// with the squares the light then reaches.
        /// </summary>
        static IEnumerable<(List<int> turned, bool[] lit)> Ways(BeamGrid g)
        {
            var free = new List<int>();
            for (int i = 0; i < g.kind.Length; i++)
                if (g.kind[i] == BeamMath.Mirror && !g.Locked(i) && (g.Partner(i) < 0 || g.Partner(i) > i)) free.Add(i);
            for (int mask = 0; mask < 1 << free.Count; mask++)
            {
                var turned = new List<int>();
                for (int k = 0; k < free.Count; k++)
                    if ((mask & (1 << k)) != 0) turned.Add(free[k]);
                yield return (turned, BeamMath.Trace(g.width, g.depth, g.kind, Leans(g, turned), g.sourceCell, g.sourceDir));
            }
        }

        static bool Any(BeamGrid g, bool[] lit, int kind)
        {
            for (int i = 0; i < lit.Length; i++)
                if (g.kind[i] == kind && lit[i]) return true;
            return false;
        }

        static bool All(BeamGrid g, bool[] lit, int kind)
        {
            for (int i = 0; i < lit.Length; i++)
                if (g.kind[i] == kind && !lit[i]) return false;
            return true;
        }

        /// <summary>The fewest mirrors to turn so that every crystal is lit and no alarm lamp is; null when there is no way.</summary>
        static List<int> Solution(BeamGrid g)
        {
            List<int> best = null;
            foreach (var way in Ways(g))
                if (All(g, way.lit, BeamMath.Crystal) && !Any(g, way.lit, BeamMath.Alarm) && (best == null || way.turned.Count < best.Count)) best = way.turned;
            return best;
        }

        static void Solve(BeamGrid g)
        {
            var turns = Solution(g);
            Assert.IsNotNull(turns, "the yard at " + g.transform.position + " can be solved");
            foreach (int cell in turns) g.Turn(cell);
        }

        /// <summary>The fewest chimes to strike so that all are lit; null when there is no way.</summary>
        static List<int> Solution(ChimeRing ring)
        {
            List<int> best = null;
            int n = ring.bells.Length;
            for (int mask = 0; mask < 1 << n; mask++)
            {
                var lit = (bool[])ring.lit.Clone();
                var strikes = new List<int>();
                for (int b = 0; b < n; b++)
                {
                    if ((mask & (1 << b)) == 0) continue;
                    strikes.Add(b);
                    lit[b] = !lit[b];
                    for (int k = 0; k < ring.wires.Length; k += 2)
                    {
                        if (ring.wires[k] == b) lit[ring.wires[k + 1]] = !lit[ring.wires[k + 1]];
                        else if (ring.wires[k + 1] == b) lit[ring.wires[k]] = !lit[ring.wires[k]];
                    }
                }
                if (System.Array.IndexOf(lit, false) < 0 && (best == null || strikes.Count < best.Count)) best = strikes;
            }
            return best;
        }

        [UnityTest]
        public IEnumerator Level4_IsTheFourthOfFour_WithSevenCells()
        {
            var gm = GameManager.Instance;
            Assert.AreEqual(4, gm.level);
            Assert.AreEqual(4, gm.levelCount);
            Assert.AreEqual("Stormlight Spire", gm.levelName);
            int gears = 0, cells = 0;
            foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include))
                if (p.isCell) cells++; else gears++;
            Assert.AreEqual(7, cells);
            Assert.AreEqual(gm.cellsNeeded, cells);
            Assert.AreEqual(gm.GearsTotal, gears);
            Assert.IsFalse(gm.Started, "a level chosen on the title waits behind its own title");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Title_Right_GoesRoundToTheFirstLevel()
        {
            frame.menu = Vector2.right;
            for (int i = 0; i < 600 && (GameManager.Instance == null || GameManager.Instance.level != 1); i++) yield return null;
            Assert.AreEqual(1, GameManager.Instance.level);
        }

        [UnityTest]
        public IEnumerator Beacon_NeedsAllSevenCells_ThenWins()
        {
            var beacon = Object.FindAnyObjectByType<Beacon>();
            Vector3 atBeacon = beacon.transform.position + new Vector3(-1.8f, 0.1f, 0f);
            var gm = Started(atBeacon);
            yield return Wait(0.5f);
            Assert.IsFalse(gm.Won, "no win without the cells");

            foreach (var p in Object.FindObjectsByType<Pickup>())
            {
                if (!p.isCell) continue;
                gm.player.Teleport(p.transform.position + Vector3.down * 0.4f, Quaternion.identity);
                yield return Wait(0.15f);
            }
            Assert.AreEqual(gm.cellsNeeded, gm.Cells);

            gm.player.Teleport(atBeacon, Quaternion.identity);
            yield return Wait(0.5f);
            Assert.IsTrue(gm.Won);
        }

        // ---- The light yards ----

        [UnityTest]
        public IEnumerator Yards_StartDark_AndTakeSeveralTurnsToSolve()
        {
            yield return null;
            var yards = new[] { (at: FirstYard, turns: 3), (at: LiftYard, turns: 4), (at: GrandYard, turns: 5) };
            Assert.AreEqual(yards.Length, Object.FindObjectsByType<BeamGrid>().Length);
            foreach (var y in yards)
            {
                var g = Yard(y.at);
                for (int i = 0; i < g.kind.Length; i++)
                    if (g.kind[i] == BeamMath.Crystal) Assert.IsFalse(g.Lit(i), "no crystal of the yard at " + y.at + " is lit at the start");
                Assert.IsFalse(g.Overloaded, "and no alarm lamp");
                foreach (var goal in g.goals) Assert.IsFalse(goal.Live);
                var turns = Solution(g);
                Assert.IsNotNull(turns, "the yard at " + y.at + " can be solved");
                Assert.GreaterOrEqual(turns.Count, y.turns, "and not in a turn or two");
            }
        }

        [UnityTest]
        public IEnumerator EveryYard_HasOneAnswer()
        {
            yield return null;
            foreach (var g in Object.FindObjectsByType<BeamGrid>())
            {
                int answers = 0;
                foreach (var way in Ways(g))
                    if (All(g, way.lit, BeamMath.Crystal) && !Any(g, way.lit, BeamMath.Alarm)) answers++;
                Assert.AreEqual(1, answers, "the yard at " + g.transform.position);
            }
        }

        /// <summary>
        /// The marks of an exam yard, next to its one answer. A setting of the yard is a number: bit k says whether
        /// the k-th mirror that turns has been turned, in the order of <see cref="Ways"/>.
        /// </summary>
        [UnityTest]
        public IEnumerator LiftAndGrandYards_HaveNoIdlePart_AndAreNotSolvedByFiddling()
        {
            yield return null;
            foreach (var at in new[] { LiftYard, GrandYard })
            {
                var g = Yard(at);
                var progress = new List<int>();
                var done = new List<bool>();
                int moves = 0;
                foreach (var way in Ways(g))
                {
                    int crystals = 0;
                    for (int i = 0; i < way.lit.Length; i++)
                        if (g.kind[i] == BeamMath.Crystal && way.lit[i]) crystals++;
                    bool alarm = Any(g, way.lit, BeamMath.Alarm), answer = All(g, way.lit, BeamMath.Crystal) && !alarm;
                    progress.Add(crystals * 100 - (alarm ? 150 : 0)); // what the player sees: the crystals lit, or the yard shut by a lamp
                    done.Add(answer);
                    while (1 << moves < progress.Count) moves++;
                    if (!answer) continue;
                    for (int i = 0; i < way.lit.Length; i++)
                        if (g.kind[i] == BeamMath.Mirror || g.kind[i] == BeamMath.Prism)
                            Assert.IsTrue(way.lit[i], "in the answer the beam meets the mirror or prism on square " + i + " of the yard at " + at + ": none is there for nothing");
                }
                int turns = Solution(g).Count;
                float fiddled = Fiddled(0, moves, (setting, k) => setting ^ (1 << k), progress.ToArray(), done.ToArray(), turns);
                Assert.Less(fiddled, 0.15f, "a player who turns whatever lights most is done with the yard at " + at + " within " + 2 * turns + " turns this often");
            }
        }

        [UnityTest]
        public IEnumerator EveryYard_Solved_LightsItsCrystals_AndKeepsItsAlarmsDark()
        {
            yield return null;
            foreach (var g in Object.FindObjectsByType<BeamGrid>())
            {
                Solve(g);
                Assert.IsFalse(g.Overloaded);
                Assert.Greater(g.goals.Length, 0);
                foreach (var goal in g.goals)
                {
                    Assert.IsTrue(goal.Live, "the goal of the yard at " + g.transform.position);
                    foreach (var slab in goal.opens) Assert.IsTrue(slab.solid);
                    foreach (var lift in goal.lifts) Assert.IsTrue(lift.running);
                    foreach (int c in goal.crystals) Assert.AreSame(g.crystalOn, g.glow[c].sharedMaterial, "a lit crystal glows");
                }
            }
        }

        [UnityTest]
        public IEnumerator SolvedYard_ShowsWhatItWoke_Once_AndItsBridgeHoldsAtOnce()
        {
            var g = Yard(GrandYard);
            var site = g.GetComponent<PuzzleSite>();
            var gm = Started(Footing(site));
            yield return Wait(1.5f);
            float yaw = gm.cam.yaw;
            var slabs = g.goals[0].opens;
            Assert.Greater(slabs.Length, 1, "the grand yard wakes a bridge");
            var last = slabs[slabs.Length - 1];
            Assert.IsFalse(gm.cam.Glancing);
            Assert.IsFalse(site.Solved);

            var turns = Solution(g);
            foreach (int cell in turns) g.Turn(cell);
            Assert.IsTrue(g.Solved);
            Assert.IsTrue(gm.cam.Glancing, "the camera looks over at what the yard woke");
            foreach (var slab in slabs)
                Assert.IsTrue(slab.solid && slab.GetComponent<Collider>().enabled, "the bridge holds from the moment the yard is solved");
            Assert.AreSame(last.ghostMat, last.rend.sharedMaterial, "and is seen to wake slab by slab, the far end last");

            for (int i = 0; i < 600 && gm.cam.Glancing; i++) yield return null;
            Assert.IsFalse(gm.cam.Glancing, "the look ends by itself");
            Assert.AreEqual(yaw, gm.cam.yaw, 0.01f, "and never turns the camera, so the stick points the way it did");
            Assert.AreSame(last.solidMat, last.rend.sharedMaterial);
            Assert.IsTrue(site.Solved);

            // Undone and done again, the bridge comes back with no second look
            g.Turn(turns[0]);
            Assert.IsFalse(last.solid);
            g.Turn(turns[0]);
            Assert.IsTrue(last.solid && last.GetComponent<Collider>().enabled);
            Assert.IsFalse(gm.cam.Glancing, "the camera has shown this once");
            yield return Wait(1f);
            Assert.AreSame(last.solidMat, last.rend.sharedMaterial);
        }

        [UnityTest]
        public IEnumerator Mirror_Turns_UnderASpinBesideIt()
        {
            var g = Yard(FirstYard);
            int cell = 4; // the mirror in the middle of the yard
            Assert.AreEqual(BeamMath.Mirror, g.kind[cell]);
            int before = g.lean[cell];
            var gm = Started(g.Centre(cell) + new Vector3(-1.2f, 0.1f, 0f));
            yield return Wait(0.3f);
            yield return Spin(gm);
            Assert.AreEqual(before ^ 1, g.lean[cell]);
            yield return Wait(0.6f);
            Assert.AreEqual(g.lean[cell] == 0 ? 315f : 45f, g.turners[cell].localEulerAngles.y, 0.5f, "and the mirror itself has swung round");
        }

        [UnityTest]
        public IEnumerator RustedMirror_DoesNotTurn_UnderASpin()
        {
            var g = Yard(LiftYard);
            int cell = 0;
            Assert.IsTrue(g.Locked(cell));
            int before = g.lean[cell];
            var gm = Started(g.Centre(cell) + new Vector3(-1.2f, 0.1f, 0f));
            yield return Wait(0.3f);
            yield return Spin(gm);
            CollectionAssert.AreEqual(Leans(g, new List<int>()), g.lean, "no mirror of the yard has moved");
            Assert.AreEqual(before, g.lean[cell]);
        }

        [UnityTest]
        public IEnumerator Twins_TurnTogether()
        {
            yield return null;
            var g = Yard(GrandYard);
            int a = 1, b = g.Partner(a);
            Assert.AreEqual(19, b);
            int leanA = g.lean[a], leanB = g.lean[b];
            g.Turn(a);
            Assert.AreEqual(leanA ^ 1, g.lean[a]);
            Assert.AreEqual(leanB ^ 1, g.lean[b]);
        }

        [UnityTest]
        public IEnumerator AlarmLamp_ShutsTheYard_WhileTheBeamStrikesIt()
        {
            yield return null;
            foreach (var at in new[] { LiftYard, GrandYard })
            {
                var g = Yard(at);
                List<int> toAlarm = null;
                foreach (var way in Ways(g))
                    if (Any(g, way.lit, BeamMath.Alarm)) { toAlarm = way.turned; break; }
                Assert.IsNotNull(toAlarm, "the beam can be led to an alarm lamp of the yard at " + at);
                foreach (int cell in toAlarm) g.Turn(cell);
                Assert.IsTrue(g.Overloaded);
                foreach (var goal in g.goals) Assert.IsFalse(goal.Live);
                bool glows = false;
                for (int i = 0; i < g.kind.Length; i++) glows |= g.kind[i] == BeamMath.Alarm && g.glow[i].sharedMaterial == g.alarmOn;
                Assert.IsTrue(glows, "the lamp that was struck glows red");
            }
        }

        [UnityTest]
        public IEnumerator Lift_Waits_UntilItsYardIsSolved_ThenCarriesTheHeroUp()
        {
            var lift = Near<MovingPlatform>(Lift + Vector3.down * 0.3f);
            var gm = Started(Lift + Vector3.up * 0.2f);
            yield return Wait(2.5f);
            Assert.IsTrue(gm.player.Grounded);
            Assert.Less(gm.player.transform.position.y, 0.3f, "the lift stands still while its yard is dark");

            Solve(Yard(LiftYard));
            float top = 0f;
            for (int i = 0; i < 600 && top < High - 0.2f; i++)
            {
                yield return null;
                top = Mathf.Max(top, gm.player.transform.position.y);
            }
            Assert.Greater(top, High - 0.2f, "the lift carried the hero up to the high works");
            Assert.IsTrue(gm.player.Grounded, "standing on it all the way");
        }

        // ---- The chimes ----

        [UnityTest]
        public IEnumerator Chimes_StartUnsolved_AndStrikingTheAnswerWakesTheBridge()
        {
            yield return null;
            var rings = Object.FindObjectsByType<ChimeRing>();
            Assert.AreEqual(2, rings.Length);
            foreach (var ring in rings)
            {
                Assert.IsFalse(ring.Solved);
                foreach (var slab in ring.opens) Assert.IsFalse(slab.solid);
                var strikes = Solution(ring);
                Assert.IsNotNull(strikes, "the chimes at " + ring.transform.position + " can all be lit");
                Assert.GreaterOrEqual(strikes.Count, 3, "and not in a strike or two");
                foreach (int bell in strikes) ring.Strike(bell);
                Assert.IsTrue(ring.Solved);
                Assert.AreEqual(3, ring.opens.Length);
                foreach (var slab in ring.opens) Assert.IsTrue(slab.solid);
                foreach (var lamp in ring.lamps) Assert.AreSame(ring.litMat, lamp.sharedMaterial);
            }
        }

        /// <summary>
        /// The marks of the chimes. A ring has a chime with one wire, the place to reason from; one set of strikes
        /// lights them all; and neither player who does not think is often done within twice that many strikes: the
        /// one who strikes whatever lights most, and the one who strikes any chime that is dark. The last chimes are
        /// an exam and have the mark of the exam yards. The first five are where the rule is learnt, and three
        /// strikes among five chimes are stumbled on more often than that: there the mark is one try in four.
        /// A setting is a number: bit i says whether chime i is lit.
        /// </summary>
        [UnityTest]
        public IEnumerator Chimes_HaveAnEnd_OneAnswer_AndAreNotSolvedByFiddling()
        {
            yield return null;
            foreach (var ring in Object.FindObjectsByType<ChimeRing>())
            {
                string where = "the chimes at " + ring.transform.position;
                int n = ring.bells.Length, all = (1 << n) - 1, start = 0;
                var flips = new int[n];
                var wired = new int[n];
                for (int i = 0; i < n; i++)
                {
                    flips[i] = 1 << i;
                    if (ring.lit[i]) start |= 1 << i;
                }
                for (int k = 0; k < ring.wires.Length; k += 2)
                {
                    flips[ring.wires[k]] |= 1 << ring.wires[k + 1];
                    flips[ring.wires[k + 1]] |= 1 << ring.wires[k];
                    wired[ring.wires[k]]++;
                    wired[ring.wires[k + 1]]++;
                }
                Assert.GreaterOrEqual(System.Array.IndexOf(wired, 1), 0, where + " have a chime with one wire");

                int answers = 0;
                for (int strikes = 0; strikes <= all; strikes++)
                {
                    int s = start;
                    for (int i = 0; i < n; i++)
                        if ((strikes & (1 << i)) != 0) s ^= flips[i];
                    if (s == all) answers++;
                }
                Assert.AreEqual(1, answers, "sets of strikes that light " + where);

                var progress = new int[all + 1];
                var done = new bool[all + 1];
                for (int s = 0; s <= all; s++)
                {
                    for (int i = 0; i < n; i++) progress[s] += (s >> i) & 1;
                    done[s] = s == all;
                }
                int best = Solution(ring).Count;
                float mark = n == 5 ? 0.25f : 0.15f;
                Assert.Less(Fiddled(start, n, (s, i) => s ^ flips[i], progress, done, best), mark,
                    "a player who strikes whatever lights most is done with " + where + " within " + 2 * best + " strikes this often");

                var chance = new System.Random(2);
                int won = 0;
                for (int t = 0; t < 300; t++)
                {
                    int s = start;
                    for (int made = 0; made < 2 * best && s != all; made++)
                    {
                        int pick = chance.Next(n - progress[s]);
                        for (int i = 0; i < n; i++)
                            if (((s >> i) & 1) == 0 && pick-- == 0) { s ^= flips[i]; break; }
                    }
                    if (s == all) won++;
                }
                Assert.Less(won / 300f, mark, "a player who strikes any dark chime is done with " + where + " within " + 2 * best + " strikes this often");
            }
        }

        [UnityTest]
        public IEnumerator Lookout_GoesUpWithAHeroThrownHighOverItsBoard()
        {
            // The pad in the middle of the first chimes throws the hero 7 m over a board the camera looks down on
            PuzzleSite site = null;
            foreach (var r in Object.FindObjectsByType<ChimeRing>())
                if (r.bells.Length == 5) site = r.GetComponent<PuzzleSite>();
            var gm = Started(Footing(site));
            var lens = gm.cam.GetComponent<Camera>();
            for (int i = 0; i < 600 && gm.cam.Rise < 1f; i++) yield return null;
            yield return Wait(1f);
            gm.player.Teleport(site.Focus + Vector3.up * 0.8f, Quaternion.identity);
            float highest = 0f, top = 0f;
            for (int i = 0; i < 240; i++)
            {
                yield return null;
                Vector3 hero = gm.player.transform.position;
                highest = Mathf.Max(highest, hero.y - site.Focus.y);
                top = Mathf.Max(top, lens.WorldToViewportPoint(hero + Vector3.up * 0.6f).y);
                Assert.AreEqual(1f, gm.cam.Rise, "the camera stays over the board while the hero is in the air above it");
            }
            Assert.Greater(highest, 6f, "the pad throws the hero high over the chimes");
            Assert.Less(top, 0.97f, "and they never leave the top of the picture");
        }

        [UnityTest]
        public IEnumerator Chime_UnderASpin_FlipsItself_AndTheChimesWiredToIt()
        {
            ChimeRing ring = null;
            foreach (var r in Object.FindObjectsByType<ChimeRing>())
                if (r.bells.Length == 5) ring = r;
            var before = (bool[])ring.lit.Clone();
            Vector3 centre = Vector3.zero;
            foreach (var b in ring.bells) centre += b.position / ring.bells.Length;
            // Beside chime 0, on the far side from the others
            var gm = Started(ring.bells[0].position + (ring.bells[0].position - centre).normalized * 1.1f + Vector3.up * 0.1f);
            yield return Wait(0.3f);
            yield return Spin(gm);
            CollectionAssert.AreEqual(new[] { !before[0], !before[1], !before[2], before[3], !before[4] }, ring.lit, "chime 0 is wired to chimes 1, 2 and 4");
        }

        [UnityTest]
        public IEnumerator Chime_ShowsWhatAStrikeWillFlip_ByItsGlowingWires()
        {
            ChimeRing ring = null;
            foreach (var r in Object.FindObjectsByType<ChimeRing>())
                if (r.bells.Length == 5) ring = r;
            Assert.AreEqual(ring.wires.Length / 2, ring.cables.Length, "a cable for every wire");
            for (int k = 0; k < ring.cables.Length; k++)
            {
                Vector3 a = ring.bells[ring.wires[2 * k]].position, b = ring.bells[ring.wires[2 * k + 1]].position;
                var cable = ring.cables[k].Find("Cable");
                Assert.Less(Vector3.Distance(cable.position, (a + b) * 0.5f), 0.2f, "the cable lies between its two chimes");
                Assert.Greater(cable.lossyScale.y * 2f, Vector3.Distance(a, b) - 1.2f, "and reaches from the foot of one to the foot of the other");
                Assert.Less(cable.lossyScale.x, 0.2f, "it is a thin cable");
            }
            Vector3 centre = Vector3.zero;
            foreach (var b in ring.bells) centre += b.position / ring.bells.Length;
            // Far from every chime no wire glows
            var gm = Started(centre + new Vector3(0f, 0.1f, -1.6f));
            yield return Wait(0.3f);
            Assert.AreEqual(-1, ring.Beside);
            for (int k = 0; k < ring.cables.Length; k++) Assert.IsFalse(ring.Glows(k), "no wire glows with the hero away from the chimes");

            // Beside chime 0 its three wires glow and the fourth, between chimes 2 and 3, stays dark
            gm.player.Teleport(ring.bells[0].position + (ring.bells[0].position - centre).normalized * 1.1f + Vector3.up * 0.1f, Quaternion.identity);
            yield return Wait(0.3f);
            Assert.AreEqual(0, ring.Beside);
            for (int k = 0; k < ring.cables.Length; k++)
            {
                bool joins = ring.wires[2 * k] == 0 || ring.wires[2 * k + 1] == 0;
                Assert.AreEqual(joins, ring.Glows(k), "wire " + k + " glows only if it leaves the chime the hero stands beside");
                foreach (var r in ring.cables[k].GetComponentsInChildren<Renderer>())
                    Assert.AreSame(joins ? ring.cableLive : ring.cableDry, r.sharedMaterial);
            }

            // Away again the wires go dark; a strike makes the wires of the struck chime flash wherever the hero is
            gm.player.Teleport(centre + new Vector3(0f, 0.1f, -1.6f), Quaternion.identity);
            yield return Wait(0.3f);
            for (int k = 0; k < ring.cables.Length; k++) Assert.IsFalse(ring.Glows(k));
            ring.Strike(3);
            yield return null;
            for (int k = 0; k < ring.cables.Length; k++)
                Assert.AreEqual(ring.wires[2 * k] == 3 || ring.wires[2 * k + 1] == 3, ring.Glows(k), "the wires of the struck chime flash");
            yield return Wait(1.2f);
            for (int k = 0; k < ring.cables.Length; k++) Assert.IsFalse(ring.Glows(k), "and go dark again");
        }

        // ---- Arcs and the storm ring ----

        [UnityTest]
        public IEnumerator Arc_CostsAHeart_AndAJumpClearsIt()
        {
            FlameJet arc = null;
            foreach (var jet in Object.FindObjectsByType<FlameJet>())
                if (Vector3.Distance(jet.transform.position, new Vector3(9.5f, 1f, 54.5f)) < 0.5f) arc = jet;
            Assert.IsNotNull(arc, "the first arc of the walkway");
            Vector3 under = arc.transform.position + arc.transform.forward * 1.5f + Vector3.down * 0.9f;
            var gm = Started(under);
            for (int i = 0; i < 300 && gm.Hearts == gm.maxHearts; i++) yield return null;
            Assert.AreEqual(gm.maxHearts - 1, gm.Hearts, "standing between the coils");

            // High over the arc while it leaps: no hit
            gm = Started(under + Vector3.left * 3f);
            for (int i = 0; i < 600 && gm.player.Frozen; i++) yield return null;
            yield return Wait(2f); // past the moment after a hit when nothing can hurt
            int hearts = gm.Hearts;
            // From the start of a burst: an arc found already leaping may stop in the next frame
            for (int i = 0; i < 300 && arc.On; i++) yield return null;
            for (int i = 0; i < 300 && !arc.On; i++) yield return null;
            gm.player.Teleport(under + Vector3.up * 1.6f, Quaternion.identity);
            yield return null;
            yield return null;
            Assert.IsTrue(arc.On);
            Assert.AreEqual(hearts, gm.Hearts, "a hero 1.6 m up is over the arc");
        }

        [UnityTest]
        public IEnumerator StormRing_WakesItsBridge_WhenEveryBugIsGone()
        {
            yield return null;
            var arena = Object.FindAnyObjectByType<ArenaLock>();
            Assert.AreEqual(4, arena.bugs.Length);
            foreach (var slab in arena.opens) Assert.IsFalse(slab.solid);
            foreach (var bug in arena.bugs) Object.Destroy(bug.gameObject);
            for (int i = 0; i < 60 && !arena.Solved; i++) yield return null;
            Assert.IsTrue(arena.Solved);
            foreach (var slab in arena.opens) Assert.IsTrue(slab.solid);
        }

        // ---- The ways on ----

        [UnityTest]
        public IEnumerator LockedBridges_AreTooWideToJump()
        {
            foreach (var bug in Object.FindObjectsByType<RustBug>()) bug.gameObject.SetActive(false);
            foreach (var arm in Object.FindObjectsByType<Sweeper>()) arm.gameObject.SetActive(false);
            foreach (var jet in Object.FindObjectsByType<FlameJet>()) jet.gameObject.SetActive(false);
            yield return TooWideToJump(new[]
            {
                (from: new Vector3(0.7f, 0.1f, 31f), dir: Vector3.forward, name: "the first yard's bridge"),
                (from: new Vector3(28.7f, 0.1f, 59.5f), dir: Vector3.forward, name: "the first chimes' bridge"),
                (from: new Vector3(-13.3f, High + 0.1f, 107.6f), dir: Vector3.forward, name: "the storm ring's bridge"),
                (from: new Vector3(-7.4f, High + 0.1f, 136.8f), dir: Vector3.right, name: "the grand yard's bridge"),
                (from: new Vector3(20.5f, High + 0.1f, 136.8f), dir: Vector3.right, name: "the last chimes' bridge"),
            });
        }

        [UnityTest]
        public IEnumerator LockedBridges_CarryTheHeroAcross_OnceAwake()
        {
            foreach (var bug in Object.FindObjectsByType<RustBug>()) bug.gameObject.SetActive(false);
            foreach (var arm in Object.FindObjectsByType<Sweeper>()) arm.gameObject.SetActive(false);
            var bridges = new List<PhaseBlock[]> { Object.FindAnyObjectByType<ArenaLock>().opens };
            foreach (var ring in Object.FindObjectsByType<ChimeRing>()) bridges.Add(ring.opens);
            foreach (var grid in Object.FindObjectsByType<BeamGrid>())
                foreach (var goal in grid.goals)
                    if (goal.opens.Length > 0) bridges.Add(goal.opens);
            Assert.AreEqual(5, bridges.Count, "the storm ring's, two rings of chimes' and two light yards'");
            yield return CarryTheHero(bridges);
        }

        [UnityTest]
        public IEnumerator TopLedge_IsOutOfReach_WithoutTheLift()
        {
            // The best there is from the lift while it stands at the bottom: a jump with the spin's pop
            var gm = Started(Lift + Vector3.up * 0.2f);
            yield return Wait(0.3f);
            frame.jumpDown = frame.jumpHeld = true;
            yield return null;
            frame.jumpDown = false;
            float top = 0f;
            for (int i = 0; i < 240; i++)
            {
                frame.spinDown = i == 20;
                yield return null;
                top = Mathf.Max(top, gm.player.transform.position.y);
            }
            Assert.Less(top, 5f, "a jump from the foot of the lift comes nowhere near the mid ledge at 6.5 or the top at " + High);
        }
    }
}
