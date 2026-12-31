using UnityEngine;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>얻은 점수가 공이 떨어진 구멍에서 칠판의 칸으로 날아간다. 누구 차례든 어느 구멍이 누구의 점수를 냈는지 이어진다. 흰 공에는 없다.</summary>
    internal sealed class PipView
    {
        private const int Room = 6;
        private const float Seconds = 0.5f;
        private const float Size = 0.058f;

        private readonly SpriteRenderer[][] _pips = new SpriteRenderer[PoolMatch.Sides][];
        private readonly Vector2[][] _from = new Vector2[PoolMatch.Sides][];
        private readonly float[][] _time = new float[PoolMatch.Sides][];
        private readonly int[] _next = new int[PoolMatch.Sides];
        private readonly int[] _flying = new int[PoolMatch.Sides];

        public PipView(SpritePen pen, PoolShapesAsset shapes)
        {
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                _pips[side] = pen.AddMany("Pip" + side + "_", shapes.MarkOf(side), ViewOrder.Pip, PoolPalette.Of(side), Room);
                _from[side] = new Vector2[Room];
                _time[side] = new float[Room];
            }
        }

        /// <summary>아직 날아가고 있어 칠판에 켜지지 않은 점수.</summary>
        public int FlyingOf(int side) => _flying[side];

        public void Fly(int side, Vector2 from)
        {
            int i = _next[side];
            _next[side] = (i + 1) % Room;
            _from[side][i] = from;
            _time[side][i] = 0f;
            SpritePen.Put(_pips[side][i], from, Size);
            SpritePen.Show(_pips[side][i], true);
        }

        /// <param name="board">점수 칸의 자리를 안다.</param>
        public void Draw(BoardView board, float seconds)
        {
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                _flying[side] = 0;
                Vector2 to = board.NextSlot(side);
                for (int i = 0; i < Room; i++)
                {
                    SpriteRenderer pip = _pips[side][i];
                    if (!pip.gameObject.activeSelf) continue;
                    _time[side][i] += seconds;
                    float share = _time[side][i] / Seconds;
                    if (share >= 1f)
                    {
                        SpritePen.Show(pip, false);
                        continue;
                    }

                    _flying[side]++;

                    // 구멍 위에 잠깐 떴다가 간다
                    float eased = share * share * (3f - 2f * share);
                    SpritePen.Put(pip, Vector2.Lerp(_from[side][i], to, eased * eased), Size * Mathf.Lerp(1.2f, 0.7f, share));
                }
            }
        }
    }
}
