using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace TinkerTrek.Tests
{
    public class BeamMathTests
    {
        const int N = 0, E = 1, S = 2, W = 3;
        const int o = BeamMath.Empty, M = BeamMath.Mirror, P = BeamMath.Prism, C = BeamMath.Crystal, A = BeamMath.Alarm;

        [Test]
        public void Reflect_TurnsABeamAQuarter_EitherWayByTheLean()
        {
            // Lean 0 runs from south-west to north-east
            Assert.AreEqual(N, BeamMath.Reflect(E, 0));
            Assert.AreEqual(E, BeamMath.Reflect(N, 0));
            Assert.AreEqual(S, BeamMath.Reflect(W, 0));
            Assert.AreEqual(W, BeamMath.Reflect(S, 0));
            // Lean 1 runs from north-west to south-east
            Assert.AreEqual(S, BeamMath.Reflect(E, 1));
            Assert.AreEqual(W, BeamMath.Reflect(N, 1));
            Assert.AreEqual(N, BeamMath.Reflect(W, 1));
            Assert.AreEqual(E, BeamMath.Reflect(S, 1));
        }

        [Test]
        public void Beam_RunsStraight_AndStopsAtACrystal()
        {
            // One row of four, the beam comes in from the west
            CollectionAssert.AreEqual(new[] { true, true, true, false }, BeamMath.Trace(4, 1, new[] { o, o, C, o }, new int[4], 0, E));
            CollectionAssert.AreEqual(new[] { true, true, false, false }, BeamMath.Trace(4, 1, new[] { o, A, C, o }, new int[4], 0, E), "an alarm lamp stops it too");
        }

        [Test]
        public void Mirror_TurnsTheBeam_ByItsLean()
        {
            // Two rows of two; squares are numbered from the south-west. A mirror in the south-east corner.
            var kind = new[] { o, M, o, C };
            CollectionAssert.AreEqual(new[] { true, true, false, true }, BeamMath.Trace(2, 2, kind, new[] { 0, 0, 0, 0 }, 0, E), "turned north to the crystal");
            CollectionAssert.AreEqual(new[] { true, true, false, false }, BeamMath.Trace(2, 2, kind, new[] { 0, 1, 0, 0 }, 0, E), "turned south, out of the yard");
        }

        [Test]
        public void Prism_LetsTheBeamThrough_AndTurnsACopy()
        {
            // The south row is a square, a prism and a crystal; a second crystal lies north of the prism
            var lit = BeamMath.Trace(3, 2, new[] { o, P, C, o, C, o }, new int[6], 0, E);
            CollectionAssert.AreEqual(new[] { true, true, true, false, true, false }, lit);
        }

        [Test]
        public void Beam_CaughtInARingOfMirrors_Ends()
        {
            // A prism lets the beam into a ring of three mirrors that leads back to the prism
            var kind = new[] { P, M, M, M };
            var lean = new[] { 0, 0, 1, 1 };
            var segments = new List<Vector4>();
            var lit = BeamMath.Trace(2, 2, kind, lean, 0, E, segments);
            CollectionAssert.AreEqual(new[] { true, true, true, true }, lit);
            Assert.Less(segments.Count, 12, "each stretch is drawn once");
        }

        [Test]
        public void Segments_JoinTheLampToWhereTheBeamEnds()
        {
            var segments = new List<Vector4>();
            BeamMath.Trace(3, 1, new[] { o, o, C }, new int[3], 0, E, segments);
            Assert.AreEqual(1, segments.Count);
            Assert.AreEqual(new Vector4(-1f, 0f, 2f, 0f), segments[0], "from the lamp, one square outside the yard, to the crystal");
        }
    }
}
