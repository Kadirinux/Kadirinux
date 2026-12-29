using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Yawa.SideGame.Core;

namespace Yawa.Tests.EditMode
{
    public sealed class LinkGameTests
    {
        [Test]
        public void SameSeedAndMoves_GiveSameResult()
        {
            LinkGame game = Play(11UL, out List<IReadOnlyList<int>> moves);
            LinkGame? replay = LinkGame.Replay(11UL, moves);

            Assert.That(replay, Is.Not.Null);
            Assert.That(replay!.Board, Is.EqualTo(game.Board));
            Assert.That(replay.Performance, Is.EqualTo(game.Performance));
        }

        [Test]
        public void ForgedMoves_AreRejected()
        {
            var game = new LinkGame(11UL);
            int[][] forged =
            {
                new[] { 0, 1 },
                new[] { 0, 0, 0 },
                new[] { 0, 35, 1 },
                new[] { -1, 0, 1 },
                new[] { 36, 37, 38 },
                Enumerable.Range(0, 36).ToArray(),
            };
            int[] before = game.Board.ToArray();

            foreach (int[] move in forged)
            {
                Assert.That(game.TryPlay(move), Is.False);
                Assert.That(LinkGame.Replay(11UL, new[] { move }), Is.Null);
            }

            Assert.That(game.Board, Is.EqualTo(before));
            Assert.That(game.MovesLeft, Is.EqualTo(LinkGame.MOVE_COUNT));
        }

        [Test]
        public void EveryBoard_KeepsAMoveUntilTheEnd()
        {
            for (ulong seed = 1; seed <= 200; seed++)
            {
                LinkGame game = Play(seed, out _);
                Assert.That(game.IsFinished, Is.True);
                Assert.That(game.Board, Has.All.InRange(0, LinkGame.CHEST));
                Assert.That(game.Performance, Is.InRange(0m, 1m));
            }
        }

        [Test]
        public void MovesAfterTheEnd_AreRejected()
        {
            LinkGame game = Play(3UL, out _);

            Assert.That(game.TryPlay(game.FindMove()!), Is.False);
        }

        [Test]
        public void ThinkingPlayer_EarnsMoreThanCarelessOne()
        {
            decimal careless = Enumerable.Range(1, 60).Average(seed => Play((ulong)seed, out _).Performance);
            decimal thinking = Enumerable.Range(1, 60).Average(seed => PlayForOrders((ulong)seed).Performance);

            TestContext.WriteLine($"Rastgele {careless:0.00}, düşünen {thinking:0.00}");
            Assert.That(thinking, Is.GreaterThan(careless + 0.1m));
            Assert.That(careless, Is.LessThan(0.75m));
        }

        private static LinkGame Play(ulong seed, out List<IReadOnlyList<int>> moves)
        {
            var game = new LinkGame(seed);
            moves = new List<IReadOnlyList<int>>();
            while (!game.IsFinished)
            {
                IReadOnlyList<int> move = game.FindMove()!;
                Assert.That(game.TryPlay(move), Is.True);
                moves.Add(move);
            }

            return game;
        }

        /// <summary>Bekleyen sipariş için bulabildiği en uzun zinciri oynar.</summary>
        private static LinkGame PlayForOrders(ulong seed)
        {
            var game = new LinkGame(seed);
            while (!game.IsFinished)
            {
                List<int> best = Enumerable.Range(0, game.Board.Count)
                    .Where(cell => game.Orders.Any(order => order.Left > 0 && order.Kind == game.Board[cell]))
                    .Select(cell => ExtendGreedily(game, cell))
                    .OrderByDescending(chain => chain.Count)
                    .FirstOrDefault() ?? new List<int>();
                game.TryPlay(best.Count >= LinkGame.MIN_CHAIN ? best : game.FindMove()!);
            }

            return game;
        }

        private static List<int> ExtendGreedily(LinkGame game, int start)
        {
            var chain = new List<int> { start };
            for (int next = FindNext(game, chain); next >= 0; next = FindNext(game, chain))
            {
                chain.Add(next);
            }

            return chain;
        }

        private static int FindNext(LinkGame game, List<int> chain)
        {
            for (int cell = 0; cell < game.Board.Count; cell++)
            {
                if (game.CanExtend(chain, cell))
                {
                    return cell;
                }
            }

            return -1;
        }
    }
}
