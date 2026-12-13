using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    public sealed class TapPickerTests
    {
        // 서 있는 것(고양이, 키 큰 그림 층)의 정렬 순서와 그보다 앞의 표시 (PaintedArtRules 와 같은 값).
        private const int StandingOrder = 9;
        private const int MarkOrder = 11;
        private const int DefaultLayer = 0;
        private const int FrontLayer = 1;

        // 좌판: 발 y 0.5, 그림은 그 위로 1.5 유닛. 뒤 칸(y 1)의 주민: 발 y 1.5.
        private const float ShopFeet = 0.5f;
        private const float BehindFeet = 1.5f;
        private const float FrontFeet = -0.5f;

        private static readonly Rect s_shopArea = Rect.MinMaxRect(-0.15f, 0.5f, 1.15f, 2f);
        private static readonly Vector2 s_awning = new Vector2(0.5f, 1.8f);

        [Test]
        public void IsHit_OnTappedCellWithoutPicture_Hits()
        {
            Assert.IsTrue(TapPicker.IsHit(TapPicture.Flat(ShopFeet), true, s_awning));
        }

        [Test]
        public void IsHit_PictureCoversPointOnOtherCell_Hits()
        {
            var shop = new TapPicture(s_shopArea, DefaultLayer, StandingOrder, ShopFeet);
            Assert.IsTrue(TapPicker.IsHit(shop, false, s_awning));
        }

        [Test]
        public void IsHit_PictureMissesPointOnOtherCell_Misses()
        {
            var shop = new TapPicture(s_shopArea, DefaultLayer, StandingOrder, ShopFeet);
            Assert.IsFalse(TapPicker.IsHit(shop, false, new Vector2(s_shopArea.xMax + 1f, s_awning.y)));
            Assert.IsFalse(TapPicker.IsHit(TapPicture.Flat(ShopFeet), false, s_awning), "그림이 없는 대상은 자기 칸 밖의 점을 덮지 않는다");
        }

        [Test]
        public void IsAhead_LowerFeetSameOrder_IsAhead()
        {
            var shop = new TapPicture(s_shopArea, DefaultLayer, StandingOrder, ShopFeet);
            var behind = new TapPicture(s_shopArea, DefaultLayer, StandingOrder, BehindFeet);
            var front = new TapPicture(s_shopArea, DefaultLayer, StandingOrder, FrontFeet);

            // 좌판의 차양이 뒤 칸의 주민을 가린다: 탭한 칸은 주민의 칸이어도 좌판이 앞이다.
            Assert.IsTrue(TapPicker.IsAhead(shop, false, behind, true));
            Assert.IsFalse(TapPicker.IsAhead(behind, true, shop, false));

            // 앞 칸의 주민 머리는 좌판의 칸 위에 그려진다.
            Assert.IsTrue(TapPicker.IsAhead(front, false, shop, true));
        }

        [Test]
        public void IsAhead_HigherOrderOrLayer_WinsOverFeet()
        {
            var mark = new TapPicture(s_shopArea, DefaultLayer, MarkOrder, BehindFeet);
            var shop = new TapPicture(s_shopArea, DefaultLayer, StandingOrder, ShopFeet);
            var frontLayer = new TapPicture(s_shopArea, FrontLayer, StandingOrder, BehindFeet);

            Assert.IsTrue(TapPicker.IsAhead(mark, false, shop, true), "정렬 순서가 큰 것이 발의 y 보다 먼저다");
            Assert.IsTrue(TapPicker.IsAhead(frontLayer, false, mark, false), "정렬 층이 정렬 순서보다 먼저다");
        }

        [Test]
        public void IsAhead_FlatTarget_IsBehindAnyPicture()
        {
            var shop = new TapPicture(s_shopArea, DefaultLayer, StandingOrder, BehindFeet);
            Assert.IsTrue(TapPicker.IsAhead(shop, false, TapPicture.Flat(FrontFeet), true));
            Assert.IsFalse(TapPicker.IsAhead(TapPicture.Flat(FrontFeet), true, shop, false));
        }

        [Test]
        public void IsAhead_ExactTie_TappedCellWins()
        {
            var a = new TapPicture(s_shopArea, DefaultLayer, StandingOrder, ShopFeet);
            var b = new TapPicture(s_shopArea, DefaultLayer, StandingOrder, ShopFeet);

            Assert.IsTrue(TapPicker.IsAhead(a, true, b, false), "같은 줄에서 옆 칸의 그림이 넘어온 곳은 탭한 칸의 것이 앞이다");
            Assert.IsFalse(TapPicker.IsAhead(a, false, b, true));
            Assert.IsFalse(TapPicker.IsAhead(a, false, b, false), "완전히 같으면 먼저 고른 것을 둔다");
        }
    }
}
