using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 서 있는 것들의 앞뒤를 실제 씬에서 그려 픽셀로 본다 (M10f 고침 6): 작물과 고양이, 대상 꺾쇠와 작물·게시판 뒤의 집.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 있으면 본 자리를 PNG 로 남긴다.
    /// </summary>
    public sealed class DepthOrderTests : SceneTestBase
    {
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string VillageId = PlayModeTestHelpers.VillageRegionId;
        private const string CropsLayerName = "FarmCrops";
        private const string FilePrefix = "m10f-fix6-depth-";
        private const int FullLevel = 2;
        private const int GrownDays = 5;
        private const int NoonMinute = 720;

        // 1 px = 0.01 칸.
        private const int RigSize = 400;
        private const float RigHalf = 2f;

        // 칸의 아랫변에서 이만큼 위의 가운데는 어느 작물이든 그림이 있고, 칸 안에 선 고양이의 몸도 있다.
        private const float SharedY = 0.58f;

        // 선 고양이의 두 눈: 발에서 이만큼 위, 가운데에서 이만큼 옆 (칸, 그림에서 쟀다).
        private const float EyeLow = 0.34f;
        private const float EyeMiddle = 0.387f;
        private const float EyeHigh = 0.43f;
        private const float EyeSide = 0.095f;

        // 색 채널의 차이가 이보다 작으면 같은 그림이다 (선형 보간).
        private const int SameColor = 12;

        // 작물 칸에 앉은 동반이 적어도 이만큼은 보인다.
        private const float SeenPart = 0.35f;

        private readonly RectInt _field = new RectInt(5, 9, 10, 4);
        private readonly Vector2Int _inside = new Vector2Int(9, 10);

        private RenderRig _rig;

        [SetUp]
        public void SetUpRig()
        {
            RenderRig.Require();
        }

        [TearDown]
        public void TearDownRig()
        {
            _rig?.Dispose();
            _rig = null;
        }

        [UnityTest]
        public IEnumerator Crop_CatInItsCell_StandsBehindIt_AndInFrontOnceBelowItsLine(
            [Values("Catnip", "Carrot", "Pumpkin", "Tomato", "Radish", "Cabbage")] string cropId)
        {
            yield return LoadField(cropId);
            Vector3 cell = Corner(_inside);
            var shared = new Vector2(cell.x + 0.5f, cell.y + SharedY);

            // 칸의 가운데에 선 고양이는 작물의 뒤다. 줄보다 아래로 내려오면 앞이다.
            yield return Stand(cell, 0.5f, 0.5f);
            Assert.IsTrue(IsCropOnTop(shared), "칸에 선 고양이가 작물 위에 올라앉아 보인다");
            Capture(cropId + "-center");
            yield return Stand(cell, 0.5f, 0.3f);
            Assert.IsFalse(IsCropOnTop(shared), "작물보다 앞에 선 고양이를 작물이 가린다");
            Capture(cropId + "-below");

            // 윗줄에 선 고양이는 아랫줄의 작물에 닿지 않고, 아랫줄에 선 고양이는 윗줄 작물의 앞이다.
            yield return Stand(cell, 0.5f, -0.1f);
            Assert.IsFalse(IsCropOnTop(new Vector2(shared.x, cell.y + 0.3f)), "아랫줄의 고양이를 윗줄의 작물이 가린다");
        }

        [UnityTest]
        public IEnumerator Crop_CatAnywhereInTheField_NeverCoversTheEyes(
            [Values("Catnip", "Carrot", "Pumpkin", "Tomato", "Radish", "Cabbage")] string cropId)
        {
            yield return LoadField(cropId);
            TilemapRenderer crops = CropsRenderer();
            Vector3 cell = Corner(_inside);
            var failures = new List<string>();
            for (float y = 0f; y < 1f; y += 0.05f)
            {
                for (float x = 0.2f; x < 1f; x += 0.15f)
                {
                    yield return Stand(cell, x, y);
                    crops.enabled = false;
                    Color32[] bare = _rig.Render();
                    crops.enabled = true;
                    Color32[] drawn = _rig.Render();
                    foreach (Vector2 eye in EyePoints())
                    {
                        if (!IsSame(_rig.At(bare, eye), _rig.At(drawn, eye)))
                        {
                            failures.Add(x.ToString("0.00") + ", " + y.ToString("0.00"));
                            break;
                        }
                    }
                }
            }

            Assert.IsEmpty(failures, "작물이 고양이의 눈을 가린 자리 (칸 안의 비율): " + string.Join(" / ", failures));
        }

        [UnityTest]
        public IEnumerator Crop_ResidentInItsCell_StandsBehindIt()
        {
            yield return LoadField("Pumpkin");
            Vector3 cell = Corner(_inside);
            Resident resident = ResidentOf("Mochi");
            resident.gameObject.SetActive(true);
            resident.transform.position = cell + new Vector3(0.5f, 0.5f, 0f);
            Player.transform.position = cell + new Vector3(-3f, 0.5f, 0f);
            yield return null;
            Aim(cell);
            SpriteRenderer body = resident.GetComponentInChildren<SpriteRenderer>(true);
            Assert.IsTrue(IsOnTop(new Vector2(cell.x + 0.5f, cell.y + SharedY), body), "작물 칸에 선 주민이 작물 위에 올라앉아 보인다");
        }

        [UnityTest]
        public IEnumerator Crop_CompanionInItsCell_StillShows([Values("Sparrow", "Squirrel", "Otter")] string petId)
        {
            // 동반은 고양이보다 훨씬 작다. 다 자란 작물의 칸에 앉아도 어디 있는지는 보여야 한다.
            string pets = PlayModeTestHelpers.PetsJson(petId, PlayModeTestHelpers.FriendJson(petId, 6, 2));
            string farm = PlayModeTestHelpers.FarmLevelJson(FullLevel, 0, FieldPlots("Pumpkin"));
            yield return LoadPets(true, FarmId, _inside, 3, PlayModeTestHelpers.StarterBagJson(), pets, "farm", farm);
            _rig = new RenderRig(RigSize, RigSize, RigHalf, Vector2.zero, Color.black);
            yield return null;
            Assert.IsTrue(Pets.TryGetCell(petId, out Vector2Int cell), "전제: 동반이 놓였다");
            Assert.IsTrue(_field.Contains(cell), "전제: 동반이 밭에 앉았다 " + cell);
            Assert.IsTrue(Pets.TryGetPictureAt(cell, out SpriteRenderer picture, out Transform frame));
            _rig.MoveTo((Vector2)frame.position + new Vector2(0f, 0.3f));
            Capture("pet-" + petId);

            TilemapRenderer crops = CropsRenderer();
            int seen = CountPixels(picture);
            crops.enabled = false;
            int whole = CountPixels(picture);
            crops.enabled = true;
            TestContext.WriteLine(petId + " " + seen + " / " + whole);
            Assert.Greater(seen, whole * SeenPart, petId + " 이 작물에 거의 다 가렸다: " + seen + " / " + whole);
        }

        // 그 그림이 보이는 픽셀의 수.
        private int CountPixels(SpriteRenderer picture)
        {
            Color32[] with = _rig.Render();
            picture.enabled = false;
            Color32[] without = _rig.Render();
            picture.enabled = true;
            int count = 0;
            for (int i = 0; i < with.Length; i++)
            {
                count += IsSame(with[i], without[i]) ? 0 : 1;
            }

            return count;
        }

        [UnityTest]
        public IEnumerator Mark_InAFullField_ShowsFourCorners_AndNotOverTheFace(
            [Values("Pumpkin", "Tomato", "Cabbage")] string cropId)
        {
            yield return LoadField(cropId);
            var failures = new List<string>();
            foreach (Vector2Int facing in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                foreach (float step in new[] { 0.05f, 0.5f, 0.95f })
                {
                    StandFacing(_inside, facing);
                    Player.transform.position = Corner(_inside) + (facing.x == 0 ? new Vector3(0.5f, step, 0f) : new Vector3(step, 0.5f, 0f));
                    yield return null;
                    yield return null;
                    CheckMark(cropId + " " + facing + " " + step, step == 0.5f, failures);
                }
            }

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [UnityTest]
        public IEnumerator Mark_AroundTheBoard_IsInFrontOfTheHouseBehindIt()
        {
            yield return LoadWild(true, VillageId, new Vector2Int(6, 16), SeededDay, NoonMinute, null);
            StandFacing(new Vector2Int(6, 16), Vector2Int.up);
            yield return null;
            yield return null;
            Assert.AreEqual(ActionKind.Open, Player.Offer.Kind, "전제: 게시판 앞이다");
            _rig = new RenderRig(RigSize, RigSize, RigHalf, Vector2.zero, Color.black);
            var failures = new List<string>();
            CheckMark("board", true, failures);
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        // ------------------------------------------------------------------ 도우미

        private IEnumerator LoadField(string cropId)
        {
            yield return LoadGameWithFarm(
                true, FarmId, _inside, PlayModeTestHelpers.FarmLevelJson(FullLevel, 0, FieldPlots(cropId)), PlayModeTestHelpers.StarterBagJson());
            Cycle.SetTime(SeededDay, NoonMinute);
            _rig = new RenderRig(RigSize, RigSize, RigHalf, Vector2.zero, Color.black);
            yield return null;
        }

        private string[] FieldPlots(string cropId)
        {
            var plots = new List<string>();
            for (int x = _field.xMin; x < _field.xMax; x++)
            {
                for (int y = _field.yMin; y < _field.yMax; y++)
                {
                    plots.Add(PlayModeTestHelpers.PlotJson(FarmId, x, y, cropId, GrownDays, 0));
                }
            }

            return plots.ToArray();
        }

        private IEnumerator Stand(Vector3 corner, float x, float y)
        {
            Player.transform.position = corner + new Vector3(x, y, 0f);
            yield return null;
            Aim(Player.transform.position);
        }

        private void Aim(Vector3 at)
        {
            _rig.MoveTo(new Vector2(at.x, at.y + 0.4f));
        }

        // 칸의 왼쪽 아래.
        private Vector3 Corner(Vector2Int cell)
        {
            return World.CurrentRegion.CellArea(cell).min;
        }

        private TilemapRenderer CropsRenderer()
        {
            foreach (TilemapRenderer layer in World.CurrentRegion.GetComponentsInChildren<TilemapRenderer>())
            {
                if (layer.name == CropsLayerName)
                {
                    return layer;
                }
            }

            Assert.Fail("작물 층이 없다");
            return null;
        }

        private bool IsCropOnTop(Vector2 point)
        {
            return IsOnTop(point, Player.GetComponentInChildren<SpriteRenderer>());
        }

        // body 를 껐을 때와 색이 같으면 그 자리에는 작물이 위에 있다. 작물을 껐을 때와는 달라야 한다 (둘 다 그 자리에 그림이 있다).
        private bool IsOnTop(Vector2 point, SpriteRenderer body)
        {
            Color32 both = _rig.At(_rig.Render(), point);
            body.enabled = false;
            Color32 cropOnly = _rig.At(_rig.Render(), point);
            body.enabled = true;
            TilemapRenderer crops = CropsRenderer();
            crops.enabled = false;
            Color32 bodyOnly = _rig.At(_rig.Render(), point);
            crops.enabled = true;
            Assert.IsFalse(IsSame(cropOnly, bodyOnly), "전제: 그 자리에 둘 다 있다 " + point);
            Assert.IsTrue(IsSame(both, cropOnly) || IsSame(both, bodyOnly), "둘 가운데 하나가 보인다 " + point + " " + both);
            return IsSame(both, cropOnly);
        }

        // 꺾쇠를 눈에 띄는 색으로 바꿔 그리고, 네 꺾인 점이 보이는지와 고양이의 눈을 덮지 않는지 본다.
        private void CheckMark(string label, bool isSaved, List<string> failures)
        {
            ActionTargetMark mark = Object.FindAnyObjectByType<ActionTargetMark>();
            if (!mark.IsVisible)
            {
                failures.Add(label + ": 꺾쇠가 없다");
                return;
            }

            Rect outline = mark.Outline;
            _rig.MoveTo((outline.center + (Vector2)Player.transform.position) * 0.5f);
            if (isSaved)
            {
                Capture("mark-" + label.Replace(' ', '_').Replace("(", string.Empty).Replace(")", string.Empty).Replace(",", string.Empty));
            }

            SpriteRenderer[] corners = mark.GetComponentsInChildren<SpriteRenderer>();
            Assert.AreEqual(4, corners.Length);

            // 고양이가 꺾쇠를 덮는 것은 맞다. 다른 것이 덮는지는 고양이를 끄고 본다.
            SpriteRenderer cat = Player.GetComponentInChildren<SpriteRenderer>();
            Color32[] plain = _rig.Render();
            cat.enabled = false;
            Color32[] plainWithoutCat = _rig.Render();
            foreach (SpriteRenderer corner in corners)
            {
                corner.color = Color.magenta;
            }

            Color32[] markedWithoutCat = _rig.Render();
            cat.enabled = true;
            Color32[] marked = _rig.Render();
            foreach (SpriteRenderer corner in corners)
            {
                corner.color = Color.white;
                Vector2 at = corner.transform.position;
                if (IsSame(_rig.At(plainWithoutCat, at), _rig.At(markedWithoutCat, at)))
                {
                    failures.Add(label + ": 꺾쇠의 " + corner.name + " 가 가려졌다");
                }
            }

            foreach (Vector2 eye in EyePoints())
            {
                if (!IsSame(_rig.At(plain, eye), _rig.At(marked, eye)))
                {
                    failures.Add(label + ": 꺾쇠가 고양이의 눈을 덮는다");
                }
            }
        }

        private IEnumerable<Vector2> EyePoints()
        {
            Vector2 feet = Player.transform.position;
            foreach (float y in new[] { EyeLow, EyeMiddle, EyeHigh })
            {
                yield return feet + new Vector2(-EyeSide, y);
                yield return feet + new Vector2(EyeSide, y);
            }
        }

        private static bool IsSame(Color32 a, Color32 b)
        {
            return Mathf.Abs(a.r - b.r) < SameColor && Mathf.Abs(a.g - b.g) < SameColor && Mathf.Abs(a.b - b.b) < SameColor;
        }

        private void Capture(string name)
        {
            string folder = System.Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                _rig.Save(Path.Combine(folder, FilePrefix + name + ".png"));
            }
        }
    }
}
