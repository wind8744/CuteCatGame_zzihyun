using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.View;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>보이는 골목과 부딪치는 골목이 같은가: 벽이 있는 곳에 벽이 보이고, 지나갈 수 있는 틈을 그림이 막지 않는다 (M1 S3).</summary>
    [TestFixture("AlleyA")]
    [TestFixture("AlleyB")]
    [TestFixture("RooftopA")]
    [TestFixture("RooftopB")]
    [TestFixture("MarketA")]
    [TestFixture("MarketB")]
    [TestFixture("LivingA")]
    [TestFixture("LivingB")]
    public sealed class CourseViewTests
    {
        // 좁은 벽 조각과 기둥이 실제 벽보다 넓게 그려지는 것의 한도. 고양이의 반지름(0.45)보다 작다.
        private const float EdgeSlack = 0.15f;

        // 폰보다 긴 화면(9:21)에서 카메라가 보는 높이
        private const float TallestView = 8f * 21f / 9f;

        private readonly string _courseName;
        private GameObject _root;
        private World _world;
        private MapAsset _map;
        private FeelSettingsAsset _feel;

        public CourseViewTests(string courseName)
        {
            _courseName = courseName;
        }

        [SetUp]
        public void SetUp()
        {
            SimConfig config = MakjaDataBuilder.LoadFromAssets();
            _world = new World(config.Tuning, config.FindCourse(_courseName), config.Items, config.Hazards);
            _map = AssetDatabase.LoadAssetAtPath<MapAsset>(MakjaPaths.Map(_world.Course.Map.ToString()));
            _feel = AssetDatabase.LoadAssetAtPath<FeelSettingsAsset>(MakjaPaths.FeelSettings);
            _root = new GameObject("CourseViewTests");
            new CourseView(_root.transform, _world, _map, AssetDatabase.LoadAssetAtPath<MatchArtAsset>(MakjaPaths.MatchArt)).Render(_world);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void Walls_EverySegment_IsCoveredByAWallOrBoxPicture()
        {
            Assert.Greater(_world.SegmentCount, 0);

            // 옥상의 길목은 벽이 아니라 빈 곳이다
            string wallName = _world.Course.OpenChokes ? "GapVoid" : "ChokeWall";
            for (int i = 0; i < _world.SegmentCount; i++)
            {
                _world.GetSegment(i, out float x0, out float x1, out float y0, out float y1, out int box, out bool _);
                bool covered = false;
                foreach (SpriteRenderer picture in _root.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (picture.name != (box >= 0 ? "BoxPile" : wallName)) continue;
                    bool isHere = _world.Course.OpenChokes ? picture.bounds.min.y <= y0 && picture.bounds.max.y >= y1 : Mathf.Approximately(picture.transform.position.y, y0);
                    if (!isHere) continue;
                    Bounds bounds = picture.bounds;
                    covered |= bounds.min.x <= x0 + 0.01f && bounds.max.x >= x1 - 0.01f;
                }

                Assert.IsTrue(covered, "보이지 않는 벽이 있다: 조각 " + i + " x " + x0 + ".." + x1 + " y " + y0);
            }
        }

        [Test]
        public void Gaps_EveryOpening_IsNotHiddenByStandingPictures()
        {
            float half = _world.Course.ChokeThickness * 0.5f;
            foreach (ChokeData choke in _world.Course.Chokes)
            {
                foreach (GapData gap in choke.Gaps)
                {
                    int marks = 0;
                    foreach (SpriteRenderer picture in _root.GetComponentsInChildren<SpriteRenderer>())
                    {
                        Vector3 position = picture.transform.position;
                        if (picture.name == (_world.Course.OpenChokes ? "Bridge" : "GapMark") && picture.enabled && Mathf.Approximately(position.x, gap.Center) && Mathf.Approximately(position.y, choke.Y)) marks++;

                        // 서 있는 것 가운데 밑동이 이 길목의 앞뒤에 있는 것만 틈을 막아 보인다
                        bool standing = picture.sortingOrder > DrawOrder.Ring;
                        if (!standing || Mathf.Abs(position.y - choke.Y) > half + 0.2f) continue;
                        Bounds bounds = picture.bounds;
                        bool outside = bounds.max.x <= gap.Left + EdgeSlack + 0.01f || bounds.min.x >= gap.Right - EdgeSlack - 0.01f;
                        Assert.IsTrue(outside, picture.sprite.name + " 이 틈을 가린다: 길목 y " + choke.Y + ", 틈 " + gap.Left + ".." + gap.Right + ", 그림 " + bounds.min.x + ".." + bounds.max.x);
                    }

                    Assert.AreEqual(1, marks, "틈의 바닥 빗금: 길목 y " + choke.Y);
                }
            }
        }

        [Test]
        public void OpenEdges_EveryPlaceACatFallsFrom_ShowsTheOpenSidePicture()
        {
            float half = _world.Course.Width * 0.5f;
            int shown = 0;
            foreach (SpriteRenderer picture in _root.GetComponentsInChildren<SpriteRenderer>())
            {
                if (picture.name != "SideLeft" && picture.name != "SideRight") continue;
                int side = picture.name == "SideLeft" ? -1 : 1;
                bool isOpen = _map.OpenSide != null && picture.sprite == _map.OpenSide;
                if (isOpen) shown++;
                Assert.AreEqual(isOpen, _world.IsVoid(side * (half + 0.1f), picture.bounds.min.y + EdgeSlack), "아래쪽 끝: " + picture.bounds);
                Assert.AreEqual(isOpen, _world.IsVoid(side * (half + 0.1f), picture.bounds.max.y - EdgeSlack), "위쪽 끝: " + picture.bounds);
            }

            Assert.AreEqual(_world.Course.Edges.Length, shown);
        }

        [Test]
        public void Decor_InTheAlley_StaysAgainstTheSideWallOrAChoke()
        {
            for (int i = 0; i < _map.PlacementCount; i++)
            {
                MapPlacement p = _map.GetPlacement(i);
                bool reachable = p.Position.y > 0f && p.Position.y < _world.Course.Length;
                if (p.Layer != PlacementLayer.Standing || !reachable) continue;
                bool atSide = Mathf.Abs(p.Position.x) >= _world.Course.Width * 0.5f;
                bool inWall = false;
                for (int s = 0; s < _world.SegmentCount; s++)
                {
                    _world.GetSegment(s, out float x0, out float x1, out float y0, out float _, out int box, out bool _);
                    inWall |= box < 0 && p.Position.x > x0 && p.Position.x < x1 && Mathf.Abs(p.Position.y - y0) < 0.2f;
                }

                Assert.IsTrue(atSide || inWall, p.Sprite.name + " 이 지나갈 수 있는 바닥에 서 있다: " + p.Position);
            }
        }

        [Test]
        public void Ground_LowestAndHighestCamera_IsAlwaysCovered()
        {
            float low = float.MaxValue;
            float high = float.MinValue;
            foreach (SpriteRenderer picture in _root.GetComponentsInChildren<SpriteRenderer>())
            {
                if (picture.name != "Ground" && picture.name != "SideLeft") continue;
                low = Mathf.Min(low, picture.bounds.min.y);
                high = Mathf.Max(high, picture.bounds.max.y);
            }

            // 막는 턴의 카메라가 가장 낮다: 깃발 고양이 쪽으로 치우쳐도 내 고양이는 화면의 위아래 여백(CameraOwnerMargin) 안쪽에 있다
            float lowest = -TallestView * (1f - _feel.CameraOwnerMargin) - _feel.ShakeMaxOffset;
            Assert.LessOrEqual(low, lowest, "화면 아래에 빈 곳이 보인다");
            Assert.GreaterOrEqual(high, _world.Course.Length + _feel.CameraEndMargin + _feel.ShakeMaxOffset, "화면 위에 빈 곳이 보인다");
        }

        [Test]
        public void DrawOrder_LowerOnScreen_IsInFrontAndKindsDoNotOverlap()
        {
            Assert.Greater(DrawOrder.Depth(10f), DrawOrder.Depth(10.1f) + DrawOrder.Front, "아래에 선 것이 앞이다");
            Assert.Greater(DrawOrder.Depth(90f), DrawOrder.Ring, "서 있는 것은 언제나 바닥의 것보다 앞이다");
            Assert.Less(DrawOrder.Depth(-18f) + DrawOrder.Front, DrawOrder.Star, "별과 표시는 언제나 서 있는 것보다 앞이다");
            Assert.Less(DrawOrder.Badge, 0, "판은 HUD 캔버스(0)보다 뒤다");
        }
    }
}
