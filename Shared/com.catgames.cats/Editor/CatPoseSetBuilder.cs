using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatGames.Cats.Editor
{
    /// <summary>
    /// 고양이 자세 그림(Runtime/Art)을 들여오고 자세 모음(Runtime/PoseSets/SO_CatPoseSet_*), 뒷모습 모음(SO_CatRunBackSet_*), 몸싸움 자세 모음(SO_CatActionSet_*)을 만든다.
    /// 아래 표(머리의 자리, 그림이 보는 쪽, 정수리)가 값의 원본이다.
    /// 그림은 Art/Pipeline 의 make_sprites.py 가 Runtime/Art/&lt;이름&gt;/ 에 쓴다. 들여오기 설정은 모든 게임이 같다 (256² 캔버스, 100 PPU, 발바닥 줄 피벗).
    /// 아틀라스(압축)는 게임마다 다르므로 게임의 빌더가 AllSpritePaths 로 묶는다. 같은 경로를 덮어쓰므로 두 번 돌려도 같은 에셋이다.
    /// </summary>
    public static class CatPoseSetBuilder
    {
        /// <summary>자세 그림의 폴더. 고양이마다 하위 폴더 하나 (Hero, Mochi, Nabi, Kkami).</summary>
        public const string ArtFolder = "Packages/com.catgames.cats/Runtime/Art";

        /// <summary>자세 모음 에셋의 폴더.</summary>
        public const string PoseSetsFolder = "Packages/com.catgames.cats/Runtime/PoseSets";

        /// <summary>주인공 고양이의 그림 이름 (SPR_CatHero_&lt;털&gt;_…). 로스터의 고양이가 아니라 SO_Cat 이 없다. 털마다 자세 모음이 하나다.</summary>
        public const string HeroName = "Hero";

        /// <summary>그림 한 장의 캔버스 (정사각형, 픽셀).</summary>
        public const int CanvasPixels = 256;

        /// <summary>그림 한 장의 PPU. 캔버스는 2.56 유닛이다.</summary>
        public const int PixelsPerUnit = 100;

        /// <summary>발바닥 줄: 캔버스 아래에서 이만큼 위 (픽셀). 피벗이 여기다. Art/Pipeline 의 postprocess.py 와 같은 값이다.</summary>
        public const int FeetMarginPixels = 4;

        private const string SpritePrefix = "SPR_Cat";
        private const string PoseSetPrefix = "SO_CatPoseSet_";
        private const string RunBackPrefix = "SO_CatRunBackSet_";
        private const string RunBackLeftSuffix = "_RunBack_L";
        private const string RunBackRightSuffix = "_RunBack_R";
        private const string ActionPrefix = "SO_CatActionSet_";
        private const string RunSideASuffix = "_RunSide_A";
        private const string RunSideBSuffix = "_RunSide_B";
        private const string ShoveSideSuffix = "_ShoveSide";
        private const string ShoveBackSuffix = "_ShoveBack";
        private const string TearfulSuffix = "_Tearful";

        // 몸싸움 자세는 발이 떠 있는 장면이 있다 (옆 달리기 A). 발바닥 줄보다 이만큼까지 위에 있어도 된다 (픽셀). 줄 아래로는 내려가지 않는다.
        private const int ActionAirPixels = 2;
        private const string PngExtension = ".png";
        private const string AssetExtension = ".asset";
        private const string Mochi = "Mochi";
        private const string Nabi = "Nabi";
        private const string Kkami = "Kkami";

        // 알파가 0 이 아니면 그림이다. postprocess.py 는 그림 상자 밖을 완전히 투명하게 둔다.
        private const byte VisibleAlpha = 1;

        // 선 자세 그림(256 px)에서 머리를 감싸는 정사각형: 가운데(위에서 잰 픽셀)와 한 변. 동그란 얼굴(지도)이 이 칸을 자른다.
        // 그림을 보고 잰 값이다 (첫 게임 M10c S6): 귀 끝과 뺨이 동그라미 안에 들고 몸통은 거의 들지 않는다. 주인공의 털 셋은 같은 그림이라 같은 값이다.
        private const float HeroFaceX = 130f;
        private const float HeroFaceY = 140f;
        private const float HeroFaceSize = 140f;
        private const float MochiFaceX = 138f;
        private const float MochiFaceY = 138f;
        private const float MochiFaceSize = 140f;
        private const float NabiFaceX = 130f;
        private const float NabiFaceY = 140f;
        private const float NabiFaceSize = 144f;
        private const float KkamiFaceX = 142f;
        private const float KkamiFaceY = 138f;
        private const float KkamiFaceSize = 130f;

        // 뒷모습 그림(256 px)의 정수리: 귀 사이의 두개골 맨 위 (위에서 잰 픽셀). 그림과 함께 나온 Art/Pipeline/makja/backview/RunBackCrown.json 의 값이다.
        // 왼발과 오른발은 머리의 자리가 조금 다르다 (몸이 좌우로 흔들린다). 높이는 고양이마다 다르다.
        private const float RunBackLeftCrownX = 134f;
        private const float RunBackRightCrownX = 122f;
        private const float HeroRunBackCrownY = 92f;
        private const float MochiRunBackCrownY = 78f;
        private const float NabiRunBackCrownY = 75f;
        private const float KkamiRunBackCrownY = 93f;

        /// <summary>그림을 들여오고 자세 모음을 만든다. 그림을 새로 그렸거나 표를 고쳤을 때 돌린다.</summary>
        [MenuItem("CatGames/Cats/Rebuild Pose Sets (overwrites)")]
        public static void Build()
        {
            ImportSprites();
            BuildPoseSets();
            BuildRunBackSets();
            BuildActionSets();
        }

        /// <summary>주인공의 털 id. 첫 줄이 기본 털이다. 게임이 저장 파일에 쓰므로 바꾸지 않는다 (더하기만 한다).</summary>
        public static string[] HeroFurIds()
        {
            return new[] { "CheeseTabby", "Tuxedo", "GreyTabby" };
        }

        /// <summary>자세 그림이 있는 로스터 고양이 (cat-roster.md 의 코드 이름).</summary>
        public static string[] ResidentIds()
        {
            return new[] { Mochi, Nabi, Kkami };
        }

        /// <summary>자세의 순서 (CatPose 의 번호 순서).</summary>
        public static CatPose[] Poses()
        {
            return new[] { CatPose.Stand, CatPose.Walk, CatPose.Happy, CatPose.Sad, CatPose.Sleep };
        }

        /// <summary>주인공의 그 털·자세 그림의 경로.</summary>
        public static string HeroSpritePath(string furId, CatPose pose)
        {
            return ArtFolder + "/" + HeroName + "/" + SpritePrefix + HeroName + "_" + furId + "_" + pose + PngExtension;
        }

        /// <summary>로스터 고양이의 그 자세 그림의 경로.</summary>
        public static string ResidentSpritePath(string residentId, CatPose pose)
        {
            return ArtFolder + "/" + residentId + "/" + SpritePrefix + residentId + "_" + pose + PngExtension;
        }

        /// <summary>주인공의 그 털의 자세 모음 경로.</summary>
        public static string HeroPoseSetPath(string furId)
        {
            return PoseSetsFolder + "/" + PoseSetPrefix + HeroName + furId + AssetExtension;
        }

        /// <summary>로스터 고양이의 자세 모음 경로.</summary>
        public static string ResidentPoseSetPath(string residentId)
        {
            return PoseSetsFolder + "/" + PoseSetPrefix + residentId + AssetExtension;
        }

        /// <summary>자세 그림의 경로 전부: 주인공의 털마다, 로스터 고양이마다 자세 다섯. 게임의 아틀라스는 이 순서로 넣는다.</summary>
        public static List<string> AllSpritePaths()
        {
            var paths = new List<string>();
            foreach (string furId in HeroFurIds())
            {
                foreach (CatPose pose in Poses())
                {
                    paths.Add(HeroSpritePath(furId, pose));
                }
            }

            foreach (string id in ResidentIds())
            {
                foreach (CatPose pose in Poses())
                {
                    paths.Add(ResidentSpritePath(id, pose));
                }
            }

            return paths;
        }

        /// <summary>주인공의 그 털의 뒷모습 그림의 경로.</summary>
        public static string HeroRunBackPath(string furId, CatRunBackStep step)
        {
            return ArtFolder + "/" + HeroName + "/" + SpritePrefix + HeroName + "_" + furId + RunBackSuffix(step) + PngExtension;
        }

        /// <summary>로스터 고양이의 뒷모습 그림의 경로.</summary>
        public static string ResidentRunBackPath(string residentId, CatRunBackStep step)
        {
            return ArtFolder + "/" + residentId + "/" + SpritePrefix + residentId + RunBackSuffix(step) + PngExtension;
        }

        /// <summary>주인공의 그 털의 뒷모습 모음 경로.</summary>
        public static string HeroRunBackSetPath(string furId)
        {
            return PoseSetsFolder + "/" + RunBackPrefix + HeroName + furId + AssetExtension;
        }

        /// <summary>로스터 고양이의 뒷모습 모음 경로.</summary>
        public static string ResidentRunBackSetPath(string residentId)
        {
            return PoseSetsFolder + "/" + RunBackPrefix + residentId + AssetExtension;
        }

        /// <summary>위로 달리는 뒷모습 그림의 경로 전부 (주인공의 털마다, 로스터 고양이마다 왼발·오른발). 뒷모습을 쓰는 게임만 AllSpritePaths 뒤에 이어 아틀라스에 넣는다.</summary>
        public static List<string> RunBackSpritePaths()
        {
            var paths = new List<string>();
            foreach (string furId in HeroFurIds())
            {
                paths.Add(HeroRunBackPath(furId, CatRunBackStep.Left));
                paths.Add(HeroRunBackPath(furId, CatRunBackStep.Right));
            }

            foreach (string id in ResidentIds())
            {
                paths.Add(ResidentRunBackPath(id, CatRunBackStep.Left));
                paths.Add(ResidentRunBackPath(id, CatRunBackStep.Right));
            }

            return paths;
        }

        /// <summary>몸싸움 자세의 순서 (CatActionPose 의 번호 순서, None 은 뺀다).</summary>
        public static CatActionPose[] ActionPoses()
        {
            return new[] { CatActionPose.RunSideA, CatActionPose.RunSideB, CatActionPose.ShoveSide, CatActionPose.ShoveBack, CatActionPose.Tearful };
        }

        /// <summary>주인공의 그 털의 몸싸움 자세 그림의 경로.</summary>
        public static string HeroActionPath(string furId, CatActionPose pose)
        {
            return ArtFolder + "/" + HeroName + "/" + SpritePrefix + HeroName + "_" + furId + ActionSuffix(pose) + PngExtension;
        }

        /// <summary>로스터 고양이의 몸싸움 자세 그림의 경로.</summary>
        public static string ResidentActionPath(string residentId, CatActionPose pose)
        {
            return ArtFolder + "/" + residentId + "/" + SpritePrefix + residentId + ActionSuffix(pose) + PngExtension;
        }

        /// <summary>주인공의 그 털의 몸싸움 자세 모음 경로.</summary>
        public static string HeroActionSetPath(string furId)
        {
            return PoseSetsFolder + "/" + ActionPrefix + HeroName + furId + AssetExtension;
        }

        /// <summary>로스터 고양이의 몸싸움 자세 모음 경로.</summary>
        public static string ResidentActionSetPath(string residentId)
        {
            return PoseSetsFolder + "/" + ActionPrefix + residentId + AssetExtension;
        }

        /// <summary>몸싸움 자세 그림의 경로 전부 (주인공의 털마다, 로스터 고양이마다 다섯). 이 그림을 쓰는 게임만 AllSpritePaths 뒤에 이어 아틀라스에 넣는다.</summary>
        public static List<string> ActionSpritePaths()
        {
            var paths = new List<string>();
            foreach (string furId in HeroFurIds())
            {
                foreach (CatActionPose pose in ActionPoses())
                {
                    paths.Add(HeroActionPath(furId, pose));
                }
            }

            foreach (string id in ResidentIds())
            {
                foreach (CatActionPose pose in ActionPoses())
                {
                    paths.Add(ResidentActionPath(id, pose));
                }
            }

            return paths;
        }

        /// <summary>주인공의 그 몸싸움 자세 그림의 정수리 (발바닥 피벗에서 잰 유닛, 뒤집히지 않았을 때). 털 셋이 같은 그림이다.</summary>
        public static Vector2 HeroActionCrown(CatActionPose pose)
        {
            return ActionCrown(HeroActionCrownPixels(), pose);
        }

        /// <summary>그 로스터 고양이의 그 몸싸움 자세 그림의 정수리 (발바닥 피벗에서 잰 유닛, 뒤집히지 않았을 때). 모르는 고양이면 던진다.</summary>
        public static Vector2 ResidentActionCrown(string residentId, CatActionPose pose)
        {
            switch (residentId)
            {
                case Mochi:
                    return ActionCrown(MochiActionCrownPixels(), pose);
                case Nabi:
                    return ActionCrown(NabiActionCrownPixels(), pose);
                case Kkami:
                    return ActionCrown(KkamiActionCrownPixels(), pose);
                default:
                    throw new InvalidOperationException("[CatPoseSetBuilder] 몸싸움 자세의 정수리를 모르는 고양이다: " + residentId);
            }
        }

        /// <summary>주인공 뒷모습의 정수리 (발바닥 피벗에서 잰 유닛). 털 셋이 같은 그림이다.</summary>
        public static Vector2 HeroRunBackCrown(CatRunBackStep step)
        {
            return RunBackCrown(step, HeroRunBackCrownY);
        }

        /// <summary>그 로스터 고양이 뒷모습의 정수리 (발바닥 피벗에서 잰 유닛). 모르는 고양이면 던진다.</summary>
        public static Vector2 ResidentRunBackCrown(string residentId, CatRunBackStep step)
        {
            switch (residentId)
            {
                case Mochi:
                    return RunBackCrown(step, MochiRunBackCrownY);
                case Nabi:
                    return RunBackCrown(step, NabiRunBackCrownY);
                case Kkami:
                    return RunBackCrown(step, KkamiRunBackCrownY);
                default:
                    throw new InvalidOperationException("[CatPoseSetBuilder] 뒷모습의 정수리를 모르는 고양이다: " + residentId);
            }
        }

        /// <summary>
        /// 주인공 그림(털 셋이 같은 그림)의 자세마다 그림 속 고양이가 보는 옆쪽 (머리 쪽, 꼬리의 반대). 그림을 보고 정했다 (첫 게임 M10d S3b):
        /// 걷기만 오른쪽을 보고(꼬리 왼쪽), 선·기쁨·시무룩은 꼬리가 그림 오른쪽에 나와 왼쪽을 보고, 잠은 머리가 왼쪽이다.
        /// 이 값이 틀리면 오른쪽을 보고 선 고양이가 대상 쪽으로 꼬리를 내밀어 등을 돌린 것처럼 읽힌다.
        /// </summary>
        public static CatFacing HeroFacing(CatPose pose)
        {
            return pose == CatPose.Walk ? CatFacing.Right : CatFacing.Left;
        }

        /// <summary>
        /// 그 로스터 고양이의 자세 그림이 보는 옆쪽. 그림을 보고 정했다 (첫 게임 M10d S3b): 모찌·나비·까미는 앉은 그림의 꼬리가 왼쪽이라 오른쪽을 보고, 잠만 머리가 왼쪽이다.
        /// 나비의 시무룩(꼬리가 몸을 한 바퀴 감음)은 어느 쪽으로도 읽혀 기본(오른쪽)으로 둔다. 모르는 고양이면 던진다.
        /// </summary>
        public static CatFacing ResidentFacing(string residentId, CatPose pose)
        {
            switch (residentId)
            {
                case Mochi:
                case Nabi:
                case Kkami:
                    return pose == CatPose.Sleep ? CatFacing.Left : CatFacing.Right;
                default:
                    throw new InvalidOperationException("[CatPoseSetBuilder] 그림이 보는 쪽을 모르는 고양이다: " + residentId);
            }
        }

        /// <summary>주인공의 선 자세 그림에서 머리를 감싸는 사각형 (그림에 대한 비율, 원점 왼쪽 아래).</summary>
        public static Rect HeroFace()
        {
            return FaceRect(HeroFaceX, HeroFaceY, HeroFaceSize);
        }

        /// <summary>그 로스터 고양이의 선 자세 그림에서 머리를 감싸는 사각형 (그림에 대한 비율, 원점 왼쪽 아래). 모르는 고양이면 던진다.</summary>
        public static Rect ResidentFace(string residentId)
        {
            switch (residentId)
            {
                case Mochi:
                    return FaceRect(MochiFaceX, MochiFaceY, MochiFaceSize);
                case Nabi:
                    return FaceRect(NabiFaceX, NabiFaceY, NabiFaceSize);
                case Kkami:
                    return FaceRect(KkamiFaceX, KkamiFaceY, KkamiFaceSize);
                default:
                    throw new InvalidOperationException("[CatPoseSetBuilder] 머리의 자리를 모르는 고양이다: " + residentId);
            }
        }

        /// <summary>
        /// 자세 그림, 뒷모습 그림, 몸싸움 자세 그림 전부의 규격(캔버스, 발바닥 줄)을 보고 들여오기 설정을 정한다. 하나라도 규격에 맞지 않으면 아무것도 들여오지 않고 멈춘다.
        /// 원본은 압축하지 않는다: 게임의 아틀라스에 들어가 빌드에 따로 실리지 않고, 압축은 아틀라스가 한 번만 한다 (두 번 압축하면 선이 더 뭉개진다).
        /// </summary>
        public static void ImportSprites()
        {
            List<string> paths = AllSpritePaths();
            paths.AddRange(RunBackSpritePaths());
            List<string> actions = ActionSpritePaths();
            foreach (string path in paths)
            {
                CheckPixels(path, 0);
            }

            foreach (string path in actions)
            {
                CheckPixels(path, ActionAirPixels);
            }

            paths.AddRange(actions);
            foreach (string path in paths)
            {
                ImportSprite(path);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>자세 모음을 만든다 (주인공의 털마다 하나, 로스터 고양이마다 하나). 그림은 들여와 있어야 한다 (ImportSprites).</summary>
        public static void BuildPoseSets()
        {
            if (!AssetDatabase.IsValidFolder(PoseSetsFolder))
            {
                throw new InvalidOperationException("[CatPoseSetBuilder] 자세 모음 폴더가 없다: " + PoseSetsFolder);
            }

            foreach (string furId in HeroFurIds())
            {
                BuildPoseSet(HeroPoseSetPath(furId), pose => HeroSpritePath(furId, pose), HeroFacing, HeroFace());
            }

            foreach (string id in ResidentIds())
            {
                BuildPoseSet(ResidentPoseSetPath(id), pose => ResidentSpritePath(id, pose), pose => ResidentFacing(id, pose), ResidentFace(id));
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>뒷모습 모음을 만든다 (주인공의 털마다 하나, 로스터 고양이마다 하나). 그림은 들여와 있어야 한다 (ImportSprites).</summary>
        public static void BuildRunBackSets()
        {
            foreach (string furId in HeroFurIds())
            {
                BuildRunBackSet(HeroRunBackSetPath(furId), step => HeroRunBackPath(furId, step), HeroRunBackCrown);
            }

            foreach (string id in ResidentIds())
            {
                BuildRunBackSet(ResidentRunBackSetPath(id), step => ResidentRunBackPath(id, step), step => ResidentRunBackCrown(id, step));
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>몸싸움 자세 모음을 만든다 (주인공의 털마다 하나, 로스터 고양이마다 하나). 그림은 들여와 있어야 한다 (ImportSprites).</summary>
        public static void BuildActionSets()
        {
            // 눈물 고인 시무룩은 선 자세 그림과 같은 쪽을 본다: 서다가 울 때 그림이 뒤집혀 무늬가 뒤바뀌지 않는다
            foreach (string furId in HeroFurIds())
            {
                BuildActionSet(HeroActionSetPath(furId), pose => HeroActionPath(furId, pose), HeroActionCrown, HeroFacing(CatPose.Stand));
            }

            foreach (string id in ResidentIds())
            {
                BuildActionSet(
                    ResidentActionSetPath(id), pose => ResidentActionPath(id, pose), pose => ResidentActionCrown(id, pose), ResidentFacing(id, CatPose.Stand));
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>보이는 픽셀이 있는 가장 아래 줄 (아래에서 센 번호). 없으면 -1.</summary>
        public static int LowestVisibleRow(Color32[] pixels, int width)
        {
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a >= VisibleAlpha)
                {
                    return i / width;
                }
            }

            return -1;
        }

        // 위에서 잰 픽셀의 가운데와 한 변을 그림에 대한 비율(원점 왼쪽 아래)로 바꾼다.
        private static Rect FaceRect(float centerX, float centerYFromTop, float size)
        {
            float half = size * 0.5f;
            float canvas = CanvasPixels;
            return new Rect(
                (centerX - half) / canvas,
                1f - (centerYFromTop + half) / canvas,
                size / canvas,
                size / canvas);
        }

        private static string RunBackSuffix(CatRunBackStep step)
        {
            switch (step)
            {
                case CatRunBackStep.Left:
                    return RunBackLeftSuffix;
                case CatRunBackStep.Right:
                    return RunBackRightSuffix;
                default:
                    throw new ArgumentOutOfRangeException(nameof(step), step, "그림이 없는 걸음이다");
            }
        }

        // 몸싸움 자세 그림(256 px)의 정수리 (왼쪽 위에서 잰 픽셀). 그림과 함께 나온 Art/Pipeline/makja/sideview/PoseCrown.json 의 값이다.
        // 차례는 ActionPoses 와 같다: 옆 달리기 A, 옆 달리기 B, 옆으로 밀치기, 위로 밀치기, 눈물 고인 시무룩. 주인공의 털 셋은 같은 그림이라 같은 값이다.
        private static Vector2[] HeroActionCrownPixels()
        {
            return new[] { new Vector2(148f, 88f), new Vector2(148f, 88f), new Vector2(160f, 91f), new Vector2(143f, 80f), new Vector2(128f, 118f) };
        }

        private static Vector2[] MochiActionCrownPixels()
        {
            return new[] { new Vector2(155f, 79f), new Vector2(155f, 79f), new Vector2(168f, 81f), new Vector2(128f, 65f), new Vector2(128f, 101f) };
        }

        private static Vector2[] NabiActionCrownPixels()
        {
            return new[] { new Vector2(149f, 73f), new Vector2(149f, 73f), new Vector2(161f, 73f), new Vector2(138f, 63f), new Vector2(128f, 110f) };
        }

        private static Vector2[] KkamiActionCrownPixels()
        {
            return new[] { new Vector2(148f, 94f), new Vector2(148f, 94f), new Vector2(159f, 99f), new Vector2(145f, 80f), new Vector2(128f, 113f) };
        }

        private static string ActionSuffix(CatActionPose pose)
        {
            switch (pose)
            {
                case CatActionPose.RunSideA:
                    return RunSideASuffix;
                case CatActionPose.RunSideB:
                    return RunSideBSuffix;
                case CatActionPose.ShoveSide:
                    return ShoveSideSuffix;
                case CatActionPose.ShoveBack:
                    return ShoveBackSuffix;
                case CatActionPose.Tearful:
                    return TearfulSuffix;
                default:
                    throw new ArgumentOutOfRangeException(nameof(pose), pose, "그림이 없는 자세다");
            }
        }

        // 왼쪽 위에서 잰 픽셀을 발바닥 피벗에서 잰 유닛으로 바꾼다
        private static Vector2 ActionCrown(Vector2[] pixels, CatActionPose pose)
        {
            if (pose < CatActionPose.RunSideA || pose > CatActionPose.Tearful)
            {
                throw new ArgumentOutOfRangeException(nameof(pose), pose, "그림이 없는 자세다");
            }

            Vector2 pixel = pixels[(int)pose - 1];
            return new Vector2(pixel.x - CanvasPixels * 0.5f, CanvasPixels - FeetMarginPixels - pixel.y) / PixelsPerUnit;
        }

        private static void BuildActionSet(string path, Func<CatActionPose, string> spritePath, Func<CatActionPose, Vector2> crown, CatFacing tearfulFacing)
        {
            var actions = AssetDatabase.LoadAssetAtPath<CatActionSet>(path);
            if (actions == null)
            {
                actions = ScriptableObject.CreateInstance<CatActionSet>();
                AssetDatabase.CreateAsset(actions, path);
            }

            actions.SetSprites(
                LoadSprite(spritePath(CatActionPose.RunSideA)),
                LoadSprite(spritePath(CatActionPose.RunSideB)),
                LoadSprite(spritePath(CatActionPose.ShoveSide)),
                LoadSprite(spritePath(CatActionPose.ShoveBack)),
                LoadSprite(spritePath(CatActionPose.Tearful)));
            foreach (CatActionPose pose in ActionPoses())
            {
                actions.SetCrown(pose, crown(pose));
            }

            actions.SetTearfulFacing(tearfulFacing);
            EditorUtility.SetDirty(actions);
        }

        private static Vector2 RunBackCrown(CatRunBackStep step, float yFromTop)
        {
            float x = step == CatRunBackStep.Left ? RunBackLeftCrownX : RunBackRightCrownX;
            return new Vector2(x - CanvasPixels * 0.5f, CanvasPixels - FeetMarginPixels - yFromTop) / PixelsPerUnit;
        }

        private static void BuildRunBackSet(string path, Func<CatRunBackStep, string> spritePath, Func<CatRunBackStep, Vector2> crown)
        {
            var runBack = AssetDatabase.LoadAssetAtPath<CatRunBackSet>(path);
            if (runBack == null)
            {
                runBack = ScriptableObject.CreateInstance<CatRunBackSet>();
                AssetDatabase.CreateAsset(runBack, path);
            }

            runBack.Set(
                LoadSprite(spritePath(CatRunBackStep.Left)),
                LoadSprite(spritePath(CatRunBackStep.Right)),
                crown(CatRunBackStep.Left),
                crown(CatRunBackStep.Right));
            EditorUtility.SetDirty(runBack);
        }

        private static void BuildPoseSet(string path, Func<CatPose, string> spritePath, Func<CatPose, CatFacing> facing, Rect face)
        {
            var poses = AssetDatabase.LoadAssetAtPath<CatPoseSet>(path);
            if (poses == null)
            {
                poses = ScriptableObject.CreateInstance<CatPoseSet>();
                AssetDatabase.CreateAsset(poses, path);
            }

            // 들여오지 않은 PNG 는 Sprite 가 아니어서 여기서 멈춘다. 먼저 ImportSprites 를 돌린다.
            poses.SetSprites(
                LoadSprite(spritePath(CatPose.Stand)),
                LoadSprite(spritePath(CatPose.Walk)),
                LoadSprite(spritePath(CatPose.Happy)),
                LoadSprite(spritePath(CatPose.Sad)),
                LoadSprite(spritePath(CatPose.Sleep)));
            foreach (CatPose pose in Poses())
            {
                poses.SetFacing(pose, facing(pose));
            }

            poses.SetFace(face);
            EditorUtility.SetDirty(poses);
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException("[CatPoseSetBuilder] 스프라이트를 불러올 수 없다 (ImportSprites 를 먼저 돌린다): " + path);
            }

            return sprite;
        }

        // 캔버스 크기와 발바닥 줄을 본다. Art/Pipeline 의 규격이 바뀌면 여기서 잡힌다. air 는 발이 줄보다 떠 있어도 되는 픽셀이다.
        private static void CheckPixels(string path, int air)
        {
            if (!File.Exists(path))
            {
                throw Invalid(path, "파일이 없다");
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(path)))
                {
                    throw Invalid(path, "PNG 로 읽을 수 없다");
                }

                if (texture.width != CanvasPixels || texture.height != CanvasPixels)
                {
                    throw Invalid(path, "캔버스는 " + CanvasPixels + "×" + CanvasPixels + " 이어야 한다 (지금 " + texture.width + "×" + texture.height + ")");
                }

                int lowest = LowestVisibleRow(texture.GetPixels32(), texture.width);
                if (lowest < FeetMarginPixels || lowest > FeetMarginPixels + air)
                {
                    throw Invalid(path, "발바닥이 아래에서 " + FeetMarginPixels + " px 줄에 있어야 한다 (지금 " + lowest + "). postprocess.py 로 다듬었는지 본다");
                }
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static void ImportSprite(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw Invalid(path, "텍스처로 들여올 수 없다");
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.isReadable = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, (float)FeetMarginPixels / CanvasPixels);

            // 투명한 곳을 덜 그리게 외곽을 딴다.
            settings.spriteMeshType = SpriteMeshType.Tight;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static InvalidOperationException Invalid(string path, string reason)
        {
            return new InvalidOperationException("[CatPoseSetBuilder] " + path + ": " + reason);
        }
    }
}
