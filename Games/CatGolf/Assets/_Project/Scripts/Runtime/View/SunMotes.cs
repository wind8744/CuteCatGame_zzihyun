using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>볕이 드는 자리 하나에 천천히 떠오르는 먼지. 자리는 차례로 정해져 있어 무작위가 없다. 흔들림 줄이기면 떠 있기만 한다.</summary>
    internal sealed class SunMotes
    {
        private const int Count = 5;
        private const float RiseTime = 5f;
        private const float RiseHeight = 0.7f;
        private const float SwayWidth = 0.08f;
        private const float MostAlpha = 0.9f;
        private const float SideRoom = 0.15f;

        // 이어지는 자리가 고르게 흩어지는 비율 (황금비와 그 제곱의 역수)
        private const float AcrossStep = 0.618034f;
        private const float AlongStep = 0.381966f;

        private readonly SpriteRenderer[] _motes;
        private readonly Vector2 _min;
        private readonly Vector2 _size;
        private float _time;

        public SunMotes(SpritePen pen, Sprite mote, ZoneData sun)
        {
            // 동그란 볕은 그 안에 드는 네모로 본다
            float inside = (float)sun.X2 / Mathf.Sqrt(2f);
            var middle = new Vector2((float)sun.X1, (float)sun.Y1);
            Vector2 min = sun.IsCircle ? middle - Vector2.one * inside : middle;
            Vector2 max = sun.IsCircle ? middle + Vector2.one * inside : new Vector2((float)sun.X2, (float)sun.Y2);
            _min = min + Vector2.one * SideRoom;
            _size = Vector2.Max(max - min - 2f * SideRoom * Vector2.one, Vector2.zero);
            _motes = pen.AddMany("Mote", mote, ViewOrder.ZoneMark, Count);
            foreach (SpriteRenderer one in _motes) SpritePen.Show(one, true);
            Draw(false, 0f);
        }

        public void Draw(bool isCalm, float seconds)
        {
            if (!isCalm) _time += seconds;
            for (int i = 0; i < Count; i++)
            {
                float turn = _time / RiseTime + (float)i / Count;
                int round = (int)turn;
                float part = turn - round;

                // 한 바퀴마다 다른 자리에서 떠오른다
                int at = round * Count + i + 1;
                Vector2 place = _min + Vector2.Scale(_size, new Vector2(at * AcrossStep % 1f, at * AlongStep % 1f));
                place += new Vector2(SwayWidth * Mathf.Sin((part + at * AcrossStep) * 2f * Mathf.PI), RiseHeight * (part - 0.5f));
                SpritePen.Put(_motes[i].transform, place);
                SpritePen.Fade(_motes[i], MostAlpha * Mathf.Sin(part * Mathf.PI));
            }
        }
    }
}
