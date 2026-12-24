using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CatGames.Cats;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 목장 동물과 애완동물의 화풍 그림 (Art/Painted/Creatures, M11c S20) 을 게임의 것으로 조립하는 곳: 그림의 경로, 크기와 자리의 수, 자세 모음.
    /// 그림은 Art/Pipeline 의 make_creatures.py 가 고양이와 같은 규격 (256², 발 피벗) 으로 내고 먼저 Build Painted Art 가 들여와 있어야 한다.
    /// 종마다 선 그림·기쁨·시무룩 세 장이고 몸은 같고 눈만 다르다. 모두 오른쪽을 본다.
    /// 고양이의 자세 모음 (CatPoseSet) 과 같은 꼴로 묶어 두어 CatAnimator 가 그대로 읽는다 (안 그린 걷기와 잠은 선 그림이다).
    /// 공통 패키지에 올리지 않는다: 이 동물들은 이 게임의 것이고 저장소의 공통 자산은 고양이다 (설계 B2.3).
    /// 움직임 (M11c S21) 도 여기서 만든다: 동물용 움직임 표 (SO_CatMotion_Creature), 꼼지락·반응·말풍선의 값 (SO_CreatureFeelSettings_Main), 그리고 몸의 조립 (AddBody).
    /// 아래의 표와 상수가 값의 원본이다: 고칠 때는 에셋이 아니라 여기를 고치고 다시 돌린다.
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

        /// <summary>오늘 돌본 동물과 오늘 먹은 애완동물의 머리 위에 머무는 작은 하트 (M11c S22b: 먹은 표시였던 노란 그릇은 먹을 것을 달라는 말로 읽혔다).</summary>
        internal const string HeartMarkPath = MarkPrefix + "Heart" + PngExtension;

        /// <summary>떠오르는 하트. 머무는 하트와 같은 꼴이고 더 크다 (반응이 표시보다 눈에 띈다).</summary>
        internal const string HeartPopPath = MarkPrefix + "HeartPop" + PngExtension;

        /// <summary>삐친 애완동물의 머리 위 표시: 빈 밥그릇. 동작 버튼의 딱지 (UiKit.ActionBowl) 와 같은 그릇이다.</summary>
        internal const string SulkMarkPath = MarkPrefix + "Sulk" + PngExtension;

        /// <summary>먹이 말풍선의 빈 풍선 (꼬리 끝이 발 피벗). 게임이 그 안에 먹이의 작은 그림 (FoodPicturePath) 을 놓는다.</summary>
        internal const string BubbleMarkPath = MarkPrefix + "Bubble" + PngExtension;

        /// <summary>동물용 움직임 표. 고양이의 표준 표와 같은 꼴이고 값만 작은 몸에 맞췄다.</summary>
        internal const string MotionPath = PlaceholderWorldBuilder.DataFolder + "/SO_CatMotion_Creature.asset";

        /// <summary>꼼지락·반응·말풍선의 값.</summary>
        internal const string FeelSettingsPath = PlaceholderWorldBuilder.DataFolder + "/SO_CreatureFeelSettings_Main.asset";

        /// <summary>몸의 틀 (크기와 발의 자리) 의 이름. 그 아래에 그림이 있다.</summary>
        internal const string BodyFrameName = "Body";

        /// <summary>먹이 말풍선의 오브젝트와 그 자식의 이름.</summary>
        internal const string BubbleObjectName = "PetFoodBubble";
        internal const string BubblePictureName = "Bubble";
        internal const string BubbleIconName = "Icon";

        /// <summary>말풍선은 머리 위의 표시 (11) 보다 위에, 그 속의 아이콘은 그 위에 그린다.</summary>
        internal const int BubbleSortingOrder = 12;

        /// <summary>떠오르는 하트 (M11c S22) 의 오브젝트와 그 렌더러의 이름. 말풍선과 그 속의 아이콘 (13) 위에 그린다.</summary>
        internal const string HeartsObjectName = "HeartPops";
        internal const string HeartNamePrefix = "Heart";
        internal const int HeartPopSortingOrder = BubbleSortingOrder + 2;

        // 하트의 풀: 친구가 된 순간 (다섯) 에 쓰다듬기나 좋아하는 먹이 (셋) 가 겹쳐도 남는다.
        private const int HeartPoolSize = 10;

        // 꼼지락 (높이는 그림의 단위: 1 이 BodyScale 칸). 화면을 보고 정한 값이다 (M11c S21 의 연속 캡처).
        private const float PhaseSpanSeconds = 4f;
        private const float FidgetMinSeconds = 2.5f;
        private const float FidgetMaxSeconds = 6.5f;
        private const float NodDegrees = 9f;
        private const float NodSeconds = 0.45f;
        private const float HopLift = 0.1f;
        private const float HopSeconds = 0.3f;
        private const float TurnChance = 0.3f;

        // 동작 버튼의 대상이 된 순간의 반응. 같은 종은 PerkCooldownSeconds 안에 다시 튀지 않는다.
        private const float PerkLift = 0.14f;
        private const float PerkDegrees = 8f;
        private const float PerkSeconds = 0.4f;
        private const float PerkCooldownSeconds = 4f;

        // 고개 젓기 (안 먹는 것), "집에 두기" 를 받지 않는 시간, 걷는 그림을 이어 가는 시간.
        private const float ShakeDegrees = 12f;
        private const float ShakeSeconds = 0.13f;
        private const int ShakeSwings = 4;
        private const float KeepHomeGuardSeconds = 1f;
        private const float WalkGraceSeconds = 0.2f;

        // 집에서의 반김. 고개 들기보다 높고 쓰다듬기의 기쁨보다 작다 (얼굴은 그대로다).
        private const int GreetMinHearts = 3;
        private const float GreetDelaySeconds = 0.2f;
        private const float GreetStaggerSeconds = 0.15f;
        private const float GreetLift = 0.18f;
        private const float GreetSeconds = 0.36f;

        // 떠오르는 하트 (칸).
        private const float HeartRise = 0.5f;
        private const float HeartSeconds = 0.9f;
        private const float HeartStaggerSeconds = 0.16f;
        private const float HeartSpread = 0.55f;
        private const float HeartUpScale = 1.4f;
        private const int FavoriteHearts = 3;
        private const int BefriendHearts = 5;

        // 큰 기쁨 (좋아하는 먹이, 하트 오름, 친구가 됨) 의 길이: 세 번 뛰는 시간이다. 집으로 가는 새 친구는 그 뒤에 달린다 (칸).
        private const float CheerHopsPerSecond = 2.5f;
        private const float BigCheerSeconds = 3f / CheerHopsPerSecond;
        private const float LeaveDistance = 2.5f;
        private const float LeaveRunSeconds = 0.75f;

        // 방금 먹은 동반의 머리 위에 하트가 머무는 시간 (M11c S22b).
        private const float CompanionFedSeconds = 2.5f;

        // 말풍선 (칸). 꼬리 끝이 머리 위 5 px 에 온다. 먹이 그림의 자리는 make_creatures.py 의 mark_bubble 과 맞춘다 (몸통의 가운데가 꼬리 끝에서 28 px).
        private const float BubbleGap = 0.05f;
        private const float BubbleIconLift = 0.28f;
        private const float BubblePopSeconds = 0.18f;

        // 표시는 땅에 놓이는 달걀·우유와 같은 규격 (발 피벗, 1 배) 이고 같은 폴더·아틀라스에 있다.
        private const string MarkPrefix = PaintedRegions.VillageFolder + "/SPR_Mark_";
        private const string FoodPrefix = PaintedRegions.VillageFolder + "/SPR_Food_";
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

        /// <summary>말풍선에 담기는 그 먹이의 작은 그림. 아이콘을 줄인 것이 아니라 그 크기로 따로 그린 것이다 (make_icons.py 의 BITES).</summary>
        internal static string FoodPicturePath(string foodId)
        {
            return FoodPrefix + foodId + PngExtension;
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

            BuildMotion();
            BuildFeelSettings();
        }

        /// <summary>
        /// 동물용 움직임 표. 상태의 번호 순서다 (고양이의 표준 표와 같은 꼴). 몸이 고양이의 반쯤이라 숨과 걸음을 조금 크고 빠르게 했다.
        /// 가만히·걷기·기쁨·슬픔은 제 뜻이고, 동물이 제 뜻으로 쓰지 않는 달리기·점프·떨어지기·착지의 자리에는 반응을 담았다 (CreatureBody 의 LeaveState, BigCheerState, BefriendState, PatState).
        /// 크기의 순서 (M11c S22): 꼼지락 0.1 < 고개 들기 0.14 < 쓰다듬기 0.18 한 번 < 먹이 0.2 두 번 < 큰 기쁨 0.24 세 번 < 친구가 됨 0.32 세 번. 잠과 다침은 쓰지 않는다 (표준 표의 값 그대로다).
        /// </summary>
        internal static CatStateMotion[] CreateMotionStates()
        {
            return new[]
            {
                // 가만히: 작은 몸이 눈에 띄게 숨 쉰다 (고양이보다 조금 크고 빠르다).
                new CatStateMotion(CatAnimState.Idle, CatPose.Stand, breath: 0.04f, breathsPerSecond: 0.55f),

                // 걷기 (따라오는 애완동물): 종종걸음으로 낮고 빠르게 튄다.
                new CatStateMotion(CatAnimState.Walk, CatPose.Walk, hopHeight: 0.09f, hopsPerSecond: 5f, squash: 0.08f),

                // 집으로 달려가는 새 친구: 기쁜 얼굴로 걷기보다 높이 튄다.
                new CatStateMotion(CreatureBody.LeaveState, CatPose.Happy, hopHeight: 0.16f, hopsPerSecond: 5f, squash: 0.1f),

                // 큰 기쁨 (좋아하는 먹이, 하트가 올랐다) 과 친구가 된 기쁨: 세 번 뛴다. 세 번째 착지에서 끝난다.
                new CatStateMotion(
                    CreatureBody.BigCheerState, CatPose.Happy, hopHeight: 0.24f, hopsPerSecond: CheerHopsPerSecond, squash: 0.1f, onceSeconds: BigCheerSeconds),
                new CatStateMotion(
                    CreatureBody.BefriendState, CatPose.Happy, hopHeight: 0.32f, hopsPerSecond: CheerHopsPerSecond, squash: 0.12f, onceSeconds: BigCheerSeconds),

                // 쓰다듬기: 기쁜 얼굴로 한 번 튄다.
                new CatStateMotion(CreatureBody.PatState, CatPose.Happy, hopHeight: 0.18f, hopsPerSecond: 2f, squash: 0.08f, onceSeconds: 0.5f),

                // 기쁨 (돌봄, 먹이): 제자리에서 두 번 뛴다 (한 번만 그리면 두 번째 착지에서 끝난다).
                new CatStateMotion(CatAnimState.Happy, CatPose.Happy, hopHeight: 0.2f, hopsPerSecond: CheerHopsPerSecond, squash: 0.1f, onceSeconds: 0.8f),

                // 슬픔 (삐친 애완동물): 얕게 숨쉬고 천천히 흔들린다.
                new CatStateMotion(CatAnimState.Sad, CatPose.Sad, breath: 0.015f, breathsPerSecond: 0.3f, swayDegrees: 2f, swaysPerSecond: 0.25f),
                new CatStateMotion(CatAnimState.Sleep, CatPose.Sleep, breath: 0.035f, breathsPerSecond: 0.25f),
                new CatStateMotion(CatAnimState.Hurt, CatPose.Sad, shake: 0.05f, shakesPerSecond: 12f, onceSeconds: 0.4f, fadesOut: true),
            };
        }

        /// <summary>
        /// 동물 하나의 몸을 뿌리 아래에 조립한다: 틀 (크기와 발의 자리) → 그림. 뿌리에 CatAnimator, 그림에 CreatureBody 가 붙는다.
        /// 크기는 틀에 둔다 (CatAnimator 가 그림의 배율을 매 프레임 트윈으로 덮어쓴다). 그림은 주민과 같은 캐릭터의 정렬이다.
        /// 고양이와 달리 뿌리에 Sorting Group 을 두지 않는다: 묶으면 머리 위의 표시가 몸과 한 덩어리로 앞 칸의 고양이에 가린다. 통통 튀는 높이가 0.15 칸을 넘지 않아 그림의 발로 앞뒤를 가려도 이웃 칸과 바뀌지 않는다.
        /// poses 는 켜지기 전의 것이고 주인이 놓을 때 종의 것으로 바꾼다. view 는 월드를 비추는 카메라다 (그 밖에서는 트윈이 쉰다).
        /// seed 는 숨의 박자와 꼼지락의 때를 가른다. turns 면 혼자 돌아보기도 한다.
        /// </summary>
        internal static CreatureBody AddBody(GameObject root, string spriteName, CatPoseSet poses, Camera view, int seed, bool turns)
        {
            var frame = new GameObject(BodyFrameName);
            frame.transform.SetParent(root.transform, false);
            frame.transform.localScale = new Vector3(BodyScale, BodyScale, 1f);
            frame.transform.localPosition = new Vector3(0f, FeetLift - 0.5f, 0f);

            var spriteObject = new GameObject(spriteName);
            spriteObject.transform.SetParent(frame.transform, false);
            var renderer = spriteObject.AddComponent<SpriteRenderer>();
            PaintedArtRules.ApplyCharacterSorting(renderer);

            var animator = root.AddComponent<CatAnimator>();
            SetObject(animator, "_renderer", renderer);
            SetObject(animator, "_poses", poses);
            SetObject(animator, "_motion", LoadRequiredAsset<CatMotion>(MotionPath));

            var body = spriteObject.AddComponent<CreatureBody>();
            SetObject(body, "_animator", animator);
            SetObject(body, "_feel", LoadRequiredAsset<CreatureFeelSettings>(FeelSettingsPath));
            SetObject(body, "_view", view);
            SetInt(body, "_seed", seed);
            SetBool(body, "_turns", turns);
            return body;
        }

        /// <summary>
        /// 머리 위의 표시 (하트, 빈 밥그릇) 를 그림의 자식으로 놓는다: 몸이 튀면 함께 튄다. 틀의 배율을 되돌려 화면에서는 1 배다. 자리는 주인이 놓을 때 정한다.
        /// </summary>
        internal static void AttachMark(CreatureBody body, Transform mark)
        {
            mark.SetParent(body.transform, false);
            mark.localScale = new Vector3(1f / BodyScale, 1f / BodyScale, 1f);
        }

        /// <summary>먹이 말풍선을 만든다. 빈 풍선과 그 속의 아이콘은 꺼진 채이고 PetFoodBubble 이 LateUpdate 에 놓는다.</summary>
        internal static PetFoodBubble CreateBubble(Transform parent, PlayerController player, WorldController world, PetController pets)
        {
            var bubbleObject = new GameObject(BubbleObjectName);
            bubbleObject.transform.SetParent(parent, false);
            var bubble = bubbleObject.AddComponent<PetFoodBubble>();

            var pictureObject = new GameObject(BubblePictureName);
            pictureObject.transform.SetParent(bubbleObject.transform, false);
            var picture = pictureObject.AddComponent<SpriteRenderer>();
            picture.sprite = LoadRequiredAsset<Sprite>(BubbleMarkPath);
            picture.sortingOrder = BubbleSortingOrder;
            picture.enabled = false;

            var iconObject = new GameObject(BubbleIconName);
            iconObject.transform.SetParent(bubbleObject.transform, false);
            var icon = iconObject.AddComponent<SpriteRenderer>();
            icon.sortingOrder = BubbleSortingOrder + 1;
            icon.enabled = false;

            SetObject(bubble, "_player", player);
            SetObject(bubble, "_world", world);
            SetObject(bubble, "_pets", pets);
            SetObject(bubble, "_feel", LoadRequiredAsset<CreatureFeelSettings>(FeelSettingsPath));
            SetObject(bubble, "_bubble", picture);
            SetObject(bubble, "_icon", icon);
            return bubble;
        }

        /// <summary>떠오르는 하트의 풀을 만든다. 렌더러는 꺼진 채이고 HeartPops 가 켠다. 그림은 머무는 하트 표시와 같은 꼴의 더 큰 것이다.</summary>
        internal static HeartPops CreateHearts(Transform parent)
        {
            var heartsObject = new GameObject(HeartsObjectName);
            heartsObject.transform.SetParent(parent, false);
            var hearts = heartsObject.AddComponent<HeartPops>();
            Sprite sprite = LoadRequiredAsset<Sprite>(HeartPopPath);
            var renderers = new List<UnityEngine.Object>();
            for (int i = 0; i < HeartPoolSize; i++)
            {
                var heartObject = new GameObject(HeartNamePrefix + i);
                heartObject.transform.SetParent(heartsObject.transform, false);
                var renderer = heartObject.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = HeartPopSortingOrder;
                renderer.enabled = false;
                renderers.Add(renderer);
            }

            SetObject(hearts, "_feel", LoadRequiredAsset<CreatureFeelSettings>(FeelSettingsPath));
            SetObjectArray(hearts, "_hearts", renderers);
            return hearts;
        }

        // CatMotion 의 직렬화 필드 이름 (공통 패키지의 선언과 글자 단위로 같아야 한다). 패키지의 넣는 메서드는 패키지 빌더만 쓸 수 있다.
        private static void BuildMotion()
        {
            CatStateMotion[] states = CreateMotionStates();
            var motion = LoadOrCreateAsset<CatMotion>(MotionPath);
            var serialized = new SerializedObject(motion);
            SerializedProperty list = serialized.FindProperty("_states");
            if (list == null)
            {
                throw new InvalidOperationException("CatMotion 에 직렬화 필드가 없다: _states");
            }

            list.arraySize = states.Length;
            for (int i = 0; i < states.Length; i++)
            {
                SerializedProperty row = list.GetArrayElementAtIndex(i);
                CatStateMotion state = states[i];
                Row(row, "_state").intValue = (int)state.State;
                Row(row, "_pose").intValue = (int)state.Pose;
                Row(row, "_hopHeight").floatValue = state.HopHeight;
                Row(row, "_hopsPerSecond").floatValue = state.HopsPerSecond;
                Row(row, "_squash").floatValue = state.Squash;
                Row(row, "_lift").floatValue = state.Lift;
                Row(row, "_stretch").floatValue = state.Stretch;
                Row(row, "_breath").floatValue = state.Breath;
                Row(row, "_breathsPerSecond").floatValue = state.BreathsPerSecond;
                Row(row, "_swayDegrees").floatValue = state.SwayDegrees;
                Row(row, "_swaysPerSecond").floatValue = state.SwaysPerSecond;
                Row(row, "_shake").floatValue = state.Shake;
                Row(row, "_shakesPerSecond").floatValue = state.ShakesPerSecond;
                Row(row, "_onceSeconds").floatValue = state.OnceSeconds;
                Row(row, "_fadesOut").boolValue = state.FadesOut;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (!motion.IsValid(out string error))
            {
                throw new InvalidOperationException("동물용 움직임 표가 틀렸다: " + error);
            }
        }

        private static SerializedProperty Row(SerializedProperty row, string name)
        {
            SerializedProperty property = row.FindPropertyRelative(name);
            if (property == null)
            {
                throw new InvalidOperationException("CatStateMotion 에 직렬화 필드가 없다: " + name);
            }

            return property;
        }

        private static void BuildFeelSettings()
        {
            var feel = LoadOrCreateAsset<CreatureFeelSettings>(FeelSettingsPath);
            SetFloat(feel, "_phaseSpanSeconds", PhaseSpanSeconds);
            SetFloat(feel, "_fidgetMinSeconds", FidgetMinSeconds);
            SetFloat(feel, "_fidgetMaxSeconds", FidgetMaxSeconds);
            SetFloat(feel, "_nodDegrees", NodDegrees);
            SetFloat(feel, "_nodSeconds", NodSeconds);
            SetFloat(feel, "_hopLift", HopLift);
            SetFloat(feel, "_hopSeconds", HopSeconds);
            SetFloat(feel, "_turnChance", TurnChance);
            SetFloat(feel, "_perkLift", PerkLift);
            SetFloat(feel, "_perkDegrees", PerkDegrees);
            SetFloat(feel, "_perkSeconds", PerkSeconds);
            SetFloat(feel, "_perkCooldownSeconds", PerkCooldownSeconds);
            SetFloat(feel, "_shakeDegrees", ShakeDegrees);
            SetFloat(feel, "_shakeSeconds", ShakeSeconds);
            SetInt(feel, "_shakeSwings", ShakeSwings);
            SetFloat(feel, "_keepHomeGuardSeconds", KeepHomeGuardSeconds);
            SetFloat(feel, "_walkGraceSeconds", WalkGraceSeconds);
            SetInt(feel, "_greetMinHearts", GreetMinHearts);
            SetFloat(feel, "_greetDelaySeconds", GreetDelaySeconds);
            SetFloat(feel, "_greetStaggerSeconds", GreetStaggerSeconds);
            SetFloat(feel, "_greetLift", GreetLift);
            SetFloat(feel, "_greetSeconds", GreetSeconds);
            SetFloat(feel, "_heartRise", HeartRise);
            SetFloat(feel, "_heartSeconds", HeartSeconds);
            SetFloat(feel, "_heartStaggerSeconds", HeartStaggerSeconds);
            SetFloat(feel, "_heartSpread", HeartSpread);
            SetFloat(feel, "_heartUpScale", HeartUpScale);
            SetInt(feel, "_favoriteHearts", FavoriteHearts);
            SetInt(feel, "_befriendHearts", BefriendHearts);
            SetFloat(feel, "_leaveCheerSeconds", BigCheerSeconds);
            SetFloat(feel, "_leaveDistance", LeaveDistance);
            SetFloat(feel, "_leaveRunSeconds", LeaveRunSeconds);
            SetFloat(feel, "_companionFedSeconds", CompanionFedSeconds);
            SetFloat(feel, "_bubbleGap", BubbleGap);
            SetFloat(feel, "_bubbleIconLift", BubbleIconLift);
            SetFloat(feel, "_bubblePopSeconds", BubblePopSeconds);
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
