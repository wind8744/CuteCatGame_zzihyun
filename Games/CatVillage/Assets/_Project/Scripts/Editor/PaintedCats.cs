using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Cats;
using CatGames.Cats.Editor;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 고양이 자세 그림과 자세 모음은 공통 패키지(com.catgames.cats 의 CatPoseSetBuilder)에 있다 (CatMakja M1 S2 에서 옮김). 여기서는 패키지 빌더로 자세 모음을 만들고
    /// 이 게임의 것만 만든다: 플레이어의 털 색 후보(저장 파일에 들어가는 털 id)와 고양이의 몸(배율, 정렬, 애니메이터 연결).
    /// 그림은 먼저 Build Painted Art 가 들여와 있어야 한다. 플레이어 프리팹과 씬의 주민은 패키지의 자세 모음을 GUID 로 가리킨다.
    /// 같은 경로를 덮어쓰므로 두 번 돌려도 같은 에셋이다.
    /// </summary>
    internal static class PaintedCats
    {
        /// <summary>플레이어의 털 색 후보.</summary>
        internal const string FurSettingsPath = PlaceholderWorldBuilder.DataFolder + "/SO_PlayerFurSettings_Main.asset";

        /// <summary>공통 패키지의 표준 표 (CatMotionBuilder.StandardMotionPath).</summary>
        internal const string StandardMotionPath = CatMotionBuilder.StandardMotionPath;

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

        // PlayerFurSettings 의 직렬화 필드 이름. 런타임의 선언과 글자 단위로 같아야 한다.
        private const string FurIdsField = "_furIds";
        private const string PoseSetsField = "_poseSets";

        /// <summary>플레이어 그림의 자세마다 보는 옆쪽 (패키지의 표).</summary>
        internal static CatFacing HeroFacing(CatPose pose)
        {
            return CatPoseSetBuilder.HeroFacing(pose);
        }

        /// <summary>그 주민의 자세 그림이 보는 옆쪽 (패키지의 표). 모르는 주민이면 던진다.</summary>
        internal static CatFacing ResidentFacing(string residentId, CatPose pose)
        {
            return CatPoseSetBuilder.ResidentFacing(residentId, pose);
        }

        /// <summary>
        /// 털 색 후보의 id. 첫 줄이 기본이다. 저장 파일에 들어가므로 바꾸지 않는다. 패키지에 그 털의 자세 모음이 있어야 한다 (CatPoseSetBuilder.HeroFurIds).
        /// 패키지가 털을 더해도 이 게임의 후보는 여기서 고른 것뿐이다.
        /// </summary>
        internal static string[] FurIds()
        {
            return new[] { DefaultFurId, "Tuxedo", "GreyTabby" };
        }

        /// <summary>자세의 순서 (CatPose 의 번호 순서).</summary>
        internal static CatPose[] Poses()
        {
            return CatPoseSetBuilder.Poses();
        }

        /// <summary>플레이어의 그 털·자세 그림의 경로 (패키지).</summary>
        internal static string HeroSpritePath(string furId, CatPose pose)
        {
            return CatPoseSetBuilder.HeroSpritePath(furId, pose);
        }

        /// <summary>주민의 그 자세 그림의 경로 (패키지).</summary>
        internal static string ResidentSpritePath(string residentId, CatPose pose)
        {
            return CatPoseSetBuilder.ResidentSpritePath(residentId, pose);
        }

        /// <summary>플레이어의 그 털의 자세 모음 경로 (패키지).</summary>
        internal static string HeroPoseSetPath(string furId)
        {
            return CatPoseSetBuilder.HeroPoseSetPath(furId);
        }

        /// <summary>주민의 자세 모음 경로 (패키지).</summary>
        internal static string ResidentPoseSetPath(string residentId)
        {
            return CatPoseSetBuilder.ResidentPoseSetPath(residentId);
        }

        /// <summary>자세 모음(패키지 빌더)과 털 색 후보를 만든다.</summary>
        internal static void Build()
        {
            LoadRequiredAsset<CatMotion>(StandardMotionPath);
            CatPoseSetBuilder.BuildPoseSets();

            var furPoseSets = new List<Object>();
            foreach (string furId in FurIds())
            {
                furPoseSets.Add(LoadRequiredAsset<CatPoseSet>(HeroPoseSetPath(furId)));
            }

            foreach (PlaceholderResidents.ResidentSpec spec in PlaceholderResidents.CreateSpecs())
            {
                // 씬의 주민이 가리키는 자세 모음이 패키지에 있는지 여기서 먼저 본다.
                LoadRequiredAsset<CatPoseSet>(ResidentPoseSetPath(spec.Id));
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
    }
}
