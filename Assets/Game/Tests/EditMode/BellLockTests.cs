using System.Collections.Generic;
using NUnit.Framework;

namespace TinkerTrek.Tests
{
    /// <summary>The rule of a bell lock with a board, and what it asks of a player.</summary>
    public class BellLockTests
    {
        [Test]
        public void InTurn_CountsTheBellsRungInTheirOwnTurn()
        {
            Assert.AreEqual(4, BellLock.InTurn(new[] { 0, 1, 2, 3 }));
            Assert.AreEqual(2, BellLock.InTurn(new[] { 1, 0, 2, 3 }));
            Assert.AreEqual(0, BellLock.InTurn(new[] { 1, 2, 3, 0 }));
            Assert.AreEqual(1, BellLock.InTurn(new[] { 0, -1, -1, -1 }), "a turn to come counts for nothing");
        }

        /// <summary>
        /// A player who reads the board rings only orders that fit every row on it. However unlucky their picks,
        /// they open three bells in four rounds and four bells in six: 2n - 2, one more than the rows of the board.
        /// With four bells the reading pays: under four rounds as a rule, where ringing orders blind takes twelve.
        /// </summary>
        [TestCase(3)]
        [TestCase(4)]
        public void APlayerWhoReadsTheBoard_OpensTheLockInFewRounds(int bells)
        {
            var orders = new List<int[]>();
            Orders(new int[bells], 0, new bool[bells], orders);
            // The lamps each order lights against each answer. The lock counts bell 0 at turn 0 and so on, so the
            // bells are first given the numbers of their turns in that answer
            var lit = new int[orders.Count, orders.Count];
            for (int rung = 0; rung < orders.Count; rung++)
                for (int answer = 0; answer < orders.Count; answer++)
                {
                    var asRung = new int[bells];
                    for (int turn = 0; turn < bells; turn++) asRung[turn] = System.Array.IndexOf(orders[answer], orders[rung][turn]);
                    lit[rung, answer] = BellLock.InTurn(asRung);
                }
            int Lamps(int rung, int answer) => lit[rung, answer];

            // The unluckiest reader: of the orders that still fit, they ring the one that leaves the most to do
            var memo = new Dictionary<long, int>();
            int Unlucky(long fit)
            {
                if (memo.TryGetValue(fit, out int known)) return known;
                int worst = 0;
                for (int rung = 0; rung < orders.Count; rung++)
                {
                    if ((fit >> rung & 1) == 0) continue;
                    for (int lamps = 0; lamps <= bells; lamps++)
                    {
                        long left = 0;
                        for (int answer = 0; answer < orders.Count; answer++)
                            if ((fit >> answer & 1) != 0 && Lamps(rung, answer) == lamps) left |= 1L << answer;
                        if (left != 0) worst = System.Math.Max(worst, lamps == bells ? 1 : 1 + Unlucky(left));
                    }
                }
                return memo[fit] = worst;
            }
            Assert.AreEqual(2 * bells - 2, Unlucky((1L << orders.Count) - 1), "rounds for the unluckiest player who reads the board");

            // A plain reader: the first order, as a dictionary lists them, that fits every row
            float total = 0f;
            for (int answer = 0; answer < orders.Count; answer++)
            {
                long fit = (1L << orders.Count) - 1;
                for (int round = 1; ; round++)
                {
                    int rung = 0;
                    while ((fit >> rung & 1) == 0) rung++;
                    int lamps = Lamps(rung, answer);
                    if (lamps == bells)
                    {
                        total += round;
                        break;
                    }
                    for (int other = 0; other < orders.Count; other++)
                        if (Lamps(rung, other) != lamps) fit &= ~(1L << other);
                }
            }
            float blind = (orders.Count + 1) * 0.5f; // orders rung blind, none twice
            if (bells > 3) Assert.Less(total / orders.Count, blind / 3f, "rounds for a reader, against " + blind + " rung blind");
        }

        static void Orders(int[] order, int turn, bool[] used, List<int[]> all)
        {
            if (turn == order.Length)
            {
                all.Add((int[])order.Clone());
                return;
            }
            for (int bell = 0; bell < order.Length; bell++)
            {
                if (used[bell]) continue;
                used[bell] = true;
                order[turn] = bell;
                Orders(order, turn + 1, used, all);
                used[bell] = false;
            }
        }
    }
}
