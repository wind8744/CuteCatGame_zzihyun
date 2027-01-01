using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 삼구에서 쿠션이 세어지는 모습 (M2 §5.6): 치는 쪽 고양이 앞의 둘로 세는 난간, 겨눈 선이 쿠션에 닿는 데마다의 번호, 구르는 동안 닿은 자리에 찍히는 도장.
    /// 번호와 도장은 같은 숫자다: 그때까지 센 쿠션의 수. 고양이 앞이면 둘을 세므로 하나를 건너뛴다.
    /// </summary>
    internal sealed class CushionView
    {
        // 선과 번호가 쿠션을 몇 번까지 세나. 숫자 그림도 이만큼이다.
        public const int Most = 9;
        private const int Marks = 2;
        private const float DigitSize = 0.078f;

        // 번호는 난간의 바깥쪽에 선다: 선이 꺾이는 데를 덮지 않는다
        private const float Outside = 0.03f;
        private const float RailWidth = 0.02f;
        private const float RailOutside = 0.016f;
        private const float RailAlpha = 0.75f;
        private const float RailSwell = 0.25f;
        private const float MarkInside = 0.05f;
        private const float MarkApart = 0.019f;
        private const float MarkSize = 0.03f;
        private const float PopSeconds = 0.25f;
        private const float PopMore = 0.9f;

        private readonly CaromSetup _setup;
        private readonly SpriteRenderer _rail;
        private readonly SpriteRenderer[] _marks;
        private readonly SpriteRenderer[] _digits = new SpriteRenderer[Most];
        private readonly Vector2[] _places = new Vector2[Most];
        private readonly CaromArtAsset _art;
        private readonly bool _isCalm;
        private int _stamps;
        private float _pop = 1f;
        private int _shown;

        public CushionView(SpritePen pen, PoolShapesAsset shapes, CaromArtAsset art, CaromSetup setup, bool isCalm)
        {
            _setup = setup;
            _art = art;
            _isCalm = isCalm;
            _rail = pen.Add("FrontRail", shapes.Square, ViewOrder.ArcRim, PoolPalette.Lamp);
            _marks = pen.AddMany("FrontMark", shapes.MarkOf(CaromPlay.Me), ViewOrder.ArcRim, PoolPalette.Lamp, Marks);
            for (int i = 0; i < Most; i++)
            {
                _digits[i] = pen.Add("Cushion" + i, art.Digit(0), ViewOrder.Digit, Color.white);
                SpritePen.Show(_digits[i], false);
            }

            SpritePen.Show(_rail, false);
        }

        /// <summary>지금 서 있는 번호의 수와 그 자리 (시험이 본다).</summary>
        public int ShownCount => _shown;
        public Vector2 PlaceOf(int index) => _places[index];

        /// <summary>둘로 세는 난간이 켜져 있나.</summary>
        public bool IsFrontLit => _rail.gameObject.activeSelf;

        /// <summary>새 샷이다. 앞의 도장은 지운다.</summary>
        public void Begin()
        {
            _stamps = 0;
        }

        /// <summary>친 공이 닿은 자리에 지금까지의 수를 찍는다.</summary>
        public void Stamp(Vector2 place, int cushions)
        {
            if (_stamps >= Most || cushions > Most) return;
            Set(_stamps++, place, cushions);
            _pop = 0f;
        }

        public void Draw(CaromPlay play, float pulse, float seconds)
        {
            if (_setup.Game != CaromGame.Three) return;
            bool isRolling = play.Stage == CaromStage.Roll || play.Stage == CaromStage.Hush;
            DrawFront(play, isRolling || (play.HasLine && !play.IsHopping), pulse);
            _pop = Mathf.Min(1f, _pop + seconds / PopSeconds);
            _shown = isRolling ? _stamps : play.HasLine ? Number(play.Preview) : 0;
            for (int i = 0; i < Most; i++)
            {
                bool isShown = i < _shown;
                SpritePen.Show(_digits[i], isShown);
                if (!isShown) continue;
                bool isFresh = isRolling && i == _shown - 1 && !_isCalm;
                SpritePen.Put(_digits[i], _places[i], DigitSize * (isFresh ? 1f + PopMore * (1f - _pop) : 1f));
            }
        }

        private int Number(CaromPreview preview)
        {
            int count = 0;
            for (int i = 0; i < preview.CushionCount && count < Most; i++)
            {
                ref readonly CaromEvent cushion = ref preview.CushionAt(i);

                // 둘째 공에 닿은 뒤의 쿠션은 세지 않는다
                if (cushion.Worth == 0 || cushion.Cushions > Most) continue;
                Set(count++, new Vector2((float)cushion.X, (float)cushion.Y), cushion.Cushions);
            }

            return count;
        }

        // 목표에 닿은 수는 등불의 색이다: 이제 둘째 공이면 된다
        private void Set(int index, Vector2 place, int cushions)
        {
            SpriteRenderer digit = _digits[index];
            Sprite sprite = _art.Digit(cushions - 1);
            if (digit.sprite != sprite) digit.sprite = sprite;
            digit.color = cushions >= _setup.Cushions ? PoolPalette.Lamp : Color.white;
            _places[index] = Outward(place);
        }

        // 공의 한가운데에서 가까운 난간 쪽으로, 천의 끝을 조금 넘긴 데
        private Vector2 Outward(Vector2 place)
        {
            var width = (float)_setup.Table.Width;
            var length = (float)_setup.Table.Length;
            float left = place.x;
            float right = width - place.x;
            float low = place.y;
            float high = length - place.y;
            float least = Mathf.Min(Mathf.Min(left, right), Mathf.Min(low, high));
            if (least == left) return new Vector2(-Outside, place.y);
            if (least == right) return new Vector2(width + Outside, place.y);
            return least == low ? new Vector2(place.x, -Outside) : new Vector2(place.x, length + Outside);
        }

        private void DrawFront(CaromPlay play, bool isShown, float pulse)
        {
            int seat = play.SeatOf(play.Turn);
            isShown &= seat != CaromMatch.NoSeat;
            SpritePen.Show(_rail, isShown);
            for (int i = 0; i < Marks; i++) SpritePen.Show(_marks[i], isShown);
            if (!isShown) return;
            CaromTable table = _setup.Table;
            var place = new Vector2((float)table.SeatX(seat), (float)table.SeatY(seat));
            bool isSide = table.IsOnSide(seat);
            Vector2 along = isSide ? Vector2.up : Vector2.right;
            Vector2 outward = isSide ? (place.x > 0f ? Vector2.right : Vector2.left) : place.y > 0f ? Vector2.up : Vector2.down;
            Vector2 reach = along * (float)_setup.Tuning.FrontReach;
            SpritePen.Stretch(_rail, place + outward * RailOutside - reach, place + outward * RailOutside + reach, RailWidth);
            SpritePen.Fade(_rail, RailAlpha + (_isCalm ? 0f : RailSwell * pulse));
            for (int i = 0; i < Marks; i++) SpritePen.Put(_marks[i], place - outward * MarkInside + along * (i == 0 ? -MarkApart : MarkApart), MarkSize);
        }
    }
}
