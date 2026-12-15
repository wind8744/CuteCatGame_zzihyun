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
    /// 전부 공방의 루트 아래에 꺼진 채로 저장하고, AtelierController 가 공방의 지역에서 자리와 그림을 정해 켠다 (목장의 동물과 같은 방식).
    /// </summary>
    internal static partial class PlaceholderScenes
    {
        // 설비의 묶음 안의 순서: 그림 위에 판, 그 위에 점.
        private const int StationPlateOrderOffset = 1;
        private const int StationDotOrderOffset = 2;

        // 공방의 루트 아래에 표지판, 오두막, 설비들을 놓고 주인에게 넣는다.
        private static void CreateAtelierWorld(
            Transform parent, AtelierController atelier, AtelierSettings settings, ExpansionSettings expansion, Sprite signSprite,
            Sprite badgeOn, Sprite badgeOff)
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
            Sprite dotBusy = LoadRequiredAsset<Sprite>(PlaceholderAtelier.DotBusySpritePath);
            Sprite dotReady = LoadRequiredAsset<Sprite>(PlaceholderAtelier.DotReadySpritePath);
            Sprite plate = LoadRequiredAsset<Sprite>(PlaceholderAtelier.DotPlateSpritePath);
            Sprite plateReady = LoadRequiredAsset<Sprite>(PlaceholderAtelier.DotPlateReadySpritePath);
            int dotCount = PlaceholderAtelier.FindMaxSlots();
            var stations = new List<Object>();
            for (int i = 0; i < settings.StationCount; i++)
            {
                stations.Add(
                    CreateStationProp(
                        parent, i, settings.GetStation(i), atelier, expansion, dotCount, dotEmpty, dotBusy, dotReady, plate, plateReady));
            }

            SetObject(atelier, "_sign", sign);
            SetObject(atelier, "_hut", hut);
            SetObjectArray(atelier, "_stations", stations);
        }

        // 설비 하나: 뿌리 (발의 자리, Sorting Group 이 그림·판·점을 한 덩어리로 발에서 앞뒤를 가린다) 아래의 Picture 가 그리는 것 전부의 뿌리다
        // (짓는 연출이 이것의 크기를 바꾼다). 점은 설비가 가질 수 있는 가장 많은 칸의 수만큼 두고 주인이 칸에 맞춰 켠다.
        // 주민과 같이 기본 재질이라 낮밤의 조명을 함께 받는다. 첫 놓기가 Awake 보다 먼저이므로 참조를 여기서 넣어 둔다. 꺼진 채로 저장한다.
        private static StationProp CreateStationProp(
            Transform parent, int index, StationDefinition definition, AtelierController atelier, ExpansionSettings expansion, int dotCount,
            Sprite dotEmpty, Sprite dotBusy, Sprite dotReady, Sprite plateSprite, Sprite plateReady)
        {
            var stationObject = new GameObject(PlaceholderAtelier.StationObjectPrefix + definition.Id);
            stationObject.transform.SetParent(parent, false);
            var group = stationObject.AddComponent<SortingGroup>();
            group.sortingOrder = PaintedArtRules.CharacterSortingOrder;
            var station = stationObject.AddComponent<StationProp>();

            var pictureObject = new GameObject(PlaceholderAtelier.StationPictureName);
            pictureObject.transform.SetParent(stationObject.transform, false);

            var spriteObject = new GameObject(PlaceholderAtelier.StationSpriteName);
            spriteObject.transform.SetParent(pictureObject.transform, false);
            var spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = definition.Sprite;
            PaintedArtRules.ApplyCharacterSorting(spriteRenderer);

            var plateObject = new GameObject(PlaceholderAtelier.StationPlateName);
            plateObject.transform.SetParent(pictureObject.transform, false);
            var plate = plateObject.AddComponent<SpriteRenderer>();
            plate.sprite = plateSprite;
            plate.drawMode = SpriteDrawMode.Sliced;
            plate.size = new Vector2(
                dotCount * PlaceholderAtelier.DotSpacing + PlaceholderAtelier.PlateExtraWidth, PlaceholderAtelier.PlateHeight);
            plate.sortingOrder = PaintedArtRules.CharacterSortingOrder + StationPlateOrderOffset;
            plate.enabled = false;

            var dots = new List<Object>();
            for (int i = 0; i < dotCount; i++)
            {
                var dotObject = new GameObject(PlaceholderAtelier.StationDotPrefix + i);
                dotObject.transform.SetParent(pictureObject.transform, false);
                var dot = dotObject.AddComponent<SpriteRenderer>();
                dot.sprite = dotEmpty;
                dot.sortingOrder = PaintedArtRules.CharacterSortingOrder + StationDotOrderOffset;
                dot.enabled = false;
                dots.Add(dot);
            }

            SetObject(station, "_atelier", atelier);
            SetInt(station, "_index", index);
            SetObject(station, "_pictureRoot", pictureObject.transform);
            SetObject(station, "_sprite", spriteRenderer);
            SetObject(station, "_plate", plate);
            SetObject(station, "_plateIdle", plateSprite);
            SetObject(station, "_plateReady", plateReady);
            SetObject(station, "_settings", expansion);
            SetFloat(station, "_bumpSeconds", PlaceholderAtelier.BumpSeconds);
            SetFloat(station, "_bumpAmount", PlaceholderAtelier.BumpAmount);
            SetObjectArray(station, "_dots", dots);
            SetObject(station, "_dotEmpty", dotEmpty);
            SetObject(station, "_dotBusy", dotBusy);
            SetObject(station, "_dotReady", dotReady);
            SetFloat(station, "_dotSpacing", PlaceholderAtelier.DotSpacing);
            SetFloat(station, "_dotLift", PlaceholderAtelier.DotLift + PlaceholderAtelier.PlateHeight * 0.5f);
            SetVector2(station, "_platePadding", new Vector2(PlaceholderAtelier.PlateExtraWidth, PlaceholderAtelier.PlateHeight));

            stationObject.SetActive(false);
            return station;
        }
    }
}
