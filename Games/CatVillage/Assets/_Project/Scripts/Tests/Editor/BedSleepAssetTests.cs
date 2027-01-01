using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 침대의 자는 자리 (M10h S3, PaintedRegions.AddBedSleepSpot) 를 실제 프리팹과 그림으로 본다: 집과 넓힌 집의 침대에 꺼진 채 달려 있고,
    /// 묶음의 발이 침대 그림의 발보다 앞·침대 앞 칸에 선 것보다 뒤이며, 덮개가 침대 그림에 그대로 포개지고, 주인공의 자는 그림마다 침대의 폭 안에 들고 머리가 덮개 위로 남는다.
    /// 자리의 값이 그림을 만드는 쪽 (Art/Pipeline/make_home.py) 과 같은지도 견준다.
    /// 여기가 깨지면 에셋이 아니라 빌더나 그림을 고치고 Build Painted Art → Rebuild Placeholder World 를 다시 돌린다.
    /// </summary>
    public sealed class BedSleepAssetTests
    {
        private const string PrefabFolder = "Assets/_Project/Prefabs/Environment/";
        private const string BedSpritePath = PaintedRegions.VillageFolder + "/SPR_HomeBed_Default.png";
        private const string CoverSpritePath = PaintedRegions.VillageFolder + "/SPR_HomeBed_Cover.png";
        private const string TallLayerPath = "Grid/" + PaintedRegions.TallLayerName;
        private const string PipelineScript = "../../../Art/Pipeline/make_home.py";
        private const float CellCenter = 0.5f;
        private const float PositionTolerance = 0.0001f;
        private const byte SolidAlpha = 128;

        // 침대의 폭을 넘어도 되는 만큼 (px) 과, 덮개를 겹친 뒤에도 보여야 하는 자는 그림의 넓이 (침대 캔버스의 px²). make_home.py 의 check_sleep 과 같은 한도다.
        private const int WidthSlackPixels = 1;
        private const float HeadMinPixels = 600f;

        private static readonly string[] s_homePrefabs = { "P_Region_Home", "P_Region_HomeLarge" };

        // 침대의 칸 (PlaceholderRegions.CreateHomeSpec. 넓힌 집도 같다).
        private readonly Vector3Int _bedCell = new Vector3Int(1, 5, 0);

        [Test]
        public void Prefab_Bed_HasSleepSpotSavedOff([ValueSource(nameof(s_homePrefabs))] string prefabName)
        {
            BedSleepSpot spot = LoadSpot(prefabName, out _);

            Assert.AreEqual(PaintedRegions.BedSleepSpotName, spot.name);
            Assert.IsFalse(spot.gameObject.activeSelf, "자는 자리는 꺼진 채로 저장한다 (이어하기는 잠의 흐름이 아니다)");
            Assert.IsNotNull(spot.Cat, "자는 그림의 렌더러가 없다");
            Assert.IsNotNull(spot.Cover, "덮개의 렌더러가 없다");
            Assert.IsNull(spot.Cat.sprite, "자는 그림은 비워 둔다 (잠들 때 그 털의 그림을 넣는다)");
            Assert.IsFalse(spot.Cat.flipX);
            Assert.AreEqual(
                AssetDatabase.LoadAssetAtPath<Sprite>(CoverSpritePath), spot.Cover.sprite, "덮개의 그림이 SPR_HomeBed_Cover 가 아니다");
            Assert.IsNotNull(spot.Cover.sprite);
            Assert.AreEqual(
                new Vector3(PaintedCats.BodyScale, PaintedCats.BodyScale, 1f), spot.Cat.transform.localScale, "자는 그림의 배율이 플레이어와 다르다");
            Assert.AreEqual(Vector3.one, spot.Cover.transform.localScale);

            // 묶음은 고양이와 같은 순서에서 y 로 앞뒤를 가리고, 묶음 안에서는 덮개가 고양이 위다.
            var group = spot.GetComponent<SortingGroup>();
            Assert.AreEqual(PaintedArtRules.CharacterSortingOrder, group.sortingOrder);
            Assert.AreEqual(spot.Cat.sortingLayerID, spot.Cover.sortingLayerID);
            Assert.Greater(spot.Cover.sortingOrder, spot.Cat.sortingOrder, "덮개가 자는 그림 위에 그려지지 않는다");
            Assert.AreEqual(SpriteSortPoint.Pivot, spot.Cat.spriteSortPoint);

            // 내려앉기의 수치는 하루의 수치에서 읽는다.
            var serialized = new SerializedObject(spot);
            Assert.AreEqual(
                AssetDatabase.LoadAssetAtPath<DaySettings>(PlaceholderWorldBuilder.DaySettingsAssetPath),
                serialized.FindProperty("_settings").objectReferenceValue,
                "자는 자리가 하루의 수치를 가리키지 않는다");
        }

        [Test]
        public void Prefab_SleepSpot_SortsInFrontOfBedAndBehindFrontCell([ValueSource(nameof(s_homePrefabs))] string prefabName)
        {
            BedSleepSpot spot = LoadSpot(prefabName, out GameObject prefab);
            Vector3 bedFeet = BedFeet(prefab);
            var controls = AssetDatabase.LoadAssetAtPath<ControlSettings>(PlaceholderScenes.ControlSettingsAssetPath);
            Assert.IsNotNull(controls, "조작의 수치가 없다");

            // 앞뒤는 발의 y 로 가린다 (작을수록 앞). 침대 그림의 발은 칸의 아랫변이고, 앞 칸에 선 것의 발은 그 변에서 몸의 반지름만큼 아래까지만 올라온다.
            float spotY = spot.transform.position.y;
            Assert.Less(spotY, bedFeet.y, "자는 자리가 침대 그림보다 뒤에 그려진다");
            Assert.Greater(spotY, bedFeet.y - controls.BodyRadius, "침대 앞 칸에 바짝 선 고양이가 자는 자리 뒤로 간다");
            Assert.AreEqual(bedFeet.y - PaintedRegions.BedSleepSortGap, spotY, PositionTolerance);

            // 덮개는 침대 그림과 같은 캔버스·같은 발이라 발치 판이 그대로 포개진다.
            Assert.AreEqual(bedFeet.x, spot.Cover.transform.position.x, PositionTolerance, "덮개의 발 x 가 침대와 다르다");
            Assert.AreEqual(bedFeet.y, spot.Cover.transform.position.y, PositionTolerance, "덮개의 발 y 가 침대와 다르다");

            // 자는 그림의 자리는 덮개가 이불까지인지 발치 판만인지에 따라 정해 둔 값이다.
            Vector2 offset = PaintedRegions.BedSleepOffset();
            Assert.AreEqual(bedFeet.x + offset.x, spot.Cat.transform.position.x, PositionTolerance, "자는 그림의 x");
            Assert.AreEqual(bedFeet.y + offset.y, spot.Cat.transform.position.y, PositionTolerance, "자는 그림의 y");
        }

        [Test]
        public void SleepPicture_EachFur_FitsBedWidthAndHeadShowsAboveCover()
        {
            Color32[] bed = LoadPixels(BedSpritePath, out int bedWidth, out int bedHeight);
            Color32[] cover = LoadPixels(CoverSpritePath, out int coverWidth, out int coverHeight);
            Assert.AreEqual(bedWidth, coverWidth, "덮개와 침대의 캔버스가 다르다");
            Assert.AreEqual(bedHeight, coverHeight, "덮개와 침대의 캔버스가 다르다");

            // 침대와 덮개가 차지하는 열의 범위.
            int bedLeft = bedWidth;
            int bedRight = -1;
            for (int i = 0; i < bed.Length; i++)
            {
                if (bed[i].a >= SolidAlpha || cover[i].a >= SolidAlpha)
                {
                    bedLeft = Mathf.Min(bedLeft, i % bedWidth);
                    bedRight = Mathf.Max(bedRight, i % bedWidth);
                }
            }

            // 자는 그림의 발 (피벗) 이 침대 캔버스에서 놓이는 자리 (아래에서 센 px). 게임이 놓는 자리와 같은 식이다.
            Vector2 offset = PaintedRegions.BedSleepOffset();
            float feetX = bedWidth / 2f + offset.x * PaintedArtRules.PixelsPerUnit;
            float feetY = PaintedArtRules.FeetMarginPixels + offset.y * PaintedArtRules.PixelsPerUnit;
            foreach (string furId in PaintedCats.FurIds())
            {
                Color32[] cat = LoadPixels(PaintedCats.HeroSpritePath(furId, CatPose.Sleep), out int catWidth, out int catHeight);
                float left = float.MaxValue;
                float right = float.MinValue;
                float shown = 0f;
                for (int i = 0; i < cat.Length; i++)
                {
                    if (cat[i].a < SolidAlpha)
                    {
                        continue;
                    }

                    // 그림의 픽셀 가운데를 플레이어의 배율로 줄여 침대 캔버스에 놓는다.
                    float x = feetX + ((i % catWidth) + CellCenter - catWidth / 2f) * PaintedCats.BodyScale;
                    float y = feetY + ((i / catWidth) + CellCenter - PaintedArtRules.FeetMarginPixels) * PaintedCats.BodyScale;
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                    int column = Mathf.FloorToInt(x);
                    int row = Mathf.FloorToInt(y);
                    bool isCovered = column >= 0 && column < bedWidth && row >= 0 && row < bedHeight
                        && cover[row * bedWidth + column].a >= SolidAlpha;
                    if (!isCovered)
                    {
                        shown += PaintedCats.BodyScale * PaintedCats.BodyScale;
                    }
                }

                Assert.AreEqual(PaintedArtRules.CharacterCanvas, catHeight, furId + " 의 자는 그림의 캔버스");
                Assert.GreaterOrEqual(left, bedLeft - WidthSlackPixels, furId + ": 자는 그림이 침대의 왼쪽으로 나온다");
                Assert.LessOrEqual(right, bedRight + 1 + WidthSlackPixels, furId + ": 자는 그림이 침대의 오른쪽으로 나온다");
                Assert.GreaterOrEqual(shown, HeadMinPixels, furId + ": 덮개 위로 보이는 자는 그림이 너무 작다 (머리가 묻혔다)");
            }
        }

        [Test]
        public void SleepPixels_MatchThePipelineThatDrewTheCover()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, PipelineScript));
            Assert.IsTrue(File.Exists(path), "그림을 만드는 스크립트가 없다: " + PipelineScript);
            string script = File.ReadAllText(path);

            AssertPipelinePair(script, "SLEEP_TUCKED", PaintedRegions.BedSleepPixel(true));
            AssertPipelinePair(script, "SLEEP_ON_TOP", PaintedRegions.BedSleepPixel(false));
            Match scale = Regex.Match(script, @"^CAT_SCALE\s*=\s*([0-9.]+)", RegexOptions.Multiline);
            Assert.IsTrue(scale.Success, "make_home.py 에 CAT_SCALE 이 없다");
            Assert.AreEqual(
                PaintedCats.BodyScale, float.Parse(scale.Groups[1].Value, CultureInfo.InvariantCulture), PositionTolerance, "자는 그림을 놓은 배율이 게임과 다르다");
        }

        [Test]
        public void DaySettings_BedSettle_EndsWithinTheSleepFade()
        {
            var settings = AssetDatabase.LoadAssetAtPath<DaySettings>(PlaceholderWorldBuilder.DaySettingsAssetPath);
            Assert.IsNotNull(settings, "에셋이 없다: " + PlaceholderWorldBuilder.DaySettingsAssetPath);

            // 내려앉기는 어두워지는 것과 함께 돈다. 그보다 길면 검은 화면 뒤에서 끝난다 (잠의 길이는 그대로지만 보이지 않는다).
            Assert.Greater(settings.BedSettleSeconds, 0f);
            Assert.Less(settings.BedSettleSeconds, settings.SleepFadeSeconds, "내려앉기가 어두워지는 시간보다 길다");
            Assert.Greater(settings.BedSettleDrop, 0f);
            Assert.Greater(settings.WakeHopHeight, 0f);
            Assert.Greater(settings.WakeHopSeconds, 0f);
        }

        private static void AssertPipelinePair(string script, string name, Vector2Int expected)
        {
            Match match = Regex.Match(script, "^" + name + @"\s*=\s*\((\d+),\s*(\d+)\)", RegexOptions.Multiline);
            Assert.IsTrue(match.Success, "make_home.py 에 " + name + " 이 없다");
            var found = new Vector2Int(
                int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
            Assert.AreEqual(expected, found, name + " 이 게임의 자리 (PaintedRegions.BedSleepPixel) 와 다르다");
        }

        private static BedSleepSpot LoadSpot(string prefabName, out GameObject prefab)
        {
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + prefabName + ".prefab");
            Assert.IsNotNull(prefab, "프리팹이 없다: " + prefabName);
            Assert.IsTrue(prefab.GetComponent<Region>().TryFindInteractable(out Bed bed), prefabName + " 에 침대가 없다");
            Assert.IsNotNull(bed.SleepSpot, prefabName + " 의 침대에 자는 자리가 없다");
            Assert.AreSame(bed.transform, bed.SleepSpot.transform.parent, "자는 자리는 침대의 자식이다");
            return bed.SleepSpot;
        }

        // 침대 그림의 발: 키 큰 층에서 침대 칸의 가운데에 그 칸의 변환을 더한 자리.
        private Vector3 BedFeet(GameObject prefab)
        {
            Transform layer = prefab.transform.Find(TallLayerPath);
            Assert.IsNotNull(layer, "키 큰 그림 층이 없다");
            var tall = layer.GetComponent<Tilemap>();
            Assert.IsNotNull(tall.GetTile(_bedCell), "침대 칸에 침대의 그림이 없다");
            return new Vector3(_bedCell.x + CellCenter, _bedCell.y + CellCenter, 0f) + (Vector3)tall.GetTransformMatrix(_bedCell).GetColumn(3);
        }

        // PNG 의 픽셀 (아래 줄부터). 들여오기 설정과 상관없이 파일을 읽는다.
        private static Color32[] LoadPixels(string assetPath, out int width, out int height)
        {
            string path = Path.GetFullPath(assetPath);
            Assert.IsTrue(File.Exists(path), "그림 파일이 없다: " + assetPath);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), "PNG 로 읽을 수 없다: " + assetPath);
                width = texture.width;
                height = texture.height;
                return texture.GetPixels32();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
