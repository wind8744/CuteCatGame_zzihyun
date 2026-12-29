using NUnit.Framework;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>
    /// 조작의 크기 (허브 §6.1): 폰에서는 그대로, 화면이 큰 기기에서는 스틱을 끝까지 미는 거리가 12 mm 를 넘지 않게 줄인다.
    /// 기기가 DPI 를 알려 주지 않거나 터무니없는 값을 줄 때의 짐작, 카드가 덮는 동안 조작의 그림을 감추는 단계, 결과 카드에서 소품을 돌려 고르는 차례.
    /// </summary>
    public sealed class ControlSizeTests
    {
        private const float Radius = 150f;
        private const float MaxMm = 12f;
        private const float MinScale = 0.5f;
        private const float CanvasWidth = 1080f;
        private const float CanvasHeight = 1920f;
        private const float MmPerInch = 25.4f;
        private const float Tolerance = 0.01f;

        [TestCase(640, 1136, 326f)]
        [TestCase(750, 1334, 326f)]
        [TestCase(1170, 2532, 460f)]
        [TestCase(1290, 2796, 460f)]
        public void Phone_KeepsItsSize(int width, int height, float dpi)
        {
            Assert.AreEqual(1f, Scale(width, height, dpi), "폰의 스틱은 이미 12 mm 안이다");
        }

        [TestCase(2048, 2732, 264f)]
        [TestCase(1668, 2388, 264f)]
        [TestCase(1488, 2266, 326f)]
        public void Tablet_StickTravelIsCappedInMillimetres(int width, int height, float dpi)
        {
            float scale = Scale(width, height, dpi);
            Assert.Less(scale, 1f);
            Assert.GreaterOrEqual(scale, MinScale);
            Assert.AreEqual(MaxMm, TravelMm(width, height, dpi) * scale, Tolerance, "줄인 뒤의 거리가 상한이다");
        }

        [Test]
        public void Tablet_BiggerThanTheFloorAllows_StopsAtTheFloor()
        {
            // 상한을 반으로 잡으면 12.9 인치에서 0.3 배가 나온다
            var pad = new Vector2(2048f, 2732f);
            Assert.AreEqual(MinScale, ControlSize.Scale(Radius, PixelsPerUnit(2048, 2732), pad, 264f, MaxMm * 0.5f, MinScale), "너무 작아져 그림을 못 알아보게 되지는 않는다");
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(96f)]
        [TestCase(5000f)]
        public void Dpi_UnknownOrAbsurd_GuessesFromTheShapeOfTheScreen(float dpi)
        {
            Assert.AreEqual(1f, Scale(1170, 2532, dpi), "폰의 화면비면 줄이지 않는다 (작아진 단추보다 큰 단추가 낫다)");
            Assert.AreEqual(Scale(2048, 2732, 264f), Scale(2048, 2732, dpi), Tolerance, "태블릿의 화면비면 흔한 태블릿의 값으로 본다");
        }

        [Test]
        public void Dpi_Trusted_OnlyWhenTheScreenWouldBeHandSized()
        {
            var pad = new Vector2(2048f, 2732f);
            Assert.AreEqual(264f, ControlSize.TrustedDpi(264f, pad));
            Assert.AreEqual(264f, ControlSize.TrustedDpi(96f, pad), "96 이면 대각선이 35 인치다: 믿지 않는다");
            Assert.AreEqual(0f, ControlSize.TrustedDpi(0f, new Vector2(1170f, 2532f)));
            Assert.AreEqual(0f, ControlSize.TrustedDpi(264f, Vector2.zero));
        }

        [Test]
        public void Scale_NothingToMeasure_IsOne()
        {
            Assert.AreEqual(1f, ControlSize.Scale(0f, 1f, new Vector2(2048f, 2732f), 264f, MaxMm, MinScale));
            Assert.AreEqual(1f, ControlSize.Scale(Radius, 0f, new Vector2(2048f, 2732f), 264f, MaxMm, MinScale));
        }

        [Test]
        public void Controls_AreShownOnlyWhileTheBoardIsInPlay()
        {
            foreach (MatchStage stage in new[] { MatchStage.Lineup, MatchStage.Swap, MatchStage.Result, MatchStage.Replay })
            {
                Assert.IsFalse(MatchControls.ShowsControls(stage), stage + ": 카드나 다시 보기가 덮는 동안에는 단추의 그림이 카드와 겹친다");
            }

            foreach (MatchStage stage in new[] { MatchStage.Sweep, MatchStage.Prep, MatchStage.Run, MatchStage.HalfEnd, MatchStage.MatchEnd })
            {
                Assert.IsTrue(MatchControls.ShowsControls(stage), stage.ToString());
            }
        }

        [Test]
        public void Controls_YieldToTheEmoteRow_OnlyAtTheEndOfAnOnlineMatch()
        {
            Assert.IsTrue(MatchControls.ShowsControls(new MatchFrame { Stage = MatchStage.MatchEnd }), "혼자 하는 경기의 끝은 그대로다");
            Assert.IsFalse(MatchControls.ShowsControls(new MatchFrame { Stage = MatchStage.MatchEnd, CanEmote = true }), "온라인의 끝에는 승패의 글 아래에 이모트 줄이 선다");
            Assert.IsTrue(MatchControls.ShowsControls(new MatchFrame { Stage = MatchStage.HalfEnd, CanEmote = true }), "전반 끝에는 곧 다시 쥔다");
            Assert.IsFalse(MatchControls.ShowsControls(new MatchFrame { Stage = MatchStage.Run, IsResting = true }), "쉬는 사람에게는 조작이 없다");
        }

        [Test]
        public void ResultItem_Next_SkipsLockedOnes_AndWrapsAround()
        {
            const int count = 5;
            int none = 0;
            Assert.AreEqual((ItemKind)2, ResultItem.NextOf((ItemKind)1, none, count));
            Assert.AreEqual((ItemKind)1, ResultItem.NextOf((ItemKind)count, none, count), "끝에서 처음으로 돈다");

            int locked = (1 << 2) | (1 << 3);
            Assert.AreEqual((ItemKind)4, ResultItem.NextOf((ItemKind)1, locked, count), "잠긴 것은 건너뛴다");

            int onlyFirst = (1 << 2) | (1 << 3) | (1 << 4) | (1 << 5);
            Assert.AreEqual((ItemKind)1, ResultItem.NextOf((ItemKind)1, onlyFirst, count), "바꿀 것이 없으면 그대로다 (단추가 숨는다)");
        }

        private static float Scale(int width, int height, float dpi)
        {
            return ControlSize.Scale(Radius, PixelsPerUnit(width, height), new Vector2(width, height), dpi, MaxMm, MinScale);
        }

        private static float TravelMm(int width, int height, float dpi)
        {
            return Radius * PixelsPerUnit(width, height) / dpi * MmPerInch;
        }

        // 캔버스는 기준 1080×1920 이 화면 안에 다 들어가게 선다 (Expand)
        private static float PixelsPerUnit(int width, int height)
        {
            return Mathf.Min(width / CanvasWidth, height / CanvasHeight);
        }
    }
}
