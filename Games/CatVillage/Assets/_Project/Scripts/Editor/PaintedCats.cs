using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 새 고양이 그림(Art/Painted/Cats, M10b S3)의 자세 모음과 플레이어의 털 색 후보를 만든다.
    /// 그림은 먼저 Build Painted Art 로 들여와 있어야 한다. 플레이어 프리팹과 씬의 주민은 여기의 에셋을 가리킨다.
    /// 같은 경로를 덮어쓰므로 두 번 돌려도 같은 에셋이다.
    /// </summary>
    internal static class PaintedCats
    {
        /// <summary>고양이 그림의 폴더. 고양이마다 하위 폴더 하나 (Hero, Mochi, Nabi, Kkami).</summary>
        internal const string CatsFolder = PaintedArtBuilder.PaintedFolder + "/Cats";

        /// <summary>자세 모음 에셋의 폴더.</summary>
        internal const string PoseSetsFolder = PlaceholderWorldBuilder.DataFolder + "/Cats";

        /// <summary>플레이어의 털 색 후보.</summary>
        internal const string FurSettingsPath = PlaceholderWorldBuilder.DataFolder + "/SO_PlayerFurSettings_Main.asset";

        /// <summary>공통 패키지의 표준 표 (CatMotionBuilder.StandardMotionPath 와 같은 글자다).</summary>
        internal const string StandardMotionPath = "Packages/com.catgames.cats/Runtime/Animation/SO_CatMotion_Standard.asset";

        /// <summary>플레이어 고양이의 그림 이름 (SPR_CatHero_…). 로스터의 고양이가 아니라 SO_Cat 이 없다.</summary>
        internal const string HeroName = "Hero";

        /// <summary>기본 털. 새 게임과 털 색이 없는 옛 저장이 이 털이다.</summary>
        internal const string DefaultFurId = "CheeseTabby";

        /// <summary>고양이 그림을 담는 오브젝트의 이름 (몸 BodyChildName 의 자식).</summary>
        internal const string SpriteChildName = "Sprite";

        /// <summary>고양이의 크기를 정하는 자식 오브젝트의 이름. 뿌리와 그림 사이에 있고 BodyScale 로 줄인다.</summary>
        internal const string BodyChildName = "Body";

        /// <summary>
        /// 몸(Body)의 배율. 고양이의 크기는 여기 한 곳에서 정한다. 사용자 결정 F (2026-12-13, M10b S4e): 1.6 칸이던 고양이가 세상에 비해 커 보여 0.6 칸으로 줄였고,
        /// 지도를 넓힌 뒤(S4i) 조금 작아 보여 0.7 칸으로 키웠다. 그림 속 고양이(서 있는 자세, 발바닥 줄에서 귀 끝까지 160 px = 1.6 칸)를
        /// 0.7 칸으로 줄인다 (0.7 / 1.6 = 0.4375).
        /// 그림(256², 100 PPU)은 그대로다. 트윈은 그 아래의 그림에 걸리므로 함께 줄어든다.
        /// </summary>
        internal const float BodyScale = 0.4375f;

        private const string SpritePrefix = "SPR_Cat";
        private const string PoseSetPrefix = "SO_CatPoseSet_";
        private const string PngExtension = ".png";
        private const string AssetExtension = ".asset";

        // CatPoseSet 과 PlayerFurSettings 의 직렬화 필드 이름. 런타임의 선언과 글자 단위로 같아야 한다.
        private const string FurIdsField = "_furIds";
        private const string PoseSetsField = "_poseSets";
        private const string FaceField = "_face";
        private const string FacingFieldSuffix = "Facing";

        // 선 자세 그림(256 px)에서 머리를 감싸는 정사각형: 가운데(위에서 잰 픽셀)와 한 변. 동그란 얼굴(지도)이 이 칸을 자른다.
        // 그림을 보고 잰 값이다 (M10c S6): 귀 끝과 뺨이 동그라미 안에 들고 몸통은 거의 들지 않는다. 털 셋은 같은 그림이라 같은 값이다.
        private const float StandSpriteSize = 256f;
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

        /// <summary>
        /// 플레이어 그림(털 셋이 같은 그림)의 자세마다 그림 속 고양이가 보는 옆쪽 (머리 쪽, 꼬리의 반대). 그림을 보고 정했다 (M10d S3b):
        /// 걷기만 오른쪽을 보고(꼬리 왼쪽), 선·기쁨·시무룩은 꼬리가 그림 오른쪽에 나와 왼쪽을 보고, 잠은 머리가 왼쪽이다.
        /// 이 값이 틀리면 오른쪽을 보고 선 고양이가 대상 쪽으로 꼬리를 내밀어 등을 돌린 것처럼 읽힌다.
        /// </summary>
        internal static CatFacing HeroFacing(CatPose pose)
        {
            return pose == CatPose.Walk ? CatFacing.Right : CatFacing.Left;
        }

        /// <summary>
        /// 그 주민의 자세 그림이 보는 옆쪽. 그림을 보고 정했다 (M10d S3b): 모찌·나비·까미는 앉은 그림의 꼬리가 왼쪽이라 오른쪽을 보고, 잠만 머리가 왼쪽이다.
        /// 나비의 시무룩(꼬리가 몸을 한 바퀴 감음)은 어느 쪽으로도 읽혀 기본(오른쪽)으로 둔다.
        /// </summary>
        internal static CatFacing ResidentFacing(string residentId, CatPose pose)
        {
            switch (residentId)
            {
                case "Mochi":
                case "Nabi":
                case "Kkami":
                    return pose == CatPose.Sleep ? CatFacing.Left : CatFacing.Right;
                default:
                    throw new InvalidOperationException("[PaintedCats] 그림이 보는 쪽을 모르는 주민이다: " + residentId);
            }
        }

        /// <summary>털 색 후보의 id. 첫 줄이 기본이다. 저장 파일에 들어가므로 바꾸지 않는다.</summary>
        internal static string[] FurIds()
        {
            return new[] { DefaultFurId, "Tuxedo", "GreyTabby" };
        }

        /// <summary>자세의 순서 (CatPose 의 번호 순서).</summary>
        internal static CatPose[] Poses()
        {
            return new[] { CatPose.Stand, CatPose.Walk, CatPose.Happy, CatPose.Sad, CatPose.Sleep };
        }

        /// <summary>플레이어의 그 털·자세 그림의 경로.</summary>
        internal static string HeroSpritePath(string furId, CatPose pose)
        {
            return CatsFolder + "/" + HeroName + "/" + SpritePrefix + HeroName + "_" + furId + "_" + pose + PngExtension;
        }

        /// <summary>주민의 그 자세 그림의 경로.</summary>
        internal static string ResidentSpritePath(string residentId, CatPose pose)
        {
            return CatsFolder + "/" + residentId + "/" + SpritePrefix + residentId + "_" + pose + PngExtension;
        }

        /// <summary>플레이어의 그 털의 자세 모음 경로.</summary>
        internal static string HeroPoseSetPath(string furId)
        {
            return PoseSetsFolder + "/" + PoseSetPrefix + HeroName + furId + AssetExtension;
        }

        /// <summary>주민의 자세 모음 경로.</summary>
        internal static string ResidentPoseSetPath(string residentId)
        {
            return PoseSetsFolder + "/" + PoseSetPrefix + residentId + AssetExtension;
        }

        /// <summary>목록(PaintedArt.json)에 들어가야 하는 고양이 그림의 경로 전부. 플레이어의 털마다, 주민마다 자세 다섯.</summary>
        internal static List<string> AllSpritePaths()
        {
            var paths = new List<string>();
            foreach (string furId in FurIds())
            {
                foreach (CatPose pose in Poses())
                {
                    paths.Add(HeroSpritePath(furId, pose));
                }
            }

            foreach (PlaceholderResidents.ResidentSpec spec in PlaceholderResidents.CreateSpecs())
            {
                foreach (CatPose pose in Poses())
                {
                    paths.Add(ResidentSpritePath(spec.Id, pose));
                }
            }

            return paths;
        }

        /// <summary>자세 모음(털 셋, 주민 셋)과 털 색 후보를 만든다.</summary>
        internal static void Build()
        {
            EnsureFolder(PoseSetsFolder);
            LoadRequiredAsset<CatMotion>(StandardMotionPath);

            var furPoseSets = new List<Object>();
            foreach (string furId in FurIds())
            {
                CatPoseSet poses = BuildPoseSet(HeroPoseSetPath(furId), pose => HeroSpritePath(furId, pose), HeroFacing);
                SetRect(poses, FaceField, FaceRect(HeroFaceX, HeroFaceY, HeroFaceSize));
                furPoseSets.Add(poses);
            }

            foreach (PlaceholderResidents.ResidentSpec spec in PlaceholderResidents.CreateSpecs())
            {
                string id = spec.Id;
                CatPoseSet poses = BuildPoseSet(ResidentPoseSetPath(id), pose => ResidentSpritePath(id, pose), pose => ResidentFacing(id, pose));
                SetRect(poses, FaceField, ResidentFace(id));
            }

            var settings = LoadOrCreateAsset<PlayerFurSettings>(FurSettingsPath);
            SetStringArray(settings, FurIdsField, FurIds());
            SetObjectArray(settings, PoseSetsField, furPoseSets);
        }

        /// <summary>
        /// 고양이의 몸을 붙인다: 뿌리 → Body(BodyScale 배) → Sprite 의 SpriteRenderer, 뿌리의 CatAnimator(표준 표)·CatStateDriver·Sorting Group. 뿌리의 CatMover 가 CatAnimator 에 볼 쪽을 알린다.
        /// 트윈은 Sprite 만 움직이고(Body 의 단위라 고양이의 키에 비례한다), Sorting Group 이 뿌리(발바닥)의 자리로 앞뒤를 정하므로 통통 튀어도 앞뒤가 바뀌지 않는다.
        /// 에셋 참조는 부르는 쪽이 지금 열린 씬에서 불러온 것을 넘긴다.
        /// </summary>
        internal static CatStateDriver AddCatBody(GameObject root, CatPoseSet poses)
        {
            var mover = root.GetComponent<CatMover>();
            if (mover == null)
            {
                throw new InvalidOperationException(root.name + " 에 CatMover 가 없다");
            }

            var group = root.AddComponent<SortingGroup>();
            group.sortingOrder = PaintedArtRules.CharacterSortingOrder;

            // 크기는 Body 에 둔다. CatAnimator 가 Sprite 의 배율을 매 프레임 트윈으로 덮어쓰므로 그림에는 둘 수 없다.
            var body = new GameObject(BodyChildName);
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(BodyScale, BodyScale, 1f);

            var spriteObject = new GameObject(SpriteChildName);
            spriteObject.transform.SetParent(body.transform, false);
            var renderer = spriteObject.AddComponent<SpriteRenderer>();
            renderer.sprite = poses.GetSprite(CatPose.Stand);
            PaintedArtRules.ApplyCharacterSorting(renderer);

            var animator = root.AddComponent<CatAnimator>();
            SetObject(animator, "_renderer", renderer);
            SetObject(animator, "_poses", poses);
            SetObject(animator, "_motion", LoadRequiredAsset<CatMotion>(StandardMotionPath));

            var driver = root.AddComponent<CatStateDriver>();
            SetObject(driver, "_animator", animator);
            SetObject(mover, "_animator", animator);
            return driver;
        }

        /// <summary>그 주민의 선 자세 그림에서 머리를 감싸는 사각형 (그림에 대한 비율, 원점 왼쪽 아래). 모르는 주민이면 던진다.</summary>
        internal static Rect ResidentFace(string residentId)
        {
            switch (residentId)
            {
                case "Mochi":
                    return FaceRect(MochiFaceX, MochiFaceY, MochiFaceSize);
                case "Nabi":
                    return FaceRect(NabiFaceX, NabiFaceY, NabiFaceSize);
                case "Kkami":
                    return FaceRect(KkamiFaceX, KkamiFaceY, KkamiFaceSize);
                default:
                    throw new InvalidOperationException("[PaintedCats] 머리의 자리를 모르는 주민이다: " + residentId);
            }
        }

        // 위에서 잰 픽셀의 가운데와 한 변을 그림에 대한 비율(원점 왼쪽 아래)로 바꾼다.
        private static Rect FaceRect(float centerX, float centerYFromTop, float size)
        {
            float half = size * 0.5f;
            return new Rect(
                (centerX - half) / StandSpriteSize,
                1f - (centerYFromTop + half) / StandSpriteSize,
                size / StandSpriteSize,
                size / StandSpriteSize);
        }

        private static CatPoseSet BuildPoseSet(string path, Func<CatPose, string> spritePath, Func<CatPose, CatFacing> facing)
        {
            var poses = LoadOrCreateAsset<CatPoseSet>(path);
            foreach (CatPose pose in Poses())
            {
                // 들여오지 않은 PNG 는 Sprite 가 아니어서 여기서 멈춘다. 먼저 CatGames/Setup/Build Painted Art 를 돌린다.
                SetObject(poses, FieldName(pose), LoadRequiredAsset<Sprite>(spritePath(pose)));
                SetEnumIndex(poses, FieldName(pose) + FacingFieldSuffix, (int)facing(pose));
            }

            return poses;
        }

        // CatPoseSet 의 필드 이름: _stand, _walk, _happy, _sad, _sleep (보는 쪽은 뒤에 Facing).
        private static string FieldName(CatPose pose)
        {
            string name = pose.ToString();
            return "_" + char.ToLowerInvariant(name[0]) + name.Substring(1);
        }
    }
}
