using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TinkerTrek.Tests
{
    /// <summary>
    /// A player who cannot work a puzzle out is told what to do. This part of the shared tests plays that player at
    /// every puzzle of a level: it stands at the puzzle, reads the rule, waits to be stuck, and then does what the
    /// arrow shows and nothing else, through the real pieces, until the puzzle is solved. A puzzle with no answer,
    /// a piece that cannot be worked where it stands, or help that leads nowhere all fail here.
    /// </summary>
    public abstract partial class SteamLevelTests
    {
        /// <summary>Whether the level has boards the camera rises over. The first level has none.</summary>
        protected virtual bool HasLookouts => true;

        [UnityTest]
        public IEnumerator EveryPuzzle_ShowsItsRule_HelpsAfterAMinute_AndItsArrowLeadsToTheAnswer()
        {
            var gm = GameManager.Instance;
            gm.Begin();
            // Nothing knocks the hero about while they stand at a piece. The bugs of an arena stay, parked: they are its pieces
            var pieces = new HashSet<RustBug>();
            foreach (var arena in Object.FindObjectsByType<ArenaLock>()) pieces.UnionWith(arena.bugs);
            foreach (var b in Object.FindObjectsByType<RustBug>())
            {
                b.speed = 0f;
                b.enabled = pieces.Contains(b);
            }
            foreach (var s in Object.FindObjectsByType<Sweeper>()) s.enabled = false;
            foreach (var j in Object.FindObjectsByType<FlameJet>()) j.enabled = false;
            yield return null;

            var sites = new List<PuzzleSite>(PuzzleSite.All);
            sites.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
            Assert.Greater(sites.Count, 0, "the level has puzzles");
            var walked = new HashSet<PuzzleSite>();
            foreach (var site in sites) yield return Walk(gm, site, walked);
            foreach (var site in sites) Assert.IsTrue(site.Solved, site.title + " is solved at the end");
        }

        static IGuide GuideOf(PuzzleSite site) => site.puzzle as IGuide ?? site.guide as IGuide;

        /// <summary>One puzzle, from the hero's arrival to its answer.</summary>
        IEnumerator Walk(GameManager gm, PuzzleSite site, HashSet<PuzzleSite> walked)
        {
            if (!walked.Add(site)) yield break;
            string name = site.title;
            Assert.IsNotNull(GuideOf(site), name + " has an arrow for a stuck player");
            Assert.IsFalse(string.IsNullOrEmpty(site.rule), name + " has a rule to show");
            Assert.IsFalse(string.IsNullOrEmpty(site.stuckHint), name + " has a line for a stuck player");
            Assert.AreEqual(60f, site.stuckAfter, name + " helps after a minute");

            // On arrival: the rule, or the hint of the spot the hero stands on, and no arrow
            gm.player.Teleport(Stand(gm, site), Quaternion.identity);
            yield return Settle(gm);
            Assert.IsTrue(site.HeroHere, "the hero is at " + name);
            Assert.IsFalse(site.Solved, name + " is not solved on arrival");
            string shown = gm.hud.tip.text;
            bool spot = false;
            foreach (var zone in Object.FindObjectsByType<HintZone>())
                spot |= zone.text == shown && Vector3.Distance(gm.player.transform.position, zone.transform.position) < zone.radius;
            Assert.IsTrue(shown == site.rule || spot, "the rule of " + name + " is on screen, not: " + shown);
            Assert.IsFalse(gm.hud.marker.gameObject.activeSelf, "no arrow at " + name + " before the player is stuck");

            // Stuck: the line that says what to do, and the arrow on a piece
            site.stuckAfter = 0f;
            yield return null;
            yield return null;
            Assert.IsTrue(site.Hinted);
            Assert.AreEqual(site.stuckHint, gm.hud.tip.text, "a stuck player at " + name + " is told what to do");
            Assert.IsTrue(GuideOf(site).Next(gm.player.transform.position, out _, out _), name + " has a piece to point at from the start");
            Assert.IsTrue(gm.hud.marker.gameObject.activeSelf, "and the arrow is up at " + name);

            yield return Follow(gm, site, walked);
            foreach (var block in Opens(site)) Assert.IsTrue(block.solid, "and what " + name + " opens is open");

            // One more turn of a plate or a mirror undoes a yard, as a stray spin on the way out would. It is then at
            // work again: its line and its arrow are back, and the arrow leads to the answer once more
            if (Undo(site))
            {
                yield return null;
                yield return null;
                Assert.IsFalse(site.Solved, name + " is at work again once a piece is turned out of place");
                Assert.IsTrue(site.HeroHere, "the hero is still at " + name);
                Assert.AreEqual(site.stuckHint, gm.hud.tip.text, "the line for a stuck player is back at " + name);
                Assert.IsTrue(gm.hud.marker.gameObject.activeSelf, "and so is the arrow");
                yield return Follow(gm, site, walked);
                foreach (var block in Opens(site)) Assert.IsTrue(block.solid, "and what " + name + " opens is open again");
            }

            // The arrow goes with the puzzle, unless the hero now stands at another they are stuck at
            bool elsewhere = false;
            foreach (var other in PuzzleSite.All) elsewhere |= other != site && other.HeroHere && !other.Solved && other.Hinted;
            Assert.IsFalse(site.Next(out _, out _), "nothing is pointed at once " + name + " is done");
            if (!elsewhere) Assert.IsFalse(gm.hud.marker.gameObject.activeSelf, "the arrow goes when " + name + " is done");
        }

        /// <summary>Does what the arrow shows and nothing else, piece after piece, until the puzzle is solved.</summary>
        IEnumerator Follow(GameManager gm, PuzzleSite site, HashSet<PuzzleSite> walked)
        {
            string name = site.title;
            int steps = 0;
            for (; steps < 60 && !site.Solved; steps++)
            {
                if (!GuideOf(site).Next(gm.player.transform.position, out Vector3 at, out Vector3 push))
                {
                    // Nothing left to work. That is only right with the way on open: the arrow is then on the place
                    // to get to, and going there is the end of it. A guide that gives up with work to do fails here
                    Assert.Greater(site.goalRadius, 0f, name + " has nothing to point at, yet is not solved");
                    var plates = GuideOf(site) as PlateGuide;
                    Assert.IsNotNull(plates, "the arrow of " + name + " gives up with work still to do");
                    Assert.IsTrue(plates.prize == null, "the arrow of " + name + " leads on with its prize still there");
                    foreach (var block in plates.want) Assert.IsTrue(block.solid, "the arrow of " + name + " leads on over a block that is not there");
                    Assert.IsTrue(site.Next(out at, out push) && push == Vector3.zero && Over(at, site.goal), "with the way open the arrow of " + name + " is on the place to get to");
                    gm.player.Teleport(site.goal + Vector3.up * 0.1f, Quaternion.identity);
                    yield return Wait(0.2f);
                    break;
                }
                yield return Work(gm, site, at, push, walked);
            }
            frame = default;
            yield return Wait(0.3f);
            Assert.IsTrue(site.Solved, "following the arrow solves " + name + " (" + steps + " steps taken)");
            Debug.Log("Arrow walk, level " + gm.level + ": " + name + " solved in " + steps + " steps (" + site.Moves + " moves counted)");
        }

        /// <summary>
        /// Turns pieces of a solved yard of plates or mirrors, one after another, until it is solved no more. False for
        /// a puzzle that stays solved whatever is done at it afterwards.
        /// </summary>
        static bool Undo(PuzzleSite site)
        {
            switch (site.puzzle)
            {
                case PipeGrid pipes:
                    for (int cell = 0; cell < pipes.shape.Length && pipes.Solved; cell++)
                        if (pipes.shape[cell] != 0 && !pipes.Locked(cell)) pipes.Turn(cell);
                    Assert.IsFalse(pipes.Solved, "turning its plates undoes " + site.title);
                    return true;
                case BeamGrid light:
                    for (int cell = 0; cell < light.kind.Length && light.Solved; cell++)
                        if (light.kind[cell] == BeamMath.Mirror && !light.Locked(cell)) light.Turn(cell);
                    Assert.IsFalse(light.Solved, "turning its mirrors undoes " + site.title);
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Turns the camera to look along a way over the ground. The stick is turned by the camera, so held up it
        /// then runs along that way, and the camera has nothing to turn towards while it does.
        /// </summary>
        static void LookAlong(GameManager gm, Vector3 way)
        {
            gm.cam.yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            gm.cam.SnapTo();
        }

        /// <summary>Does what the arrow shows: works the piece it is on.</summary>
        IEnumerator Work(GameManager gm, PuzzleSite site, Vector3 at, Vector3 push, HashSet<PuzzleSite> walked)
        {
            switch (GuideOf(site))
            {
                case ChimeRing ring:
                {
                    Vector3 chime = ring.bells[Nearest(ring.bells, at)].position;
                    gm.player.Teleport(Beside(gm, chime, 1f, Middle(ring.bells) - chime), Quaternion.identity);
                    yield return Settle(gm);
                    yield return Spin(gm);
                    break;
                }
                case BellLock bells:
                    yield return Ring(gm, bells, Nearest(bells.bells, at));
                    break;
                case ArenaLock arena:
                {
                    RustBug bug = null;
                    foreach (var b in arena.bugs)
                        if (b != null && (bug == null || (b.transform.position - at).sqrMagnitude < (bug.transform.position - at).sqrMagnitude)) bug = b;
                    Vector3 feet = bug.transform.position;
                    feet.y = site.Focus.y; // a bug hops as it stands
                    gm.player.Teleport(Beside(gm, feet, 1.2f, site.Focus - feet), Quaternion.identity);
                    yield return Settle(gm);
                    yield return Spin(gm);
                    for (int i = 0; i < 120 && bug != null; i++) yield return null;
                    Assert.IsTrue(bug == null, "a spin beside the bug the arrow shows pops it");
                    break;
                }
                case PlateGuide plates:
                {
                    Plate plate = System.Array.Find(plates.plates, p => Over(at, p.transform.position));
                    if (plate != null)
                    {
                        // Down onto the plate from above it: a plate is pressed by stepping onto it
                        gm.player.Teleport(plate.transform.position + Vector3.up * 1.2f, Quaternion.identity);
                        yield return Settle(gm);
                        yield return Wait(0.1f);
                        break;
                    }
                    Assert.IsTrue(plates.prize != null, "the arrow of " + site.title + " is on a plate or on the prize");
                    Vector3 prize = plates.prize.transform.position;
                    // A prize on the ground of another puzzle is fetched by solving that one
                    foreach (var other in PuzzleSite.All)
                        if (other != site && !walked.Contains(other) && other.Holds(prize, 0f))
                        {
                            yield return Walk(gm, other, walked);
                            Assert.IsTrue(plates.prize == null, "the prize was taken on the way through " + other.title);
                            gm.player.Teleport(Stand(gm, site), Quaternion.identity);
                            yield return Settle(gm);
                            yield break;
                        }
                    gm.player.Teleport(prize + Vector3.down * 0.4f, Quaternion.identity);
                    for (int i = 0; i < 60 && plates.prize != null; i++) yield return null;
                    Assert.IsTrue(plates.prize == null, "the prize is taken");
                    break;
                }
                case Boiler boiler:
                    yield return WorkBoiler(gm, site, boiler, at);
                    break;
                case CartYard yard:
                    if (push == Vector3.zero)
                    {
                        gm.player.Teleport(Beside(gm, yard.reset.position, 0.95f, site.Focus - yard.reset.position, 1.3f), Quaternion.identity);
                        yield return Settle(gm);
                        yield return Wait(0.9f);
                        yield return Spin(gm);
                    }
                    else
                    {
                        LookAlong(gm, Vector3.forward); // a push along the rails is then the stick along the world's axes
                        yield return Push(gm, yard, Nearest(yard.carts, at), Mathf.RoundToInt(push.x), Mathf.RoundToInt(push.z));
                    }
                    break;
                case BeamGrid yard:
                {
                    int cell = 0;
                    for (int i = 1; i < yard.kind.Length; i++)
                        if ((yard.Centre(i) - at).sqrMagnitude < (yard.Centre(cell) - at).sqrMagnitude) cell = i;
                    Assert.AreEqual(BeamMath.Mirror, yard.kind[cell], "the arrow of a light yard is on a mirror");
                    gm.player.Teleport(Beside(gm, yard.Centre(cell), 1.2f, Vector3.left), Quaternion.identity);
                    yield return Settle(gm);
                    yield return Spin(gm);
                    break;
                }
                case PipeGrid yard:
                    gm.player.Teleport(yard.plates[Nearest(yard.plates, at)].position + Vector3.up * 0.1f, Quaternion.identity);
                    yield return Settle(gm);
                    yield return Spin(gm);
                    break;
                default:
                    Assert.Fail("no way to follow the arrow of " + site.title);
                    break;
            }
        }

        /// <summary>
        /// A boiler room. The arrow is on a wheel to turn, or on a vent to ride: up to a wheel on a ledge or a pole,
        /// up to the prize, or out of the room.
        /// </summary>
        IEnumerator WorkBoiler(GameManager gm, PuzzleSite site, Boiler boiler, Vector3 at)
        {
            Valve marked = System.Array.Find(boiler.valves, v => Over(at, v.transform.position));
            if (marked != null)
            {
                yield return TurnWheel(gm, marked, Vector3.right);
                yield break;
            }
            SteamVent vent = System.Array.Find(boiler.vents, v => Over(at, v.transform.position));
            Assert.IsNotNull(vent, "the arrow of a boiler room is on a wheel or on a vent");
            Vector3 from = vent.transform.position;

            // What the vent is ridden for: to a hero high over the room the arrow is on the wheel it throws them to
            boiler.Next(from + Vector3.up * 100f, out Vector3 high, out _);
            Valve wheel = System.Array.Find(boiler.valves, v => Over(high, v.transform.position));
            gm.player.Teleport(from + Vector3.up * 0.1f, Quaternion.identity);
            if (wheel == null)
            {
                // Up to the prize over the vent, or out of the room towards its goal
                bool prize = boiler.prize != null;
                LookAlong(gm, site.goal - from);
                for (int i = 0; i < 1500 && (prize ? boiler.prize != null : !site.Solved); i++)
                {
                    frame.move = !prize && gm.player.transform.position.y > from.y + 1f ? Vector2.up : Vector2.zero;
                    yield return null;
                }
                frame.move = Vector2.zero;
                Assert.IsTrue(prize ? boiler.prize == null : site.Solved, "the vent the arrow shows throws the hero " + (prize ? "to the prize" : "out of the room"));
                yield break;
            }

            Vector3 to = wheel.transform.position, flat = new Vector3(to.x - from.x, 0f, to.z - from.z);
            bool was = wheel.vent.open;
            if (flat.magnitude < 2f)
            {
                // A wheel on a pole beside the vent: a spin at the top of the throw turns it
                for (int i = 0; i < 1500 && wheel.vent.open == was; i++)
                {
                    frame.spinDown = Vector3.Distance(gm.player.transform.position + Vector3.up * 0.5f, to) < gm.player.tuning.spinRadius + wheel.reach - 0.3f;
                    yield return null;
                }
                frame.spinDown = false;
                Assert.AreNotEqual(was, wheel.vent.open, "the wheel on the pole is turned from the top of the vent the arrow shows");
                yield return Wait(1f);
                yield break;
            }
            // A wheel on a ledge: the vent throws the hero up, they steer over the ledge and land beside it
            float ledge = Beside(gm, to, 1f, -flat, 1.3f).y - 0.1f;
            LookAlong(gm, flat);
            yield return Ride(gm, from, Vector2.up, ledge);
            Assert.IsTrue(site.Next(out Vector3 now, out _) && Over(now, to), "up on the ledge the arrow is on the wheel itself");
            yield return TurnWheel(gm, wheel, -flat);
        }

        /// <summary>A spin beside a valve wheel, standing on the floor under it on the side of <paramref name="side"/> if there is room.</summary>
        IEnumerator TurnWheel(GameManager gm, Valve wheel, Vector3 side)
        {
            bool was = wheel.vent.open;
            gm.player.Teleport(Beside(gm, wheel.transform.position, 0.95f, side, 1.3f), Quaternion.identity);
            yield return Settle(gm);
            yield return Spin(gm);
            Assert.AreNotEqual(was, wheel.vent.open, "a spin beside the wheel the arrow shows turns it");
            yield return Wait(1f); // the wheel rests before it turns again, and the boiler shares the steam out
        }

        /// <summary>The blocks a puzzle makes solid when it is solved, for the puzzles that open something.</summary>
        static List<PhaseBlock> Opens(PuzzleSite site)
        {
            var opens = new List<PhaseBlock>();
            switch (site.puzzle)
            {
                case ChimeRing ring: opens.AddRange(ring.opens); break;
                case BellLock bells: opens.AddRange(bells.opens); break;
                case ArenaLock arena: opens.AddRange(arena.opens); break;
                case CartYard yard: opens.AddRange(yard.opens); break;
                case PipeGrid pipes:
                    foreach (var outlet in pipes.outlets) opens.AddRange(outlet.opens);
                    break;
                case BeamGrid light:
                    foreach (var goal in light.goals) opens.AddRange(goal.opens);
                    break;
            }
            return opens;
        }

        /// <summary>Whether the arrow hangs over a piece: straight above it, no more than a few metres up.</summary>
        static bool Over(Vector3 arrow, Vector3 piece) =>
            new Vector2(arrow.x - piece.x, arrow.z - piece.z).magnitude < 0.05f && arrow.y > piece.y && arrow.y < piece.y + 4f;

        static int Nearest(Transform[] pieces, Vector3 at)
        {
            int best = 0;
            for (int i = 1; i < pieces.Length; i++)
                if ((pieces[i].position - at).sqrMagnitude < (pieces[best].position - at).sqrMagnitude) best = i;
            return best;
        }

        static Vector3 Middle(Transform[] pieces)
        {
            Vector3 middle = Vector3.zero;
            foreach (var p in pieces) middle += p.position / pieces.Length;
            return middle;
        }

        /// <summary>Waits for the hero to stand, and a moment more for the pieces round them to notice.</summary>
        static IEnumerator Settle(GameManager gm)
        {
            yield return null;
            for (int i = 0; i < 180 && !gm.player.Grounded; i++) yield return null;
            yield return null;
            yield return null;
        }

        /// <summary>
        /// Open floor to stand on at a point: the floor under it, no more than <paramref name="drop"/> below the point,
        /// with room for the hero over it. The hero's own body is not in the way.
        /// </summary>
        static bool Floor(GameManager gm, Vector3 at, float drop, out Vector3 stand)
        {
            stand = at;
            float top = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(at + Vector3.up * 1.5f, Vector3.down, 1.8f + drop, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(gm.player.transform)) top = Mathf.Max(top, hit.point.y);
            if (top > at.y + 0.25f || top < at.y - drop - 0.25f) return false;
            stand = new Vector3(at.x, top + 0.1f, at.z);
            foreach (var c in Physics.OverlapSphere(stand + Vector3.up * 0.85f, 0.45f, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(gm.player.transform)) return false;
            return true;
        }

        /// <summary>A place to stand beside a piece, <paramref name="away"/> metres from it: on the side of <paramref name="first"/> if there is room, or on another.</summary>
        static Vector3 Beside(GameManager gm, Vector3 piece, float away, Vector3 first, float drop = 0.05f)
        {
            first.y = 0f;
            var sides = new List<Vector3> { Vector3.left, Vector3.right, Vector3.back, Vector3.forward };
            if (first.sqrMagnitude > 0.0001f) sides.Insert(0, first.normalized);
            foreach (var side in sides)
                if (Floor(gm, piece + side * away, drop, out Vector3 stand)) return stand;
            Assert.Fail("nowhere to stand beside the piece at " + piece);
            return default;
        }

        /// <summary>A place to stand at a puzzle: the middle of its ground, or else somewhere on it or in the room round it.</summary>
        static Vector3 Stand(GameManager gm, PuzzleSite site)
        {
            foreach (float part in new[] { 0f, 0.6f, 0.3f, 0.9f })
                for (int k = 0; k < 8; k++)
                {
                    var way = new Vector3(new[] { 0, 0, -1, 1, -1, 1, -1, 1 }[k], 0f, new[] { -1, 1, 0, 0, -1, -1, 1, 1 }[k]);
                    Vector3 at = site.Focus + new Vector3(way.x * site.half.x, 0f, way.z * site.half.y) * part;
                    if (Floor(gm, at, 0.05f, out Vector3 stand)) return stand;
                    if (part == 0f) break;
                }
            return Footing(site);
        }
    }

    /// <summary>The first level, for the tests every level shares: its puzzles have names, rules, help and an answer.</summary>
    public class Level1PuzzleTests : SteamLevelTests
    {
        protected override string Scene => "Level01";
        protected override bool HasLookouts => false;

        /// <summary>
        /// The slabs a timed plate wakes carry a run that starts on the plate, with time to spare. Where the slabs
        /// stand apart the run hops: a short press of the jump at each edge.
        /// </summary>
        IEnumerator RunOver(Plate plate, float spare)
        {
            foreach (var b in Object.FindObjectsByType<RustBug>()) b.enabled = false;
            var gm = Started(plate.transform.position + Vector3.up * 0.1f);
            for (int i = 0; i < 600 && !plate.on[0].solid; i++) yield return null;
            Assert.IsTrue(plate.on[0].solid, "the plate wakes the bridge");
            float far = plate.on[plate.on.Length - 1].GetComponent<Collider>().bounds.max.z + 1f, floor = plate.transform.position.y, lowest = floor;
            int frames = 0, held = 0;
            frame.move = Vector2.up;
            for (; frames < 1200 && gm.player.transform.position.z < far; frames++)
            {
                Vector3 p = gm.player.transform.position;
                lowest = Mathf.Min(lowest, p.y);
                bool edge = gm.player.Grounded && !Physics.Raycast(p + new Vector3(0f, 0.5f, 0.7f), Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore);
                frame.jumpDown = edge;
                if (edge) held = 6;
                frame.jumpHeld = held-- > 0;
                yield return null;
            }
            frame = default;
            Assert.Greater(gm.player.transform.position.z, far, "over the bridge");
            Assert.Greater(lowest, floor - 0.3f, "and never under it");
            Assert.Less(frames / 60f + spare, plate.holdSeconds, "with " + spare + " s to spare before its time is up");
        }

        static Plate TimedPlate(float z) => System.Array.Find(Object.FindObjectsByType<Plate>(), p => p.holdSeconds > 0f && Mathf.Abs(p.transform.position.z - z) < 2f);

        [UnityTest]
        public IEnumerator EastStone_IsNotDoneWith_UntilItsCellIsFetched_AndTheHeroIsBack()
        {
            foreach (var b in Object.FindObjectsByType<RustBug>()) b.enabled = false;
            var east = System.Array.Find(Object.FindObjectsByType<PuzzleSite>(), s => s.title == "East stone");
            Vector3 stone = east.transform.position + new Vector3(0f, 0.1f, -4f), fork = east.goal + Vector3.up * 0.1f;
            var gm = Started(stone);
            yield return Wait(0.3f);
            Assert.IsTrue(east.HeroHere, "the hero is out on the east stone");
            Assert.IsNotNull(east.prize, "which has a power cell to fetch");

            // Back at the fork without the cell, after a fall or a change of mind: the stone is not done with
            gm.player.Teleport(fork, Quaternion.identity);
            yield return Wait(0.3f);
            Assert.IsFalse(east.Solved, "back at the fork without the cell, the east stone is not done with");
            gm.player.Teleport(stone, Quaternion.identity);
            east.stuckAfter = 0f;
            yield return Wait(0.3f);
            Assert.AreEqual(east.stuckHint, gm.hud.tip.text, "so its help is there when the hero comes back for the cell");
            Assert.IsTrue(gm.hud.marker.gameObject.activeSelf, "with its arrow");

            // With the cell taken but the hero still out east it is not done with either: the way back may be shut
            gm.player.Teleport(east.prize.transform.position + Vector3.down * 0.4f, Quaternion.identity);
            for (int i = 0; i < 60 && east.prize != null; i++) yield return null;
            Assert.IsTrue(east.prize == null, "the cell is taken");
            Assert.IsFalse(east.Solved, "out east with the cell, the stone is not done with yet");
            gm.player.Teleport(fork, Quaternion.identity);
            yield return Wait(0.3f);
            Assert.IsTrue(east.Solved, "back at the fork with the cell, it is");
        }

        [UnityTest]
        public IEnumerator QuickBridge_LastsForARunFromItsPlate() { yield return RunOver(TimedPlate(113.6f), 1f); }

        [UnityTest]
        public IEnumerator DashBridge_LastsForARunFromItsPlate() { yield return RunOver(TimedPlate(264.3f), 1f); }
    }
}
