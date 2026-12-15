using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 턴마다 가장 큰 장면 하나를 고른다 (허브 §12.3). 사건마다 점수를 주고, 짧은 사이에 이어진 것을 더한다:
    /// 한 번 세게 친 것보다, 쳐서 날아간 몸이 동료를 맞히고 오이에 놀라는 것이 큰 장면이다.
    /// 매 틱 Observe 를 부른다. 세계를 바꾸지 않고 할당이 없다.
    /// </summary>
    internal sealed class HighlightWatch
    {
        // 이 안에 이어진 사건은 한 장면이다
        private const int ChainTicks = 45;
        private const int Capacity = 24;

        private readonly int[] _ticks = new int[Capacity];
        private readonly float[] _points = new float[Capacity];
        private readonly int[] _stars = new int[Capacity];
        private readonly SimEventType[] _kinds = new SimEventType[Capacity];
        private readonly float _playerScale;
        private int _count;
        private int _me;

        /// <summary>playerScale 은 내 고양이가 낀 사건의 점수에 곱한다.</summary>
        public HighlightWatch(float playerScale)
        {
            _playerScale = playerScale;
        }

        /// <summary>지금까지 가장 큰 장면. 아무 일도 없었으면 점수가 0 이다.</summary>
        public Highlight Best { get; private set; }

        public void BeginTurn(int playerCat)
        {
            _me = playerCat;
            _count = 0;
            Best = default;
        }

        /// <summary>그 틱의 사건들을 본다.</summary>
        public void Observe(World world, int tick)
        {
            SimEventBuffer events = world.Events;
            for (int i = 0; i < events.Count; i++)
            {
                SimEvent e = events[i];
                float points = PointsOf(world, e, out int star);
                if (points <= 0f) continue;
                if (e.Actor == _me || (star == _me)) points *= _playerScale;
                Add(tick, points, star, e.Type);
            }
        }

        private void Add(int tick, float points, int star, SimEventType kind)
        {
            // 오래된 것과 넘치는 것을 앞에서부터 버린다
            int drop = 0;
            while (drop < _count && (tick - _ticks[drop] > ChainTicks || _count - drop >= Capacity)) drop++;
            for (int i = drop; i < _count; i++)
            {
                _ticks[i - drop] = _ticks[i];
                _points[i - drop] = _points[i];
                _stars[i - drop] = _stars[i];
                _kinds[i - drop] = _kinds[i];
            }

            _count -= drop;
            _ticks[_count] = tick;
            _points[_count] = points;
            _stars[_count] = star;
            _kinds[_count] = kind;
            _count++;

            float sum = 0f;
            int top = 0;
            for (int i = 0; i < _count; i++)
            {
                sum += _points[i];
                if (_points[i] > _points[top]) top = i;
            }

            if (sum > Best.Score) Best = new Highlight(_ticks[0], tick, _stars[top], _kinds[top], sum);
        }

        // 웃긴 순서다: 떨어지기, 오이, 같은 편을 맞히기, 상대를 앞으로 날려 주기가 크고, 그냥 친 것은 작다
        private static float PointsOf(World world, in SimEvent e, out int star)
        {
            star = e.Target >= 0 && e.Target < world.CatCount ? e.Target : e.Actor;
            switch (e.Type)
            {
                case SimEventType.Hit:
                    float points = (e.Flags & SimEvent.FlagCharged) != 0 ? 2.5f : 1f;
                    if ((e.Flags & SimEvent.FlagOwnGoal) != 0) points += 2.5f;
                    if ((e.Flags & SimEvent.FlagCounter) != 0) points += 1f;
                    return points;
                case SimEventType.Bowl:
                    return world.GetCat(e.Actor).Team == world.GetCat(e.Target).Team ? 3.5f : 2.5f;
                case SimEventType.Clash:
                    return 2f;
                case SimEventType.ArmorBounce:
                    star = e.Actor;
                    return 2.5f;
                case SimEventType.BoxCollapse:
                    star = e.Actor;
                    return 3f;
                case SimEventType.CucumberScare:
                    return (e.Flags & SimEvent.FlagOwnItem) != 0 ? 7.2f : 4f;
                case SimEventType.YarnHit:
                    return (e.Flags & SimEvent.FlagReturned) != 0 ? 4f : 2f;
                case SimEventType.SpringLaunch:
                    // 남이 놓은 발판을 얻어 탔으면 그것이 장면이다
                    return (e.Flags & SimEvent.FlagOwnItem) != 0 ? 1.5f : 3f;
                case SimEventType.SpringBump:
                    return 3f;
                case SimEventType.VacuumBump:
                    return 2.5f;
                case SimEventType.VacuumCrash:
                    star = e.Actor;
                    return 3f;
                case SimEventType.HazardBump:
                    return 2.5f;
                case SimEventType.Fall:
                    star = e.Actor;
                    return 5f;
                default:
                    return 0f;
            }
        }
    }
}
