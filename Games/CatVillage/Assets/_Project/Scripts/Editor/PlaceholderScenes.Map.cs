using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using CatGames.Cats;
using TMPro;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// Game 씬의 지도 (M10c S6): HUD 의 지도 버튼과 지도 창. 창 안의 카드는 지역 정의의 지도 칸에 놓이고, 카드 사이의 길은 지역의 포털로 정한다.
    /// 카드마다 그림, 이름, 주민 얼굴 자리, 잠김 덮개(회색, 자물쇠, 안내), "여기" 표시(고양이 얼굴과 글자, 굵은 테)가 있다. 글자는 전부 표의 키에 묶인 라벨이다.
    /// </summary>
    internal static partial class PlaceholderScenes
    {
        private const string MapButtonName = "Map";
        private const string MapPanelName = "UI_Map";
        private const string MapRootName = "Map";
        private const string MapCardNamePrefix = "Card";
        private const string MapPathNamePrefix = "Path";
        private const string MapFaceNamePrefix = "Face";
        private const string MapFaceCatName = "Cat";
        private const string MapFaceRingName = "Ring";

        // 지도 창: 다른 가운데 창(가게, 도감…)과 같은 자리(WindowCenterY)와 높이다. 그 높이가 가장 낮은 캔버스(19.5:9, 높이 약 980)에서
        // Safe Area 의 아래 여백을 빼도 안내와 시계 사이에 드는 높이다. 창 안의 좌표는 창의 가운데가 원점이다: 머리줄(제목, Close)과 그 아래의 카드 칸.
        private const float MapWindowWidth = 1480f;
        private const float MapWindowHeight = ShopWindowHeight;
        private const float MapHeaderY = ShopHeaderY;
        private const float MapSideInset = 40f;
        private const float MapTitleWidth = 320f;
        private const float MapTitleFontSize = 56f;
        private const float MapCloseWidth = 220f;
        private const float MapHeaderHeight = 96f;

        // 카드 칸: 머리줄의 아랫변 아래에서 창의 아랫변 위까지. 카드는 지도 칸마다 가로 MapCardPitchX, 세로 MapCardPitchY 씩 떨어진다.
        // 두 줄(386)에 카드(180) 둘과 길이 보이는 틈(26)이 든다.
        private const float MapCardsTopGap = 14f;
        private const float MapCardsBottomInset = 24f;
        private const float MapCardWidth = 400f;
        private const float MapCardHeight = 180f;
        private const float MapCardPitchX = 470f;
        private const float MapCardPitchY = 206f;

        // 카드 안 (카드의 가운데가 원점): 그림이 카드를 채우고, 그 위 아래 왼쪽에 이름 알약, 아래 오른쪽에 주민 얼굴이 오른쪽부터 놓인다.
        private const float MapCardInset = 12f;
        private const float MapNameWidth = 150f;
        private const float MapNameHeight = 48f;
        private const float MapNameFontSize = 34f;
        private const float MapFaceSize = 56f;
        private const float MapFacePitch = 60f;

        // 잠김: 그림을 덮는 회색과 그 위의 자물쇠, 그 아래의 안내 한 줄. 안내의 아랫변은 이름 알약의 윗변 위다.
        // 한 줄이다: 다른 라벨처럼 줄바꿈을 끄고 폭을 글자로 잰다 (KoreanLayoutTests). 영어 28pt "Restore the barn to open" 이 든다.
        private const float MapLockShade = 0.82f;
        private const float MapLockIconScale = 0.625f;
        private const float MapLockIconY = 44f;
        private const float MapLockHintY = -6f;
        private const float MapLockHintHeight = 44f;
        private const float MapLockHintFontSize = 28f;

        // 여기: 카드 왼쪽 위의 고양이 얼굴, 그 오른쪽의 알약 글자, 카드를 두르는 고른 테.
        private const float MapHereFaceSize = 80f;
        private const float MapHereFaceInsetX = 52f;
        private const float MapHereFaceInsetY = 48f;
        private const float MapHerePillWidth = 120f;
        private const float MapHerePillHeight = 48f;
        private const float MapHerePillGap = 6f;
        private const float MapHereFontSize = 30f;

        // 카드 사이의 길: 카드 뒤에 깔리는 굵은 띠. 카드 사이의 틈에만 보인다.
        private const float MapPathWidth = 28f;
        private static readonly Color32 s_mapPathColor = new Color32(226, 200, 156, 255);

        // 톱니와 지도 버튼 사이. 두 버튼의 누르는 영역(그림 밖 SettingsHitPadding)이 맞닿기만 하고 겹치지 않는 값이다.
        private const float MapButtonGap = SettingsHitPadding * 2f;

        // 카드를 누른 티: 카드 전체를 덮는 갈색 막의 색과 알파. 누른 동안만 보인다.
        private const string MapPressName = "Press";
        private static readonly Color s_mapPressColorBase = new Color32(92, 64, 40, 255);
        private const float MapPressAlpha = 0.28f;
        private static Color MapPressColor => new Color(s_mapPressColorBase.r, s_mapPressColorBase.g, s_mapPressColorBase.b, MapPressAlpha);

        // 집 안 주민의 얼굴에 곱하는 색 (흐리게).
        private const float MapIndoorAlpha = 0.45f;

        // 재화 표시의 오른쪽 옆, 톱니의 오른쪽 옆에 같은 높이로 놓이는 지도 버튼. 그림 하나가 곧 버튼이다 (Image + Button). 글자가 없다.
        // 누르는 영역은 톱니와 같이 그림보다 사방으로 SettingsHitPadding 만큼 넓다 (120 × 120). 톱니의 누르는 영역과 겹치지 않게 MapButtonGap 만큼 띄운다.
        private static Button CreateMapButton(Transform parent)
        {
            Image image = CreateImage(parent, MapButtonName, Color.white);
            image.sprite = UiKit.Load(UiKit.MapIcon);
            image.preserveAspect = true;
            image.raycastTarget = true;
            image.raycastPadding = new Vector4(
                -SettingsHitPadding, -SettingsHitPadding, -SettingsHitPadding, -SettingsHitPadding);

            var topCenter = new Vector2(0.5f, 1f);
            RectTransform rect = image.rectTransform;
            rect.anchorMin = topCenter;
            rect.anchorMax = topCenter;
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(
                ClockWidth * 0.5f + CoinsGap + CoinsWidth + SettingsGap + HudPlateHeight + MapButtonGap, -HudTopMargin);
            rect.sizeDelta = new Vector2(HudPlateHeight, HudPlateHeight);

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            image.gameObject.AddComponent<MapButton>();
            return button;
        }

        // 지도 창. UI_Map 은 늘 켜져 있고 Content 만 꺼진 채로 저장한다. 떠 있는 동안 Blocker 가 핫바와 월드 탭을 막는다.
        // 탭을 받는 것은 Blocker, Close, 카드뿐이다. 카드의 순서는 월드 정의의 지역 순서다 (MapController 의 카드와 같다).
        private static MapPanel CreateMap(Transform parent, WorldDefinition world, int facesPerCard)
        {
            UiStyle style = UiStyle.Current;
            PlayerFurSettings furs = LoadRequiredAsset<PlayerFurSettings>(PaintedCats.FurSettingsPath);
            CatPoseSet heroPoses = furs.GetPoses(furs.IndexOf(furs.DefaultFurId));

            var mapObject = new GameObject(MapPanelName, typeof(RectTransform));
            mapObject.transform.SetParent(parent, false);
            Stretch((RectTransform)mapObject.transform);
            var panel = mapObject.AddComponent<MapPanel>();

            var contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(mapObject.transform, false);
            Stretch((RectTransform)contentObject.transform);

            // 바깥(Blocker)을 누르면 닫힌다 (고르지 않고). 누른 티는 내지 않는다.
            Image blocker = CreateImage(contentObject.transform, "Blocker", style.Blocker);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;
            var blockerButton = blocker.gameObject.AddComponent<Button>();
            blockerButton.transition = Selectable.Transition.None;
            blockerButton.targetGraphic = blocker;
            var blockerNavigation = blockerButton.navigation;
            blockerNavigation.mode = Navigation.Mode.None;
            blockerButton.navigation = blockerNavigation;

            Image window = CreateImage(contentObject.transform, "Window", Color.white);
            window.raycastTarget = false;
            PlaceCenterWindow(window.rectTransform, MapWindowWidth, MapWindowHeight);
            StyleWindow(window);

            float headerY = MapHeaderY;
            float halfWidth = MapWindowWidth * 0.5f;
            TextMeshProUGUI title = CreateLocalizedText(window.transform, "Title", TextKeys.MapTitle, MapTitleFontSize, style.Text,
                new Vector2(-halfWidth + MapSideInset + MapTitleWidth * 0.5f, headerY), new Vector2(MapTitleWidth, MapHeaderHeight));
            title.alignment = TextAlignmentOptions.MidlineLeft;

            Button closeButton = CreateLocalizedButton(window.transform, "CloseButton", TextKeys.CommonClose,
                new Vector2(halfWidth - MapSideInset - MapCloseWidth * 0.5f, headerY), new Vector2(MapCloseWidth, MapHeaderHeight));

            // 카드의 자리: 지도 칸의 범위를 카드 칸의 가운데에 놓는다.
            int count = world.RegionCount;
            var definitions = new RegionDefinition[count];
            var min = new Vector2Int(int.MaxValue, int.MaxValue);
            var max = new Vector2Int(int.MinValue, int.MinValue);
            for (int i = 0; i < count; i++)
            {
                definitions[i] = world.GetRegion(i);
                min = Vector2Int.Min(min, definitions[i].MapCell);
                max = Vector2Int.Max(max, definitions[i].MapCell);
            }

            float areaTop = headerY - MapHeaderHeight * 0.5f - MapCardsTopGap;
            float areaBottom = -MapWindowHeight * 0.5f + MapCardsBottomInset;
            var areaCenter = new Vector2(0f, (areaTop + areaBottom) * 0.5f);
            Vector2 gridCenter = (Vector2)(min + max) * 0.5f;
            var positions = new Dictionary<string, Vector2>();
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = definitions[i].MapCell - gridCenter;
                positions[definitions[i].Id] = areaCenter + new Vector2(offset.x * MapCardPitchX, offset.y * MapCardPitchY);
            }

            // 길은 카드보다 먼저 (뒤에) 그린다.
            List<KeyValuePair<string, string>> links = PlaceholderMap.FindLinks(PlaceholderRegions.CreateSpecs());
            for (int i = 0; i < links.Count; i++)
            {
                CreateMapPath(window.transform, MapPathNamePrefix + i, positions[links[i].Key], positions[links[i].Value]);
            }

            var cards = new List<Object>();
            var hereMarks = new List<Object>();
            var lockMarks = new List<Object>();
            var playerFaces = new List<Object>();
            var residentFrames = new List<Object>();
            var residentFaces = new List<Object>();
            for (int i = 0; i < count; i++)
            {
                CreateMapCard(
                    window.transform, i, definitions[i], positions[definitions[i].Id], facesPerCard, heroPoses,
                    cards, hereMarks, lockMarks, playerFaces, residentFrames, residentFaces);
            }

            SetObject(panel, "_content", contentObject);
            SetObject(panel, "_closeButton", closeButton);
            SetObject(panel, "_blockerButton", blockerButton);
            SetObjectArray(panel, "_cards", cards);
            SetObjectArray(panel, "_hereMarks", hereMarks);
            SetObjectArray(panel, "_lockMarks", lockMarks);
            SetObjectArray(panel, "_playerFaces", playerFaces);
            SetObjectArray(panel, "_residentFrames", residentFrames);
            SetObjectArray(panel, "_residentFaces", residentFaces);
            SetInt(panel, "_facesPerCard", facesPerCard);
            SetColor(panel, "_indoorColor", new Color(1f, 1f, 1f, MapIndoorAlpha));

            contentObject.SetActive(false);
            return panel;
        }

        private static RegionDefinition FindRegion(WorldDefinition world, string id)
        {
            if (!world.TryGetRegion(id, out RegionDefinition region))
            {
                throw new System.InvalidOperationException("[Map] 월드에 없는 지역이다: " + id);
            }

            return region;
        }

        // 두 카드의 가운데를 잇는 띠. 지도 칸이 가로나 세로로만 이웃하므로 띠는 수평이거나 수직이다.
        private static void CreateMapPath(Transform window, string name, Vector2 from, Vector2 to)
        {
            Image path = CreateImage(window, name, s_mapPathColor);
            path.raycastTarget = false;
            Vector2 delta = to - from;
            bool isHorizontal = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);
            var size = isHorizontal
                ? new Vector2(Mathf.Abs(delta.x), MapPathWidth)
                : new Vector2(MapPathWidth, Mathf.Abs(delta.y));
            Place(path.rectTransform, (from + to) * 0.5f, size);
        }

        private static void CreateMapCard(
            Transform window, int index, RegionDefinition definition, Vector2 position, int facesPerCard, CatPoseSet heroPoses,
            List<Object> cards, List<Object> hereMarks, List<Object> lockMarks, List<Object> playerFaces,
            List<Object> residentFrames, List<Object> residentFaces)
        {
            UiStyle style = UiStyle.Current;
            float halfWidth = MapCardWidth * 0.5f;
            float halfHeight = MapCardHeight * 0.5f;

            // 판이 곧 버튼이다 (판이 탭을 받는다). 잠기면 버튼이 꺼진다 (잠김 덮개가 회색을 낸다).
            Image frame = CreatePlateImage(window, MapCardNamePrefix + index);
            frame.raycastTarget = true;
            Place(frame.rectTransform, position, new Vector2(MapCardWidth, MapCardHeight));
            var button = frame.gameObject.AddComponent<Button>();
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            cards.Add(button);

            // 그림: 카드의 안쪽을 채운다 (비율을 지킨 채 가운데).
            var pictureSize = new Vector2(MapCardWidth - MapCardInset * 2f, MapCardHeight - MapCardInset * 2f);
            var pictureCenter = Vector2.zero;
            Image picture = CreateImage(frame.transform, "Picture", Color.white);
            picture.sprite = definition.MapPicture;
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            Place(picture.rectTransform, pictureCenter, pictureSize);

            // 이름: 아래 왼쪽의 알약.
            float stripY = -halfHeight + MapCardInset + MapNameHeight * 0.5f;
            Image namePlate = CreatePillImage(frame.transform, "NamePlate");
            namePlate.raycastTarget = false;
            Place(namePlate.rectTransform, new Vector2(-halfWidth + MapCardInset + MapNameWidth * 0.5f, stripY),
                new Vector2(MapNameWidth, MapNameHeight));
            TextMeshProUGUI label = CreateLocalizedText(namePlate.transform, "Name", definition.NameKey, MapNameFontSize, style.Text,
                Vector2.zero, Vector2.zero);
            Stretch(label.rectTransform);

            // 주민 얼굴: 아래 오른쪽 끝부터 왼쪽으로. 꺼진 채로 저장하고 MapController 가 켠다.
            float faceY = -halfHeight + MapCardInset + MapFaceSize * 0.5f;
            for (int slot = 0; slot < facesPerCard; slot++)
            {
                var center = new Vector2(halfWidth - MapCardInset - MapFaceSize * 0.5f - slot * MapFacePitch, faceY);
                Image cat = CreateMapFace(frame.transform, MapFaceNamePrefix + slot, center, MapFaceSize);
                residentFrames.Add(cat.transform.parent.gameObject);
                residentFaces.Add(cat);
                cat.transform.parent.gameObject.SetActive(false);
            }

            // 잠김: 그림을 덮는 회색, 자물쇠, 안내. 그림 바로 위(이름과 얼굴 아래)에 그린다. 꺼진 채로 저장한다.
            var lockObject = new GameObject("Lock", typeof(RectTransform));
            lockObject.transform.SetParent(frame.transform, false);
            lockObject.transform.SetSiblingIndex(picture.transform.GetSiblingIndex() + 1);
            Place((RectTransform)lockObject.transform, pictureCenter, pictureSize);
            Color32 shadeColor = style.DisabledFill;
            Image shade = CreateImage(lockObject.transform, "Shade", new Color32(shadeColor.r, shadeColor.g, shadeColor.b,
                (byte)Mathf.RoundToInt(MapLockShade * byte.MaxValue)));
            shade.raycastTarget = false;
            Stretch(shade.rectTransform);
            Image lockIcon = CreateImage(lockObject.transform, "Icon", Color.white);
            lockIcon.sprite = UiKit.Load(UiKit.Lock);
            lockIcon.raycastTarget = false;
            Place(lockIcon.rectTransform, new Vector2(0f, MapLockIconY),
                new Vector2(UiKit.LockWidth * MapLockIconScale, UiKit.LockHeight * MapLockIconScale));
            TextMeshProUGUI hint = CreateLocalizedText(lockObject.transform, "Hint", TextKeys.MapLocked, MapLockHintFontSize, style.Text,
                new Vector2(0f, MapLockHintY), new Vector2(pictureSize.x - MapCardInset * 2f, MapLockHintHeight));
            lockMarks.Add(lockObject);
            lockObject.SetActive(false);

            // 여기: 굵은 테, 왼쪽 위의 고양이 얼굴, 그 오른쪽의 알약 글자. 꺼진 채로 저장한다.
            var hereObject = new GameObject("Here", typeof(RectTransform));
            hereObject.transform.SetParent(frame.transform, false);
            Stretch((RectTransform)hereObject.transform);
            Image ring = CreateSlicedImage(hereObject.transform, "Frame", UiKit.SlotSelected);
            ring.raycastTarget = false;
            Stretch(ring.rectTransform);
            var faceCenter = new Vector2(-halfWidth + MapHereFaceInsetX, halfHeight - MapHereFaceInsetY);
            Image playerFace = CreateMapFace(hereObject.transform, MapFaceNamePrefix, faceCenter, MapHereFaceSize);
            playerFace.sprite = heroPoses.GetSprite(CatPose.Stand);
            playerFaces.Add(playerFace);
            Image pill = CreatePillImage(hereObject.transform, "Pill");
            pill.raycastTarget = false;
            Place(pill.rectTransform,
                new Vector2(faceCenter.x + MapHereFaceSize * 0.5f + MapHerePillGap + MapHerePillWidth * 0.5f, faceCenter.y),
                new Vector2(MapHerePillWidth, MapHerePillHeight));
            TextMeshProUGUI hereLabel = CreateLocalizedText(pill.transform, "Label", TextKeys.MapHere, MapHereFontSize, style.AccentText,
                Vector2.zero, Vector2.zero);
            Stretch(hereLabel.rectTransform);
            hereMarks.Add(hereObject);
            hereObject.SetActive(false);

            // 누른 티: 카드 전체(그림, 이름, 얼굴, 테)를 덮는 어두운 막. 버튼의 색 전환이 이 막의 알파만 바꾼다 (평소 0, 누르면 MapPressAlpha).
            // 판의 색만 바꾸면 그림이 판을 덮어 누른 티가 거의 보이지 않는다. 막은 마지막 자식이라 맨 위에 그려지고 탭은 받지 않는다.
            Image press = CreateImage(frame.transform, MapPressName, MapPressColor);
            press.raycastTarget = false;
            Stretch(press.rectTransform);
            button.transition = Selectable.Transition.ColorTint;
            button.targetGraphic = press;
            var hidden = new Color(1f, 1f, 1f, 0f);
            ColorBlock colors = button.colors;
            colors.normalColor = hidden;
            colors.highlightedColor = hidden;
            colors.selectedColor = hidden;
            colors.disabledColor = hidden;
            colors.pressedColor = Color.white;
            colors.colorMultiplier = 1f;
            button.colors = colors;
        }

        // 동그란 얼굴 틀: 크림색 동그라미가 마스크이고 그 안에 고양이 그림(Cat), 위에 테두리(Ring). 고양이 그림을 돌려준다.
        // 고양이 그림의 크기와 자리는 MapPanel 이 머리의 자리로 정한다. 여기서는 틀을 꽉 채워 둔다.
        private static Image CreateMapFace(Transform parent, string name, Vector2 center, float size)
        {
            UiStyle style = UiStyle.Current;
            Image disc = CreateImage(parent, name, style.WindowFill);
            disc.sprite = UiKit.Load(UiKit.Disc);
            disc.raycastTarget = false;
            Place(disc.rectTransform, center, new Vector2(size, size));
            var mask = disc.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            Image cat = CreateImage(disc.transform, MapFaceCatName, Color.white);
            cat.raycastTarget = false;
            Stretch(cat.rectTransform);

            Image ring = CreateImage(disc.transform, MapFaceRingName, Color.white);
            ring.sprite = UiKit.Load(UiKit.Ring);
            ring.raycastTarget = false;
            Stretch(ring.rectTransform);
            return cat;
        }
    }
}
