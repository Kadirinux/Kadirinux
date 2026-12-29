using System;
using System.Collections.Generic;
using System.Linq;
using Yawa.Economy;

namespace Yawa.SideGame.Core
{
    /// <summary>
    /// "Bağla Sat" yan oyunu: yan yana aynı mallar bağlanır, müşterilerin siparişi tamamlanır.
    /// Tohum ve hamleler aynıysa sonuç da aynıdır; ödül, hamleler yeniden oynatılarak hesaplanır,
    /// böylece istemcinin söylediği puana güvenmek gerekmez.
    /// </summary>
    public sealed class LinkGame
    {
        public const int COLUMNS = 6;
        public const int ROWS = 6;
        public const int KIND_COUNT = 5;
        public const int MIN_CHAIN = 3;

        /// <summary>Bu uzunluktaki zincir son karesine sandık bırakır.</summary>
        public const int CHEST_CHAIN = 6;

        /// <summary>Her mala uyan, patlayınca çevresini de toplayan sandık.</summary>
        public const int CHEST = KIND_COUNT;
        public const int MOVE_COUNT = 12;
        public const int ORDER_COUNT = 3;

        private const int EMPTY = -1;
        private const int CELL_COUNT = COLUMNS * ROWS;
        private const int MIN_ORDER = 5;
        private const int ORDER_SPREAD = 4;

        /// <summary>Başarının siparişten gelen payı; kalanı artan hamlelerden gelir.</summary>
        private const decimal ORDER_SHARE = 0.8m;

        private readonly DeterministicRandom random;
        private readonly int[] board = new int[CELL_COUNT];
        private readonly LinkOrder[] orders;

        public LinkGame(ulong seed)
        {
            random = new DeterministicRandom(seed);
            Deal();

            // Siparişler farklı mallardan seçilir; aynı malı iki müşteri isterse oyun tek renge kilitlenir.
            List<int> kinds = Enumerable.Range(0, KIND_COUNT).ToList();
            orders = new LinkOrder[ORDER_COUNT];
            for (int index = 0; index < ORDER_COUNT; index++)
            {
                int picked = random.NextInt(kinds.Count);
                orders[index] = new LinkOrder(kinds[picked], MIN_ORDER + random.NextInt(ORDER_SPREAD));
                kinds.RemoveAt(picked);
            }
        }

        /// <summary>Satır satır, soldan sağa mal numaraları.</summary>
        public IReadOnlyList<int> Board => board;

        public IReadOnlyList<LinkOrder> Orders => orders;

        public int MovesLeft { get; private set; } = MOVE_COUNT;

        public bool IsWon => orders.All(order => order.Left == 0);

        public bool IsFinished => IsWon || MovesLeft == 0;

        /// <summary>0 ile 1 arasında başarı. Yarım kalan sipariş de payını alır.</summary>
        public decimal Performance
        {
            get
            {
                decimal delivered = orders.Sum(order => order.Needed - order.Left) / (decimal)orders.Sum(order => order.Needed);
                decimal spared = IsWon ? MovesLeft / (decimal)MOVE_COUNT : 0m;
                return (delivered * ORDER_SHARE) + (spared * (1m - ORDER_SHARE));
            }
        }

        /// <returns>Hamlelerden biri kurala uymuyorsa null.</returns>
        public static LinkGame? Replay(ulong seed, IReadOnlyList<IReadOnlyList<int>> moves)
        {
            var game = new LinkGame(seed);
            return moves.All(move => game.TryPlay(move)) ? game : null;
        }

        /// <summary>Zincire bu kare eklenebilir mi? Arayüz parmak kayarken sorar.</summary>
        public bool CanExtend(IReadOnlyList<int> chain, int cell)
        {
            if (cell < 0 || cell >= CELL_COUNT)
            {
                return false;
            }

            if (chain.Count == 0)
            {
                return true;
            }

            if (chain.Contains(cell) || !AreNeighbors(chain[chain.Count - 1], cell))
            {
                return false;
            }

            int kind = GetChainKind(chain);
            return board[cell] == CHEST || kind == CHEST || board[cell] == kind;
        }

        /// <summary>Zinciri oynar. Kurala uymayan zincir tahtayı değiştirmez ve hamle harcamaz.</summary>
        public bool TryPlay(IReadOnlyList<int> chain)
        {
            if (IsFinished || !IsValidChain(chain))
            {
                return false;
            }

            int chainKind = GetChainKind(chain);
            foreach (int cell in FindBurstCells(chain))
            {
                // Sandık, zincirin malı sayılır. Yalnızca sandıktan kurulu zincirin malı yoktur.
                int kind = board[cell] == CHEST ? chainKind : board[cell];
                board[cell] = EMPTY;
                orders.FirstOrDefault(order => order.Kind == kind)?.Deliver();
            }

            if (chain.Count >= CHEST_CHAIN)
            {
                board[chain[chain.Count - 1]] = CHEST;
            }

            Refill();
            MovesLeft--;
            if (!HasMove())
            {
                Deal();
            }

            return true;
        }

        public bool HasMove() => FindMove() != null;

        /// <summary>Tahtada oynanabilecek bir zincir; ipucu göstermek için de kullanılır.</summary>
        public IReadOnlyList<int>? FindMove()
        {
            for (int cell = 0; cell < CELL_COUNT; cell++)
            {
                List<int>? found = Extend(new List<int> { cell });
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static bool AreNeighbors(int first, int second) =>
            first != second
            && Math.Abs((first % COLUMNS) - (second % COLUMNS)) <= 1
            && Math.Abs((first / COLUMNS) - (second / COLUMNS)) <= 1;

        private List<int>? Extend(List<int> chain)
        {
            if (chain.Count >= MIN_CHAIN)
            {
                return chain;
            }

            for (int cell = 0; cell < CELL_COUNT; cell++)
            {
                if (CanExtend(chain, cell))
                {
                    List<int>? found = Extend(new List<int>(chain) { cell });
                    if (found != null)
                    {
                        return found;
                    }
                }
            }

            return null;
        }

        private bool IsValidChain(IReadOnlyList<int> chain)
        {
            if (chain.Count < MIN_CHAIN || chain.Count > CELL_COUNT)
            {
                return false;
            }

            var checkedCells = new List<int>(chain.Count);
            foreach (int cell in chain)
            {
                if (!CanExtend(checkedCells, cell))
                {
                    return false;
                }

                checkedCells.Add(cell);
            }

            return true;
        }

        private int GetChainKind(IReadOnlyList<int> chain)
        {
            foreach (int cell in chain)
            {
                if (board[cell] != CHEST)
                {
                    return board[cell];
                }
            }

            return CHEST;
        }

        private IEnumerable<int> FindBurstCells(IReadOnlyList<int> chain)
        {
            var cells = new SortedSet<int>(chain);
            foreach (int chest in chain.Where(cell => board[cell] == CHEST))
            {
                cells.UnionWith(Enumerable.Range(0, CELL_COUNT).Where(cell => AreNeighbors(chest, cell)));
            }

            return cells;
        }

        /// <summary>Mallar aşağı düşer, boşalan yerlere üstten yenisi gelir.</summary>
        private void Refill()
        {
            for (int column = 0; column < COLUMNS; column++)
            {
                int target = ROWS - 1;
                for (int row = ROWS - 1; row >= 0; row--)
                {
                    int kind = board[(row * COLUMNS) + column];
                    if (kind != EMPTY)
                    {
                        board[(target * COLUMNS) + column] = kind;
                        target--;
                    }
                }

                for (; target >= 0; target--)
                {
                    board[(target * COLUMNS) + column] = random.NextInt(KIND_COUNT);
                }
            }
        }

        /// <summary>Tahtayı baştan dağıtır; oynanacak zincir yoksa yeniden dener.</summary>
        private void Deal()
        {
            do
            {
                for (int cell = 0; cell < CELL_COUNT; cell++)
                {
                    board[cell] = random.NextInt(KIND_COUNT);
                }
            }
            while (!HasMove());
        }
    }

    public sealed class LinkOrder
    {
        internal LinkOrder(int kind, int needed)
        {
            Kind = kind;
            Needed = needed;
            Left = needed;
        }

        public int Kind { get; }

        public int Needed { get; }

        public int Left { get; private set; }

        internal void Deliver() => Left = Math.Max(0, Left - 1);
    }
}
