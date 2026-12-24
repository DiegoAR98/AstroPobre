using NUnit.Framework;

namespace TinkerTrek.Tests
{
    public class PipeMathTests
    {
        const int N = PipeMath.North, E = PipeMath.East, S = PipeMath.South, W = PipeMath.West;

        [Test]
        public void Turn_GoesClockwiseSeenFromAbove_AndComesRoundAfterFour()
        {
            Assert.AreEqual(E, PipeMath.Turn(N, 1));
            Assert.AreEqual(S, PipeMath.Turn(N, 2));
            Assert.AreEqual(W, PipeMath.Turn(N, 3));
            Assert.AreEqual(N | E, PipeMath.Turn(N | E, 4));
            Assert.AreEqual(E | S, PipeMath.Turn(N | E, 1), "an elbow");
            Assert.AreEqual(E | W, PipeMath.Turn(N | S, 1), "a straight");
            Assert.AreEqual(S | W | N, PipeMath.Turn(N | E | S, 2), "a tee");
        }

        [Test]
        public void Flow_NeedsTwoPlatesToFaceEachOther()
        {
            // Two plates side by side, steam from the west
            CollectionAssert.AreEqual(new[] { true, true }, PipeMath.Flow(2, 1, new[] { W | E, W | N }, 0, W));
            CollectionAssert.AreEqual(new[] { true, false }, PipeMath.Flow(2, 1, new[] { W | E, N | S }, 0, W), "the second plate turns its side to the first");
            CollectionAssert.AreEqual(new[] { false, false }, PipeMath.Flow(2, 1, new[] { N | S, W | E }, 0, W), "no opening where the steam comes in");
        }

        [Test]
        public void Flow_BranchesAtATee_AndEndsAtTheEdge()
        {
            // Three by three, row by row from the south-west; steam into the west side of the middle row
            int[] masks = { 0, N | E, W | E, W | E, W | N | S, 0, 0, N | S, 0 };
            CollectionAssert.AreEqual(new[] { false, true, true, true, true, false, false, true, false }, PipeMath.Flow(3, 3, masks, 3, W));
        }
    }
}
