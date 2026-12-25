using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 고양이마다 앞 틱의 자리를 기억해, 화면 프레임이 고정 틱과 어긋나도 그 사이를 이어 그리게 한다. 규칙은 이 값을 보지 않는다.
    /// </summary>
    internal sealed class DrawTrail
    {
        // 한 틱에 이보다 멀리 간 것은 걸은 것이 아니라 옮겨진 것이다 (집사의 손). 사이를 잇지 않고 바로 그 자리에 그린다.
        private const float JumpDistance = 1f;

        private World _world;
        private readonly float[] _fromX = new float[World.MaxCats];
        private readonly float[] _fromY = new float[World.MaxCats];

        public DrawTrail(World world)
        {
            _world = world;
        }

        /// <summary>따라갈 세계를 바꾼다 (온라인의 다시 보기는 턴마다 새 세계다). 자리는 Keep 으로 다시 잡는다.</summary>
        public void Bind(World world)
        {
            _world = world;
        }

        /// <summary>틱을 돌기 전에 지금 자리를 기억한다.</summary>
        public void Keep()
        {
            for (int i = 0; i < _world.CatCount; i++) Keep(i);
        }

        /// <summary>틱을 돈 뒤에 부른다: 순간에 옮겨진 고양이는 잇지 않는다.</summary>
        public void SkipJumps()
        {
            for (int i = 0; i < _world.CatCount; i++)
            {
                CatBody cat = _world.GetCat(i);
                float dx = cat.X - _fromX[i];
                float dy = cat.Y - _fromY[i];
                if (dx * dx + dy * dy > JumpDistance * JumpDistance) Keep(i);
            }
        }

        public float X(int cat, float blend)
        {
            return _fromX[cat] + (_world.GetCat(cat).X - _fromX[cat]) * blend;
        }

        public float Y(int cat, float blend)
        {
            return _fromY[cat] + (_world.GetCat(cat).Y - _fromY[cat]) * blend;
        }

        private void Keep(int index)
        {
            CatBody cat = _world.GetCat(index);
            _fromX[index] = cat.X;
            _fromY[index] = cat.Y;
        }
    }
}
