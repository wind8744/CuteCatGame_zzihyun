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

        /// <summary>고양이 그림을 담는 자식 오브젝트의 이름.</summary>
        internal const string SpriteChildName = "Sprite";

        private const string SpritePrefix = "SPR_Cat";
        private const string PoseSetPrefix = "SO_CatPoseSet_";
        private const string PngExtension = ".png";
        private const string AssetExtension = ".asset";

        // CatPoseSet 과 PlayerFurSettings 의 직렬화 필드 이름. 런타임의 선언과 글자 단위로 같아야 한다.
        private const string FurIdsField = "_furIds";
        private const string PoseSetsField = "_poseSets";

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
                furPoseSets.Add(BuildPoseSet(HeroPoseSetPath(furId), pose => HeroSpritePath(furId, pose)));
            }

            foreach (PlaceholderResidents.ResidentSpec spec in PlaceholderResidents.CreateSpecs())
            {
                string id = spec.Id;
                BuildPoseSet(ResidentPoseSetPath(id), pose => ResidentSpritePath(id, pose));
            }

            var settings = LoadOrCreateAsset<PlayerFurSettings>(FurSettingsPath);
            SetStringArray(settings, FurIdsField, FurIds());
            SetObjectArray(settings, PoseSetsField, furPoseSets);
        }

        /// <summary>
        /// 고양이의 몸을 붙인다: 자식 Sprite 의 SpriteRenderer, 뿌리의 CatAnimator(표준 표)·CatStateDriver·Sorting Group. 뿌리의 CatMover 가 그 그림을 뒤집는다.
        /// 트윈은 자식 그림만 움직이고, Sorting Group 이 뿌리(발바닥)의 자리로 앞뒤를 정하므로 통통 튀어도 앞뒤가 바뀌지 않는다.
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

            var spriteObject = new GameObject(SpriteChildName);
            spriteObject.transform.SetParent(root.transform, false);
            var renderer = spriteObject.AddComponent<SpriteRenderer>();
            renderer.sprite = poses.GetSprite(CatPose.Stand);
            PaintedArtRules.ApplyCharacterSorting(renderer);

            var animator = root.AddComponent<CatAnimator>();
            SetObject(animator, "_renderer", renderer);
            SetObject(animator, "_poses", poses);
            SetObject(animator, "_motion", LoadRequiredAsset<CatMotion>(StandardMotionPath));

            var driver = root.AddComponent<CatStateDriver>();
            SetObject(driver, "_animator", animator);
            SetObject(mover, "_sprite", renderer);
            return driver;
        }

        private static CatPoseSet BuildPoseSet(string path, Func<CatPose, string> spritePath)
        {
            var poses = LoadOrCreateAsset<CatPoseSet>(path);
            foreach (CatPose pose in Poses())
            {
                // 들여오지 않은 PNG 는 Sprite 가 아니어서 여기서 멈춘다. 먼저 CatGames/Setup/Build Painted Art 를 돌린다.
                SetObject(poses, FieldName(pose), LoadRequiredAsset<Sprite>(spritePath(pose)));
            }

            return poses;
        }

        // CatPoseSet 의 필드 이름: _stand, _walk, _happy, _sad, _sleep.
        private static string FieldName(CatPose pose)
        {
            string name = pose.ToString();
            return "_" + char.ToLowerInvariant(name[0]) + name.Substring(1);
        }
    }
}
