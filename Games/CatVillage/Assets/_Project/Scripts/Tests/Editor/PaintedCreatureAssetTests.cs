using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;
using CatGames.CatVillage.Data;
using CatGames.Cats;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 목장 동물 둘과 애완동물 셋, 머리 위 표시와 말풍선 먹이의 화풍 그림 (M11c S20) 이 규격대로 들어와 게임의 것으로 조립됐는지 본다:
    /// 종마다 선 그림·기쁨·시무룩 세 장이 한 아틀라스에 있고 몸은 같고 눈만 다르며, 종의 키가 그림의 보이는 키와 같고, 자세 모음이 고양이와 같은 꼴이다.
    /// 그림이 어떻게 생겼는지는 보지 않는다 (같은 이름으로 다시 그려 바꿔 끼운다).
    /// </summary>
    public sealed class PaintedCreatureAssetTests
    {
        private const string PetSettingsPath = "Assets/_Project/Data/SO_PetSettings_Main.asset";
        private const string PropsAtlas = "ATL_Props";
        private const string IconsAtlas = "ATL_Icons";

        // 16 px 임시 그림의 한 변과 유닛당 픽셀.
        private const int PlaceholderSize = 16;

        // 고양이의 캔버스 (256²) 와 마을에서 고양이가 서는 키 (칸).
        private const int CharacterCanvas = 256;
        private const float CatHeightCells = 0.7f;

        // 종의 키와 그림의 보이는 키가 어긋나도 되는 만큼 (칸). 그림의 px 반올림이다.
        private const float HeightTolerance = 0.01f;

        // 표정이 바뀌는 곳 (눈 둘레) 이 몸의 보이는 넓이에서 차지해도 되는 몫. 넘으면 눈이 아니라 몸이 달라진 것이다.
        private const float MaxChangedShare = 0.2f;

        // 머리 위 표시의 보이는 키 (칸): 눈에 띄되 가장 작은 동물 (펫, 0.42 칸) 보다 작다.
        private const float MinMarkCells = 0.18f;
        private const float MaxMarkCells = 0.36f;

        // 보는 쪽을 바꾸면 그림을 캔버스의 가운데에서 뒤집는다. 보이는 몸의 가운데가 거기서 벗어나도 되는 px (M11c S22b: 닭이 돌아볼 때 옆으로 튀었다).
        private const float FlipAxisSlack = 1f;

        // 종에 적힌 머리의 자리가 그림의 눈 둘레의 가운데에서 어긋나도 되는 만큼 (칸).
        private const float HeadTolerance = 0.03f;

        // 말풍선에 담기는 먹이 그림의 긴 변 (px). 풍선의 속 (폭 약 40 px) 에 들면서 무엇인지 읽히는 크기다.
        private const int MinFoodPixels = 24;
        private const int MaxFoodPixels = 30;
        private const int FoodCount = 12;

        // 아이콘이 들어갈 정사각형 (가운데 112²) 과 가운데에서 치우쳐도 되는 px.
        private const int IconBox = 112;
        private const int IconCenterSlack = 1;

        // 보인다고 치는 알파.
        private const byte VisibleAlpha = 8;

        [Test]
        public void Creatures_EveryMood_IsAPaintedCharacterInTheCreaturesAtlas()
        {
            Dictionary<string, PaintedArtBuilder.ResolvedEntry> entries = Entries();
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(PaintedArtBuilder.AtlasPath(PaintedCreatures.AtlasName));
            Assert.IsTrue(atlas != null, "아틀라스가 없다: " + PaintedCreatures.AtlasName);
            var seen = new HashSet<Sprite>();
            foreach (string[] moods in MoodPaths())
            {
                foreach (string path in moods)
                {
                    Assert.IsTrue(entries.TryGetValue(path, out PaintedArtBuilder.ResolvedEntry entry), "목록 (PaintedArt.json) 에 없다: " + path);
                    Assert.AreEqual(PaintedArtKind.Character, entry.Kind, path);
                    Assert.AreEqual(PaintedCreatures.AtlasName, entry.Atlas, path);

                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    Assert.IsTrue(sprite != null, "그림이 없다: " + path);
                    Assert.AreEqual(CharacterCanvas, sprite.rect.width, path + " 의 폭");
                    Assert.AreEqual(CharacterCanvas, sprite.rect.height, path + " 의 높이");
                    Assert.AreEqual(PaintedArtRules.PixelsPerUnit, sprite.pixelsPerUnit, path + " 의 유닛당 픽셀");
                    Assert.IsTrue(atlas.CanBindTo(sprite), path + " 이 " + PaintedCreatures.AtlasName + " 에 들어가야 한다");
                    Assert.IsTrue(seen.Add(sprite), "같은 그림이 두 번 나온다: " + path);
                }
            }

            Assert.AreEqual(15, seen.Count, "동물 둘과 애완동물 셋 × 선 그림·기쁨·시무룩");
        }

        [Test]
        public void Creatures_Moods_ShareTheBodyAndDifferOnlyAroundTheEyes()
        {
            foreach (string[] moods in MoodPaths())
            {
                Color32[] stand = ReadPixels(moods[0], out int width);
                int visible = 0;
                for (int i = 0; i < stand.Length; i++)
                {
                    visible += stand[i].a >= VisibleAlpha ? 1 : 0;
                }

                Color32[] happy = ReadPixels(moods[1], out _);
                Color32[] sad = ReadPixels(moods[2], out _);
                AssertOnlyEyesDiffer(stand, happy, width, visible, moods[1]);
                AssertOnlyEyesDiffer(stand, sad, width, visible, moods[2]);
                AssertOnlyEyesDiffer(happy, sad, width, visible, moods[1] + " ↔ " + moods[2]);
            }
        }

        [Test]
        public void Creatures_VisibleBody_IsCenteredOnTheFlipAxis()
        {
            foreach (string[] moods in MoodPaths())
            {
                Color32[] pixels = ReadPixels(moods[0], out int width);
                Bounds(pixels, width, out int left, out _, out int right, out _);
                Assert.AreEqual(width * 0.5f, (left + right + 1) * 0.5f, FlipAxisSlack, moods[0] + " 의 몸의 가운데가 뒤집는 축에서 벗어났다");
            }
        }

        [Test]
        public void Species_HeadOffset_IsWhereThePictureHasItsEyes()
        {
            foreach (PlaceholderRanch.AnimalSpec spec in PlaceholderRanch.CreateAnimals())
            {
                var animal = AssetDatabase.LoadAssetAtPath<AnimalDefinition>(PlaceholderRanch.GetAnimalAssetPath(spec.Id));
                Assert.AreEqual(
                    EyesOffsetCells(PaintedCreatures.AnimalSpritePath(spec.Id, CatPose.Stand), PaintedCreatures.AnimalSpritePath(spec.Id, CatPose.Happy)),
                    animal.HeadOffset, HeadTolerance, spec.Id + " 의 머리의 자리");
            }

            PetSettings pets = LoadPetSettings();
            for (int i = 0; i < pets.PetCount; i++)
            {
                PetDefinition pet = pets.GetPet(i);
                Assert.AreEqual(
                    EyesOffsetCells(PaintedCreatures.PetSpritePath(pet.Id, CatPose.Stand), PaintedCreatures.PetSpritePath(pet.Id, CatPose.Happy)),
                    pet.HeadOffset, HeadTolerance, pet.Id + " 의 머리의 자리");
            }
        }

        [Test]
        public void Species_Height_IsTheVisibleHeightOfThePicture()
        {
            // 그림은 고양이의 몸과 같은 배율로 놓인다. 종의 키 (하트와 표시가 뜨는 높이) 가 그 보이는 키와 같아야 머리 바로 위에 뜬다.
            foreach (PlaceholderRanch.AnimalSpec spec in PlaceholderRanch.CreateAnimals())
            {
                var animal = AssetDatabase.LoadAssetAtPath<AnimalDefinition>(PlaceholderRanch.GetAnimalAssetPath(spec.Id));
                Assert.IsTrue(animal != null, "에셋이 없다: " + spec.Id);
                Assert.AreEqual(animal.Height, VisibleCells(animal.Sprite), HeightTolerance, spec.Id + " 의 키");
            }

            PetSettings pets = LoadPetSettings();
            for (int i = 0; i < pets.PetCount; i++)
            {
                PetDefinition pet = pets.GetPet(i);
                Assert.AreEqual(pet.Height, VisibleCells(pet.Sprite), HeightTolerance, pet.Id + " 의 키");
                Assert.Less(pet.Height, CatHeightCells, pet.Id + " 가 고양이보다 크다");
            }
        }

        [Test]
        public void PoseSets_EverySpecies_HoldTheThreeMoodsFacingRight()
        {
            foreach (PlaceholderRanch.AnimalSpec spec in PlaceholderRanch.CreateAnimals())
            {
                var animal = AssetDatabase.LoadAssetAtPath<AnimalDefinition>(PlaceholderRanch.GetAnimalAssetPath(spec.Id));
                Assert.AreEqual(PaintedCreatures.AnimalPoseSetPath(spec.Id), AssetDatabase.GetAssetPath(animal.Poses), spec.Id + " 의 자세 모음");
                AssertPoseSet(
                    animal.Poses, animal.Sprite, spec.Id,
                    PaintedCreatures.AnimalSpritePath(spec.Id, CatPose.Stand),
                    PaintedCreatures.AnimalSpritePath(spec.Id, CatPose.Happy),
                    PaintedCreatures.AnimalSpritePath(spec.Id, CatPose.Sad));
            }

            PetSettings pets = LoadPetSettings();
            for (int i = 0; i < pets.PetCount; i++)
            {
                PetDefinition pet = pets.GetPet(i);
                Assert.AreEqual(PaintedCreatures.PetPoseSetPath(pet.Id), AssetDatabase.GetAssetPath(pet.Poses), pet.Id + " 의 자세 모음");
                AssertPoseSet(
                    pet.Poses, pet.Sprite, pet.Id,
                    PaintedCreatures.PetSpritePath(pet.Id, CatPose.Stand),
                    PaintedCreatures.PetSpritePath(pet.Id, CatPose.Happy),
                    PaintedCreatures.PetSpritePath(pet.Id, CatPose.Sad));
            }
        }

        [Test]
        public void Marks_ArePaintedPicturesSmallerThanAnyCreature_AndOnlyTwoStayOverHeads()
        {
            Dictionary<string, PaintedArtBuilder.ResolvedEntry> entries = Entries();
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(PaintedArtBuilder.AtlasPath(PropsAtlas));
            var seen = new HashSet<Sprite>();
            foreach (string path in new[] { PaintedCreatures.HeartMarkPath, PaintedCreatures.SulkMarkPath, PaintedCreatures.HeartPopPath })
            {
                Assert.IsTrue(entries.TryGetValue(path, out PaintedArtBuilder.ResolvedEntry entry), "목록 (PaintedArt.json) 에 없다: " + path);
                Assert.AreEqual(PaintedArtKind.TallProp, entry.Kind, path);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsTrue(sprite != null, "그림이 없다: " + path);
                Assert.AreEqual(PaintedArtRules.PixelsPerUnit, sprite.pixelsPerUnit, path + " 의 유닛당 픽셀");
                Assert.IsTrue(atlas.CanBindTo(sprite), path + " 이 " + PropsAtlas + " 에 들어가야 한다");
                Assert.IsTrue(seen.Add(sprite), "같은 표시가 두 번 나온다: " + path);

                // 줄이지 않고 놓는다 (겉선이 굵기를 지킨다). 그래서 그림의 px 가 곧 화면의 크기다.
                float height = VisiblePixels(sprite) / sprite.pixelsPerUnit;
                Assert.Greater(height, MinMarkCells, "표시가 너무 작다: " + path);
                Assert.Less(height, MaxMarkCells, "표시가 너무 크다: " + path);
            }

            PetSettings pets = LoadPetSettings();
            Assert.AreEqual(PaintedCreatures.HeartMarkPath, AssetDatabase.GetAssetPath(pets.FedBadge), "먹은 표시는 돌본 동물과 같은 작은 하트다");
            Assert.AreEqual(PaintedCreatures.SulkMarkPath, AssetDatabase.GetAssetPath(pets.SulkBadge), "시무룩 표시");

            // 떠오르는 하트 (반응) 가 머무는 하트 (표시) 보다 크다.
            Assert.Greater(
                VisiblePixels(AssetDatabase.LoadAssetAtPath<Sprite>(PaintedCreatures.HeartPopPath)),
                VisiblePixels(AssetDatabase.LoadAssetAtPath<Sprite>(PaintedCreatures.HeartMarkPath)),
                "떠오르는 하트가 머무는 하트보다 크지 않다");
        }

        [Test]
        public void FoodPictures_EveryPetFood_IsDrawnAtBubbleSize()
        {
            Dictionary<string, PaintedArtBuilder.ResolvedEntry> entries = Entries();
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(PaintedArtBuilder.AtlasPath(PropsAtlas));
            PetSettings pets = LoadPetSettings();
            var seen = new Dictionary<string, Sprite>();
            for (int i = 0; i < pets.PetCount; i++)
            {
                PetDefinition pet = pets.GetPet(i);
                for (int food = 0; food < pet.FoodCount; food++)
                {
                    string id = pet.GetFood(food).Id;
                    Sprite picture = pet.GetFoodPicture(id);
                    Assert.IsTrue(picture != null, pet.Id + " 의 먹이에 말풍선 그림이 없다: " + id);
                    Assert.IsFalse(seen.TryGetValue(id, out Sprite same) && same != picture, "같은 먹이의 그림이 종마다 다르다: " + id);
                    seen[id] = picture;

                    string path = PaintedCreatures.FoodPicturePath(id);
                    Assert.AreEqual(path, AssetDatabase.GetAssetPath(picture), pet.Id + " 의 " + id);
                    Assert.IsTrue(entries.TryGetValue(path, out PaintedArtBuilder.ResolvedEntry entry), "목록 (PaintedArt.json) 에 없다: " + path);
                    Assert.AreEqual(PaintedArtKind.TallProp, entry.Kind, path);
                    Assert.IsTrue(atlas.CanBindTo(picture), path + " 이 " + PropsAtlas + " 에 들어가야 한다");

                    Bounds(ReadPixels(path, out int width), width, out int left, out int bottom, out int right, out int top);
                    int longest = Mathf.Max(right - left, top - bottom) + 1;
                    Assert.GreaterOrEqual(longest, MinFoodPixels, path + " 가 너무 작다");
                    Assert.LessOrEqual(longest, MaxFoodPixels, path + " 가 풍선에 크다");
                }

                Assert.IsNull(pet.GetFoodPicture("Cookie"), pet.Id + " 가 먹지 않는 것에 그림이 있다");
            }

            Assert.AreEqual(FoodCount, seen.Count, "먹이의 가짓수");
        }

        [Test]
        public void PetPortraits_FitTheIconBoxAndSitInTheMiddle()
        {
            Dictionary<string, PaintedArtBuilder.ResolvedEntry> entries = Entries();
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(PaintedArtBuilder.AtlasPath(IconsAtlas));
            PetSettings pets = LoadPetSettings();
            for (int i = 0; i < pets.PetCount; i++)
            {
                PetDefinition pet = pets.GetPet(i);
                string path = PaintedCreatures.PetPortraitPath(pet.Id);
                Assert.AreEqual(path, AssetDatabase.GetAssetPath(pet.Portrait), pet.Id + " 의 UI 그림");
                Assert.IsTrue(entries.TryGetValue(path, out PaintedArtBuilder.ResolvedEntry entry), "목록 (PaintedArt.json) 에 없다: " + path);
                Assert.AreEqual(PaintedArtKind.Icon, entry.Kind, path);
                Assert.AreEqual(PaintedArtRules.IconCanvas, pet.Portrait.rect.width, path + " 의 폭");
                Assert.AreEqual(PaintedArtRules.IconCanvas, pet.Portrait.rect.height, path + " 의 높이");
                Assert.IsTrue(atlas.CanBindTo(pet.Portrait), path + " 이 " + IconsAtlas + " 에 들어가야 한다");

                Color32[] pixels = ReadPixels(path, out int width);
                Bounds(pixels, width, out int left, out int bottom, out int right, out int top);
                int margin = (width - IconBox) / 2;
                Assert.GreaterOrEqual(left, margin, path + " 가 왼쪽으로 넘친다");
                Assert.GreaterOrEqual(bottom, margin, path + " 가 아래로 넘친다");
                Assert.Less(right, width - margin, path + " 가 오른쪽으로 넘친다");
                Assert.Less(top, width - margin, path + " 가 위로 넘친다");
                Assert.LessOrEqual(Mathf.Abs(left + right + 1 - width), 2 * IconCenterSlack, path + " 가 좌우의 가운데에 있지 않다");
                Assert.LessOrEqual(Mathf.Abs(bottom + top + 1 - width), 2 * IconCenterSlack, path + " 가 위아래의 가운데에 있지 않다");
            }
        }

        [Test]
        public void Game_UsesNoSixteenPixelCreaturePicture()
        {
            var pictures = new List<Sprite>();
            foreach (PlaceholderRanch.AnimalSpec spec in PlaceholderRanch.CreateAnimals())
            {
                pictures.Add(AssetDatabase.LoadAssetAtPath<AnimalDefinition>(PlaceholderRanch.GetAnimalAssetPath(spec.Id)).Sprite);
            }

            PetSettings pets = LoadPetSettings();
            for (int i = 0; i < pets.PetCount; i++)
            {
                pictures.Add(pets.GetPet(i).Sprite);
                pictures.Add(pets.GetPet(i).Portrait);
            }

            pictures.Add(pets.FedBadge);
            pictures.Add(pets.SulkBadge);
            pictures.Add(AssetDatabase.LoadAssetAtPath<Sprite>(PaintedCreatures.HeartMarkPath));
            foreach (Sprite picture in pictures)
            {
                Assert.IsTrue(picture != null, "그림이 비어 있다");
                Assert.Greater(Mathf.Max(picture.rect.width, picture.rect.height), PlaceholderSize, "16 × 16 그림이다: " + picture.name);
                Assert.AreEqual(PaintedArtRules.PixelsPerUnit, picture.pixelsPerUnit, "화풍 그림의 배율이 아니다: " + picture.name);
                Assert.IsTrue(
                    AssetDatabase.GetAssetPath(picture).StartsWith(PaintedArtBuilder.PaintedFolder, System.StringComparison.Ordinal),
                    "화풍 그림의 폴더 밖이다: " + AssetDatabase.GetAssetPath(picture));
            }
        }

        // 종마다 선 그림·기쁨·시무룩의 경로 (그 순서).
        private static List<string[]> MoodPaths()
        {
            var paths = new List<string[]>();
            foreach (PlaceholderRanch.AnimalSpec spec in PlaceholderRanch.CreateAnimals())
            {
                paths.Add(new[]
                {
                    PaintedCreatures.AnimalSpritePath(spec.Id, CatPose.Stand),
                    PaintedCreatures.AnimalSpritePath(spec.Id, CatPose.Happy),
                    PaintedCreatures.AnimalSpritePath(spec.Id, CatPose.Sad),
                });
            }

            foreach (PlaceholderPets.PetSpec spec in PlaceholderPets.CreateSpecs())
            {
                paths.Add(new[]
                {
                    PaintedCreatures.PetSpritePath(spec.Id, CatPose.Stand),
                    PaintedCreatures.PetSpritePath(spec.Id, CatPose.Happy),
                    PaintedCreatures.PetSpritePath(spec.Id, CatPose.Sad),
                });
            }

            return paths;
        }

        private static Dictionary<string, PaintedArtBuilder.ResolvedEntry> Entries()
        {
            var entries = new Dictionary<string, PaintedArtBuilder.ResolvedEntry>();
            foreach (PaintedArtBuilder.ResolvedEntry entry in PaintedArtBuilder.Resolve(PaintedArtManifest.Load(PaintedArtBuilder.ManifestPath)))
            {
                entries.Add(entry.Path, entry);
            }

            return entries;
        }

        private static PetSettings LoadPetSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PetSettings>(PetSettingsPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + PetSettingsPath);
            return settings;
        }

        // 자세 모음: 선 자세가 종의 그림이고, 기쁨과 시무룩이 제 그림이고, 안 그린 걷기와 잠은 선 그림이다. 모두 오른쪽을 본다.
        private static void AssertPoseSet(CatPoseSet poses, Sprite sprite, string id, string standPath, string happyPath, string sadPath)
        {
            Assert.IsTrue(poses != null, id + " 에 자세 모음이 없다");
            Assert.IsTrue(poses.IsComplete, id + " 의 자세 모음에 빈 자세가 있다");
            Assert.AreEqual(standPath, AssetDatabase.GetAssetPath(sprite), id + " 의 그림");
            Assert.AreSame(sprite, poses.GetSprite(CatPose.Stand), id + " 의 선 자세");
            Assert.AreSame(sprite, poses.GetSprite(CatPose.Walk), id + " 의 걷기 (선 그림)");
            Assert.AreSame(sprite, poses.GetSprite(CatPose.Sleep), id + " 의 잠 (선 그림)");
            Assert.AreEqual(happyPath, AssetDatabase.GetAssetPath(poses.GetSprite(CatPose.Happy)), id + " 의 기쁨");
            Assert.AreEqual(sadPath, AssetDatabase.GetAssetPath(poses.GetSprite(CatPose.Sad)), id + " 의 시무룩");
            foreach (CatPose pose in (CatPose[])System.Enum.GetValues(typeof(CatPose)))
            {
                Assert.AreEqual(CatFacing.Right, poses.GetFacing(pose), id + " 의 " + pose + " 이 보는 쪽");
            }
        }

        // 두 그림의 윤곽 (알파) 이 같고, 색이 다른 곳이 있되 몸의 작은 한 부분 (눈 둘레) 이다.
        private static void AssertOnlyEyesDiffer(Color32[] a, Color32[] b, int width, int visible, string label)
        {
            Assert.AreEqual(a.Length, b.Length, label);
            int changed = 0;
            for (int i = 0; i < a.Length; i++)
            {
                Assert.AreEqual(a[i].a, b[i].a, label + " 의 윤곽이 다르다 (" + (i % width) + ", " + (i / width) + ")");
                if (a[i].r != b[i].r || a[i].g != b[i].g || a[i].b != b[i].b)
                {
                    changed++;
                }
            }

            Assert.Greater(changed, 0, label + " 의 눈이 같다");
            Assert.Less(changed, visible * MaxChangedShare, label + " 이 눈 말고도 다르다");
        }

        // 그림의 보이는 키 (칸): 고양이의 몸과 같은 배율로 놓였을 때.
        private static float VisibleCells(Sprite sprite)
        {
            return VisiblePixels(sprite) / sprite.pixelsPerUnit * PaintedCreatures.BodyScale;
        }

        // 눈 둘레 (선 그림과 기쁨이 다른 곳) 의 가로 가운데가 뒤집는 축에서 보는 쪽으로 나간 거리 (칸). 머리의 자리를 그림에서 잰다.
        private static float EyesOffsetCells(string standPath, string happyPath)
        {
            Color32[] stand = ReadPixels(standPath, out int width);
            Color32[] happy = ReadPixels(happyPath, out _);
            int left = int.MaxValue;
            int right = -1;
            for (int i = 0; i < stand.Length; i++)
            {
                if (stand[i].a >= VisibleAlpha && (stand[i].r != happy[i].r || stand[i].g != happy[i].g || stand[i].b != happy[i].b))
                {
                    left = Mathf.Min(left, i % width);
                    right = Mathf.Max(right, i % width);
                }
            }

            Assert.GreaterOrEqual(right, 0, happyPath + " 의 눈이 선 그림과 같다");
            return ((left + right + 1) * 0.5f - width * 0.5f) / PaintedArtRules.PixelsPerUnit * PaintedCreatures.BodyScale;
        }

        // 그림의 보이는 줄의 수 (px). 임포트한 텍스처는 읽을 수 없어 PNG 를 다시 읽는다.
        private static float VisiblePixels(Sprite sprite)
        {
            Assert.IsTrue(sprite != null, "그림이 없다");
            Color32[] pixels = ReadPixels(AssetDatabase.GetAssetPath(sprite), out int width);
            Bounds(pixels, width, out _, out int bottom, out _, out int top);
            return top - bottom + 1;
        }

        private static void Bounds(Color32[] pixels, int width, out int left, out int bottom, out int right, out int top)
        {
            left = int.MaxValue;
            bottom = int.MaxValue;
            right = -1;
            top = -1;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a < VisibleAlpha)
                {
                    continue;
                }

                int x = i % width;
                int y = i / width;
                left = Mathf.Min(left, x);
                right = Mathf.Max(right, x);
                bottom = Mathf.Min(bottom, y);
                top = Mathf.Max(top, y);
            }

            Assert.GreaterOrEqual(top, 0, "보이는 픽셀이 없다");
        }

        private static Color32[] ReadPixels(string path, out int width)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), "PNG 를 읽지 못했다: " + path);
                width = texture.width;
                return texture.GetPixels32();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
