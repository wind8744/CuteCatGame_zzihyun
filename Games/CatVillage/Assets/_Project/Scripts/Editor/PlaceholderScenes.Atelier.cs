using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// Game 씬의 공방의 모습 (M11b S11): 표지판, 오두막의 그림, 설비마다의 오브젝트 (그림, 칸의 점과 그 뒤의 판).
    /// 판과 점은 그림과 따로 앞뒤가 가려지고 내 고양이를 비켜 뜬다 (S18).
    /// 전부 공방의 루트 아래에 꺼진 채로 저장하고, AtelierController 가 공방의 지역에서 자리와 그림을 정해 켠다 (목장의 동물과 같은 방식).
    /// </summary>
    internal static partial class PlaceholderScenes
    {
        // 판과 점의 묶음 안의 순서: 판 위에 점.
        private const int StationPlateOrder = 0;
        private const int StationDotOrder = 1;

        // 공방의 루트 아래에 표지판, 오두막, 설비들을 놓고 주인에게 넣는다. avoid 는 판과 점이 비켜 주는 내 고양이 (발의 자리) 다.
        private static void CreateAtelierWorld(
            Transform parent, AtelierController atelier, AtelierSettings settings, ExpansionSettings expansion, Sprite signSprite,
            Sprite badgeOn, Sprite badgeOff, Transform avoid)
        {
            // 공방을 짓고 넓히는 표지판. 밭·축사의 것과 같은 판이고 AtelierController 가 열린 목장에서 자리를 정해 켠다.
            ExpansionSign sign = CreateExpansionSign(
                parent, PlaceholderExpansion.AtelierSignName, ExpansionKind.Atelier, signSprite, badgeOn, badgeOff, expansion);

            // 오두막: 그림 하나다 (발이 피벗이라 서 있는 것과 같이 앞뒤가 가려진다). 그림은 주인이 단계에 맞춰 넣는다.
            var hutObject = new GameObject(PlaceholderAtelier.HutObjectName);
            hutObject.transform.SetParent(parent, false);
            var hut = hutObject.AddComponent<SpriteRenderer>();
            PaintedArtRules.ApplyCharacterSorting(hut);
            hutObject.SetActive(false);

            Sprite dotEmpty = LoadRequiredAsset<Sprite>(PlaceholderAtelier.DotEmptySpritePath);
            var dotBusySteps = new List<Object>();
            foreach (string path in PlaceholderAtelier.CreateDotBusySpritePaths())
            {
                dotBusySteps.Add(LoadRequiredAsset<Sprite>(path));
            }

            Sprite dotReady = LoadRequiredAsset<Sprite>(PlaceholderAtelier.DotReadySpritePath);
            Sprite plate = LoadRequiredAsset<Sprite>(PlaceholderAtelier.DotPlateSpritePath);
            Sprite plateReady = LoadRequiredAsset<Sprite>(PlaceholderAtelier.DotPlateReadySpritePath);
            int dotCount = PlaceholderAtelier.FindMaxSlots();
            var stations = new List<Object>();
            for (int i = 0; i < settings.StationCount; i++)
            {
                stations.Add(
                    CreateStationProp(
                        parent, i, settings.GetStation(i), atelier, expansion, dotCount, dotEmpty, dotBusySteps, dotReady, plate, plateReady,
                        avoid));
            }

            SetObject(atelier, "_sign", sign);
            SetObject(atelier, "_hut", hut);
            SetObjectArray(atelier, "_stations", stations);
        }

        // 설비 하나: 뿌리 (발의 자리) 아래의 Picture 가 그리는 것 전부의 뿌리다 (짓는 연출이 이것의 크기를 바꾼다).
        // 그림 (Sprite) 은 제 피벗 (발) 으로 앞뒤가 가려지고, 판과 점 (Row) 은 따로 묶여 (Sorting Group) 판의 높이로 가려진다: 설비 뒤 (위 칸) 에 선 고양이는
        // 판보다 앞에 그려져 얼굴이 덮이지 않는다 (S18. 전에는 한 덩어리가 설비의 발로 가려져 판이 그 고양이를 덮었다). 그 고양이가 내 고양이면 판이 귀 위로 비킨다.
        // 점은 설비가 가질 수 있는 가장 많은 칸의 수만큼 두고 주인이 칸에 맞춰 켠다.
        // 주민과 같이 기본 재질이라 낮밤의 조명을 함께 받는다. 첫 놓기가 Awake 보다 먼저이므로 참조를 여기서 넣어 둔다. 꺼진 채로 저장한다.
        private static StationProp CreateStationProp(
            Transform parent, int index, StationDefinition definition, AtelierController atelier, ExpansionSettings expansion, int dotCount,
            Sprite dotEmpty, List<Object> dotBusySteps, Sprite dotReady, Sprite plateSprite, Sprite plateReady, Transform avoid)
        {
            var stationObject = new GameObject(PlaceholderAtelier.StationObjectPrefix + definition.Id);
            stationObject.transform.SetParent(parent, false);
            var station = stationObject.AddComponent<StationProp>();

            var pictureObject = new GameObject(PlaceholderAtelier.StationPictureName);
            pictureObject.transform.SetParent(stationObject.transform, false);

            var spriteObject = new GameObject(PlaceholderAtelier.StationSpriteName);
            spriteObject.transform.SetParent(pictureObject.transform, false);
            var spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = definition.Sprite;
            PaintedArtRules.ApplyCharacterSorting(spriteRenderer);

            var rowObject = new GameObject(PlaceholderAtelier.StationRowName);
            rowObject.transform.SetParent(pictureObject.transform, false);
            var rowGroup = rowObject.AddComponent<SortingGroup>();
            rowGroup.sortingOrder = PaintedArtRules.CharacterSortingOrder;

            var plateObject = new GameObject(PlaceholderAtelier.StationPlateName);
            plateObject.transform.SetParent(rowObject.transform, false);
            var plate = plateObject.AddComponent<SpriteRenderer>();
            plate.sprite = plateSprite;
            plate.drawMode = SpriteDrawMode.Sliced;
            plate.size = new Vector2(
                dotCount * PlaceholderAtelier.DotSpacing + PlaceholderAtelier.PlateExtraWidth, PlaceholderAtelier.PlateHeight);
            plate.sortingOrder = StationPlateOrder;
            plate.enabled = false;

            var dots = new List<Object>();
            for (int i = 0; i < dotCount; i++)
            {
                var dotObject = new GameObject(PlaceholderAtelier.StationDotPrefix + i);
                dotObject.transform.SetParent(rowObject.transform, false);
                var dot = dotObject.AddComponent<SpriteRenderer>();
                dot.sprite = dotEmpty;
                dot.sortingOrder = StationDotOrder;
                dot.enabled = false;
                dots.Add(dot);
            }

            SetObject(station, "_atelier", atelier);
            SetInt(station, "_index", index);
            SetObject(station, "_pictureRoot", pictureObject.transform);
            SetObject(station, "_sprite", spriteRenderer);
            SetObject(station, "_row", rowObject.transform);
            SetObject(station, "_plate", plate);
            SetObject(station, "_plateIdle", plateSprite);
            SetObject(station, "_plateReady", plateReady);
            SetObject(station, "_settings", expansion);
            SetFloat(station, "_bumpSeconds", PlaceholderAtelier.BumpSeconds);
            SetFloat(station, "_bumpAmount", PlaceholderAtelier.BumpAmount);
            SetObjectArray(station, "_dots", dots);
            SetObject(station, "_dotEmpty", dotEmpty);
            SetObjectArray(station, "_dotBusySteps", dotBusySteps);
            SetObject(station, "_dotReady", dotReady);
            SetFloat(station, "_dotSpacing", PlaceholderAtelier.DotSpacing);
            SetFloat(station, "_dotLift", PlaceholderAtelier.DotLift + PlaceholderAtelier.PlateHeight * 0.5f);
            SetVector2(station, "_platePadding", new Vector2(PlaceholderAtelier.PlateExtraWidth, PlaceholderAtelier.PlateHeight));
            SetObject(station, "_avoid", avoid);
            SetFloat(station, "_avoidHeight", PlaceholderAtelier.AvoidHeight);
            SetFloat(station, "_avoidHalfWidth", PlaceholderAtelier.AvoidHalfWidth);
            SetFloat(station, "_avoidGap", PlaceholderAtelier.AvoidGap);
            SetFloat(station, "_avoidSpeed", PlaceholderAtelier.AvoidSpeed);

            stationObject.SetActive(false);
            return station;
        }
    }
}
