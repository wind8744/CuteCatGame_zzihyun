#if UNITY_EDITOR || UNITY_STANDALONE
using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using TMPro;

namespace CatGames.CatPool.Proto
{
    /// <summary>옆 당구대의 창구의 그림에만 겹쳐 적는 이름: 빨간 공은 A 와 B, 저쪽 공은 C, 자리는 네모 표에 1–6. 화면의 숫자(먼저 맞힐 차례, 쿠션)와 헷갈리지 않게 공은 글자다.</summary>
    internal sealed class CaromTags
    {
        private const float BallPlate = 0.05f;
        private const float SeatPlate = 0.058f;
        private const float BallAside = 0.068f;
        private const float SeatAlong = 0.155f;
        private const float SeatOutside = 0.03f;

        private readonly GameObject _root;
        private readonly SpriteRenderer[] _balls;

        public CaromTags(PoolShapesAsset shapes, CaromSetup setup, TMP_FontAsset font)
        {
            var pen = new SpritePen(null, shapes.Material, nameof(CaromTags));
            _root = pen.Root.gameObject;
            CaromTable table = setup.Table;
            for (int seat = 0; seat < table.SeatCount; seat++)
            {
                SpriteRenderer plate = TalkNumbers.AddPlate(pen, font, shapes.Square, (seat + 1).ToString(), new Color32(0x26, 0x20, 0x24, 0xFF), Color.white);
                var place = new Vector2((float)table.SeatX(seat), (float)table.SeatY(seat));
                place += table.IsOnSide(seat) ? new Vector2(place.x > 0f ? SeatOutside : -SeatOutside, SeatAlong) : new Vector2(SeatAlong, place.y > 0f ? SeatOutside : -SeatOutside);
                SpritePen.Put(plate, place, SeatPlate);
            }

            _balls = new SpriteRenderer[setup.BallCount];
            for (int i = 1; i < _balls.Length; i++) _balls[i] = TalkNumbers.AddPlate(pen, font, shapes.Disc, NameOf(i), Color.white, Color.black);
        }

        /// <summary>그 이름의 공. 없으면 None 이다.</summary>
        public static int BallOf(CaromSetup setup, string name)
        {
            for (int i = 1; i < setup.BallCount; i++) if (NameOf(i) == name) return i;
            return CaromBalls.None;
        }

        public void Draw(CaromPlay play)
        {
            for (int i = 1; i < _balls.Length; i++)
            {
                play.BallAt(i, out double x, out double y);
                SpritePen.Put(_balls[i], new Vector2((float)x - BallAside, (float)y - BallAside), BallPlate);
            }
        }

        public void Release()
        {
            Object.Destroy(_root);
        }

        private static string NameOf(int ball) => ball < CaromBalls.FirstRed ? "C" : ((char)('A' + ball - CaromBalls.FirstRed)).ToString();
    }
}
#endif
