using System;
using UnityEngine;
using CatGames.Cats;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 목장 동물과 애완동물의 화풍 그림 (Art/Painted/Creatures, M11c S20) 을 게임의 것으로 조립하는 곳: 그림의 경로, 크기와 자리의 수, 자세 모음.
    /// 그림은 Art/Pipeline 의 make_creatures.py 가 고양이와 같은 규격 (256², 발 피벗) 으로 내고 먼저 Build Painted Art 가 들여와 있어야 한다.
    /// 종마다 선 그림·기쁨·시무룩 세 장이고 몸은 같고 눈만 다르다. 모두 오른쪽을 본다.
    /// 고양이의 자세 모음 (CatPoseSet) 과 같은 꼴로 묶어 두어 CatAnimator 가 그대로 읽는다 (안 그린 걷기와 잠은 선 그림이다).
    /// 공통 패키지에 올리지 않는다: 이 동물들은 이 게임의 것이고 저장소의 공통 자산은 고양이다 (설계 B2.3).
    /// 16 px 임시 그림 (PlaceholderRanch, PlaceholderPets 가 그린다) 은 남아 있고 아무도 가리키지 않는다.
    /// 같은 경로를 덮어쓰므로 두 번 돌려도 같은 에셋이다.
    /// </summary>
    internal static class PaintedCreatures
    {
        /// <summary>그림의 폴더. Art/Pipeline/make_creatures.py 가 쓴다.</summary>
        internal const string Folder = PaintedArtBuilder.PaintedFolder + "/Creatures";

        /// <summary>그림을 담는 아틀라스 (PaintedArt.json 의 _atlas). 고양이의 ATL_Characters 와 같은 압축이다 (캐릭터, ASTC 4×4).</summary>
        internal const string AtlasName = "ATL_Creatures";

        /// <summary>
        /// 그림의 배율. 고양이의 몸과 같다: 크기는 캔버스 안의 몸 크기로 정하고 모두 같은 배율로 놓아야 겉선의 굵기 (화면에서 게임 px 1.5 쯤) 와 텍셀 밀도가 고양이와 같다.
        /// </summary>
        internal const float BodyScale = PaintedCats.BodyScale;

        /// <summary>
        /// 발이 칸의 아랫변에서 올라온 높이 (칸). 몸이 칸의 가운데쯤에 와서 칸에 놓인 것으로 읽히고, 옆 칸에 선 고양이 (발이 칸의 가운데) 보다 조금 앞에 선다.
        /// 크기를 정한 시안 (M11b S9, decisions §9 181) 이 이 자리로 그렸다.
        /// </summary>
        internal const float FeetLift = 0.25f;

        /// <summary>머리 위 표시의 발 (그림의 맨 아래) 이 머리 끝에서 뜨는 높이 (칸).</summary>
        internal const float MarkLift = 0.04f;

        /// <summary>오늘 돌본 동물의 머리 위 표시.</summary>
        internal const string HeartMarkPath = MarkPrefix + "Heart" + PngExtension;

        /// <summary>삐친 애완동물의 머리 위 표시.</summary>
        internal const string SulkMarkPath = MarkPrefix + "Sulk" + PngExtension;

        /// <summary>오늘 먹은 애완동물의 머리 위 표시.</summary>
        internal const string FedMarkPath = MarkPrefix + "Fed" + PngExtension;

        // 표시는 땅에 놓이는 달걀·우유와 같은 규격 (발 피벗, 1 배) 이고 같은 폴더·아틀라스에 있다.
        private const string MarkPrefix = PaintedRegions.VillageFolder + "/SPR_Mark_";
        private const string AnimalPrefix = "Animal";
        private const string PetPrefix = "Pet";
        private const string SpritePrefix = "/SPR_";
        private const string PortraitSuffix = "_Portrait";
        private const string PoseSetPrefix = "/SO_CatPoseSet_";
        private const string PngExtension = ".png";
        private const string AssetExtension = ".asset";

        /// <summary>그린 자세. 나머지 (걷기, 잠) 는 선 그림으로 채운다.</summary>
        internal static CatPose[] DrawnPoses()
        {
            return new[] { CatPose.Stand, CatPose.Happy, CatPose.Sad };
        }

        /// <summary>그림이 보는 옆쪽. 다듬은 그림은 모두 오른쪽을 본다 (make_creatures.py 가 원본을 뒤집어 맞춘다).</summary>
        internal static CatFacing Facing(CatPose pose)
        {
            return CatFacing.Right;
        }

        /// <summary>목장 동물의 그 자세 그림. 안 그린 자세는 선 그림이다.</summary>
        internal static string AnimalSpritePath(string animalId, CatPose pose)
        {
            return SpritePath(AnimalPrefix + animalId, pose);
        }

        /// <summary>애완동물의 그 자세 그림. 안 그린 자세는 선 그림이다.</summary>
        internal static string PetSpritePath(string petId, CatPose pose)
        {
            return SpritePath(PetPrefix + petId, pose);
        }

        /// <summary>애완동물의 UI 그림 (도감의 칸). 아이콘의 규격이다 (128², 가운데 피벗).</summary>
        internal static string PetPortraitPath(string petId)
        {
            return Folder + SpritePrefix + PetPrefix + petId + PortraitSuffix + PngExtension;
        }

        /// <summary>목장 동물의 자세 모음.</summary>
        internal static string AnimalPoseSetPath(string animalId)
        {
            return PlaceholderWorldBuilder.DataFolder + PoseSetPrefix + AnimalPrefix + animalId + AssetExtension;
        }

        /// <summary>애완동물의 자세 모음.</summary>
        internal static string PetPoseSetPath(string petId)
        {
            return PlaceholderWorldBuilder.DataFolder + PoseSetPrefix + PetPrefix + petId + AssetExtension;
        }

        /// <summary>동물 둘과 애완동물 셋의 자세 모음을 만든다. 종의 에셋 (SO_Animal_*, SO_Pet_*) 이 가리키므로 그보다 먼저 만든다.</summary>
        internal static void Build()
        {
            foreach (PlaceholderRanch.AnimalSpec animal in PlaceholderRanch.CreateAnimals())
            {
                BuildPoseSet(AnimalPoseSetPath(animal.Id), AnimalPrefix + animal.Id);
            }

            foreach (PlaceholderPets.PetSpec pet in PlaceholderPets.CreateSpecs())
            {
                BuildPoseSet(PetPoseSetPath(pet.Id), PetPrefix + pet.Id);
            }
        }

        private static string SpritePath(string subject, CatPose pose)
        {
            CatPose drawn = Array.IndexOf(DrawnPoses(), pose) >= 0 ? pose : CatPose.Stand;
            return Folder + SpritePrefix + subject + "_" + drawn + PngExtension;
        }

        // CatPoseSet 의 직렬화 필드 이름 (공통 패키지의 선언과 글자 단위로 같아야 한다). 패키지의 넣는 메서드는 패키지 빌더만 쓸 수 있다.
        private static void BuildPoseSet(string path, string subject)
        {
            var poses = LoadOrCreateAsset<CatPoseSet>(path);
            foreach (CatPose pose in (CatPose[])Enum.GetValues(typeof(CatPose)))
            {
                string field = "_" + char.ToLowerInvariant(pose.ToString()[0]) + pose.ToString().Substring(1);
                SetObject(poses, field, LoadRequiredAsset<Sprite>(SpritePath(subject, pose)));
                SetEnumIndex(poses, field + "Facing", (int)Facing(pose));
            }

            // 동그란 얼굴 그림은 쓰지 않는다. 그림 전체로 둔다 (CatPoseSet 의 기본값).
            SetRect(poses, "_face", new Rect(0f, 0f, 1f, 1f));
            if (!poses.IsComplete)
            {
                throw new InvalidOperationException("자세 모음에 빈 자세가 있다: " + path);
            }
        }
    }
}
