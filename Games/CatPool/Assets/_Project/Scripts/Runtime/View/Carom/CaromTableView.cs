using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;

namespace CatGames.CatPool.View
{
    /// <summary>고른 천의 구멍 없는 당구대와, 앉을 수 있는 빈 자리마다 놓이는 방석. 누를 수 있는 데에는 고르는 편의 발자국이 숨 쉰다. 사구에서는 놓친 뒤에, 삼구에서는 겨누는 동안 내내다.</summary>
    internal sealed class CaromTableView
    {
        private const float PrintSize = 0.07f;
        private const float PillowAlpha = 0.8f;

        private readonly RailSpot _spot;
        private readonly SpriteRenderer[] _pillows;
        private readonly SpriteRenderer[] _prints;
        private int _holder = CaromPlay.Me;

        public CaromTableView(SpritePen pen, PoolShapesAsset shapes, CaromArtAsset art, ClothChoice cloth, TablePlan plan, RailSpot spot)
        {
            _spot = spot;
            pen.Add("CaromTable", art.Table(cloth), ViewOrder.Table, Color.white);
            _pillows = pen.AddMany("SeatPillow", art.Pillow, ViewOrder.SeatHint, new Color(1f, 1f, 1f, PillowAlpha), plan.SeatCount);
            _prints = pen.AddMany("SeatPrint", shapes.PawPrint, ViewOrder.SeatFace, PoolPalette.Of(_holder), plan.SeatCount);
            Place();
        }

        /// <summary>방석을 지금 크기로 제자리에 놓는다.</summary>
        public void Place()
        {
            for (int seat = 0; seat < _pillows.Length; seat++)
            {
                Vector2 pillow = _spot.Pillow(seat);
                SpritePen.Put(_pillows[seat], pillow, _spot.Scale);
                SpritePen.Put(_prints[seat], pillow, PrintSize * _spot.Scale);
            }
        }

        public void Draw(CaromPlay play, float pulse)
        {
            const float Swell = 0.18f;
            if (_holder != play.Holder)
            {
                _holder = play.Holder;
                foreach (SpriteRenderer print in _prints) print.color = PoolPalette.Of(_holder);
            }

            for (int seat = 0; seat < _pillows.Length; seat++)
            {
                bool isChoice = play.CanMoveTo(seat) || (play.Stage == CaromStage.Seat && seat != play.SeatOf(play.Holder) && play.Match.CanSit(seat));
                SpritePen.Show(_pillows[seat], isChoice);
                SpritePen.Show(_prints[seat], isChoice);
                if (isChoice) _prints[seat].transform.localScale = Vector3.one * (PrintSize * _spot.Scale * (1f + Swell * pulse));
            }
        }
    }
}
