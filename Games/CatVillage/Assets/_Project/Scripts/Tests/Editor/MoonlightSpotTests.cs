using UnityEngine;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 정산 때의 밤의 달빛 자리 (M10h S8c, MoonlightSpot): 침대의 화면 자리와 한 칸의 크기에서 셰이더가 쓰는 값이 나온다.
    /// 화면비와 집의 크기 (카메라가 방을 어디에 두는가) 가 달라도 달빛은 침대 칸에 있고, 거리는 화면의 비율이 아니라 칸으로 잰다.
    /// </summary>
    public sealed class MoonlightSpotTests
    {
        // 게임 카메라의 반 높이 (칸) 와 시험하는 화면비 셋 (19.5:9, 16:9, 4:3).
        private const float HalfHeight = 3.75f;
        private const float Tolerance = 0.0001f;

        private static readonly float[] s_aspects = { 2532f / 1170f, 1334f / 750f, 2048f / 1536f };
        private static readonly Rect s_wholeScreen = new Rect(0f, 0f, 1f, 1f);

        [Test]
        public void TryCompute_WholeScreen_PutsMoonlightOnBedAtEveryAspect([ValueSource(nameof(s_aspects))] float aspect)
        {
            // 방이 화면보다 작으면 카메라가 방을 한쪽으로 붙이고, 넓힌 집은 화면보다 넓어 고양이를 따라간다: 침대는 화면의 어디에나 온다.
            foreach (Vector2 bed in new[] { new Vector2(0.11f, 0.71f), new Vector2(0.5f, 0.5f), new Vector2(0.86f, 0.31f) })
            {
                Assert.IsTrue(MoonlightSpot.TryCompute(bed, CellAt(aspect), s_wholeScreen, out Vector4 moon));
                Assert.AreEqual(bed.x, moon.x, Tolerance, "달빛의 가로 자리");
                Assert.AreEqual(bed.y, moon.y, Tolerance, "달빛의 세로 자리");
                Assert.AreEqual(HalfHeight * 2f * aspect, moon.z, Tolerance, "화면의 가로 (칸)");
                Assert.AreEqual(HalfHeight * 2f, moon.w, Tolerance, "화면의 세로 (칸)");
            }
        }

        [Test]
        public void TryCompute_AnyAspect_MeasuresDistanceInCellsBothWays([ValueSource(nameof(s_aspects))] float aspect)
        {
            // 침대에서 옆으로 2.9 칸, 위로 2.9 칸, 대각으로 2.9 칸인 화면의 점이 모두 2.9 칸으로 재진다 (달빛이 타원이 되지 않는다).
            var bed = new Vector2(0.2f, 0.6f);
            Vector2 cell = CellAt(aspect);
            Assert.IsTrue(MoonlightSpot.TryCompute(bed, cell, s_wholeScreen, out Vector4 moon));
            const float cells = 2.9f;
            float diagonal = cells / Mathf.Sqrt(2f);
            Assert.AreEqual(cells, CellsFromBed(moon, bed + new Vector2(cell.x * cells, 0f)), Tolerance, "옆");
            Assert.AreEqual(cells, CellsFromBed(moon, bed - new Vector2(0f, cell.y * cells)), Tolerance, "아래");
            Assert.AreEqual(cells, CellsFromBed(moon, bed + new Vector2(cell.x * diagonal, -cell.y * diagonal)), Tolerance, "대각");
            Assert.AreEqual(0f, CellsFromBed(moon, bed), Tolerance, "침대 칸의 가운데");
        }

        [Test]
        public void TryCompute_BedOffScreen_KeepsMoonlightOutsideTheFrame()
        {
            // 침대가 화면 밖이면 달빛의 가운데도 사각형 밖이다: 화면에는 번진 끝자락만 오거나 아무것도 오지 않는다.
            Vector2 cell = CellAt(s_aspects[2]);
            Assert.IsTrue(MoonlightSpot.TryCompute(new Vector2(-0.4f, 0.5f), cell, s_wholeScreen, out Vector4 moon));
            Assert.Less(moon.x, 0f);
            Assert.Greater(CellsFromBed(moon, new Vector2(0f, 0.5f)), 2.9f, "화면의 왼쪽 끝이 달빛 안이다");
        }

        [Test]
        public void TryCompute_FrameSmallerThanScreen_MeasuresInsideTheFrame()
        {
            // 밤의 사각형이 화면의 오른쪽 반일 때. 사각형 안의 비율로 옮겨도 같은 화면의 점은 같은 칸 수다.
            Vector2 cell = CellAt(s_aspects[1]);
            var bed = new Vector2(0.75f, 0.5f);
            var frame = new Rect(0.5f, 0f, 0.5f, 1f);
            Assert.IsTrue(MoonlightSpot.TryCompute(bed, cell, frame, out Vector4 moon));
            Assert.AreEqual(0.5f, moon.x, Tolerance, "사각형의 가운데");
            Assert.AreEqual(0.5f, moon.y, Tolerance);

            // 화면의 (0.75 + 한 칸, 0.5) 는 사각형 안에서 (0.5 + 한 칸 / 0.5, 0.5) 다.
            Assert.AreEqual(1f, CellsFromBed(moon, new Vector2(0.5f + cell.x / frame.width, 0.5f)), Tolerance);
        }

        [Test]
        public void TryCompute_NoArea_ReturnsFalse()
        {
            var bed = new Vector2(0.5f, 0.5f);
            Vector2 cell = CellAt(s_aspects[0]);
            Assert.IsFalse(MoonlightSpot.TryCompute(bed, new Vector2(0f, cell.y), s_wholeScreen, out _), "칸의 가로가 0");
            Assert.IsFalse(MoonlightSpot.TryCompute(bed, new Vector2(cell.x, 0f), s_wholeScreen, out _), "칸의 세로가 0");
            Assert.IsFalse(MoonlightSpot.TryCompute(bed, cell, new Rect(0f, 0f, 0f, 1f), out _), "사각형의 가로가 0");
            Assert.IsFalse(MoonlightSpot.TryCompute(bed, cell, new Rect(0f, 0f, 1f, 0f), out _), "사각형의 세로가 0");
        }

        // 그 화면비에서 한 칸이 뷰포트에서 차지하는 가로·세로.
        private static Vector2 CellAt(float aspect)
        {
            return new Vector2(1f / (HalfHeight * 2f * aspect), 1f / (HalfHeight * 2f));
        }

        // 셰이더의 셈: 사각형 안의 점 (0–1) 이 침대에서 몇 칸인가.
        private static float CellsFromBed(Vector4 moon, Vector2 point)
        {
            return new Vector2((point.x - moon.x) * moon.z, (point.y - moon.y) * moon.w).magnitude;
        }
    }
}
