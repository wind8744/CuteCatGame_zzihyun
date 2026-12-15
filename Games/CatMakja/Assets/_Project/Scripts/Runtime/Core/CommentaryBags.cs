using System;

namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 사건마다 중계 문구의 주머니 하나. 섞어 두고 하나씩 꺼내, 다 쓰기 전에는 같은 줄이 다시 나오지 않는다 (허브 §12.1).
    /// 앱을 켜 둔 동안 경기와 씬을 넘어 이어지고, 저장하지는 않는다. 시뮬레이션의 난수와 상관없다.
    /// </summary>
    public sealed class CommentaryBags
    {
        private readonly Random _random;
        private readonly int[][] _orders = new int[Enum.GetValues(typeof(CommentaryKind)).Length][];
        private readonly int[] _next = new int[Enum.GetValues(typeof(CommentaryKind)).Length];

        public CommentaryBags(int seed)
        {
            _random = new Random(seed);
        }

        /// <summary>그 사건의 주머니를 미리 만들어 둔다: 달리는 도중에 할당하지 않는다. 이미 있으면 그대로 둔다.</summary>
        public void Prepare(CommentaryKind kind, int count)
        {
            int[] order = _orders[(int)kind];
            if (order == null || order.Length != count) Fill((int)kind, count);
        }

        /// <summary>그 사건의 글 하나를 꺼낸다 (0 .. count−1).</summary>
        public int Draw(CommentaryKind kind, int count)
        {
            int bag = (int)kind;
            int[] order = _orders[bag];
            if (order == null || order.Length != count)
            {
                order = Fill(bag, count);
            }
            else if (_next[bag] >= count)
            {
                Shuffle(order, order[count - 1]);
                _next[bag] = 0;
            }

            return order[_next[bag]++];
        }

        private int[] Fill(int bag, int count)
        {
            var order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;
            _orders[bag] = order;
            Shuffle(order, -1);
            _next[bag] = 0;
            return order;
        }

        // 주머니를 새로 채울 때, 방금 마지막으로 나온 줄(last)이 첫 줄이 되지 않게 한다
        private void Shuffle(int[] order, int last)
        {
            for (int i = order.Length - 1; i > 0; i--) Swap(order, i, _random.Next(i + 1));
            if (order.Length > 1 && order[0] == last) Swap(order, 0, 1 + _random.Next(order.Length - 1));
        }

        private static void Swap(int[] order, int a, int b)
        {
            (order[a], order[b]) = (order[b], order[a]);
        }
    }
}
