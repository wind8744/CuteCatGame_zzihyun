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

        // 지도 창: 다른 가운데 창(가게, 도감…)과 같은 자리(WindowCenterY)이고, 카드 아래 띠(이름, 주민 얼굴)를 두느라 더 높다 (M10c R2).
        // 높이는 가장 낮은 캔버스(19.5:9, 높이 약 980)에서 Safe Area 의 아래 여백(홈 막대)을 빼도 안내와 시계 사이(약 722)에 드는 값이다.
        // 창 안의 좌표는 창의 가운데가 원점이다: 머리줄(제목, Close)과 그 아래의 카드 칸.
        private const float MapWindowWidth = 1480f;
        private const float MapHeaderTopInset = 20f;
        private const float MapHeaderHeight = 96f;
        private const float MapCardsTopGap = 14f;
        private const float MapCardsBottomInset = 24f;
        private const float MapSideInset = 40f;
        private const float MapTitleWidth = 320f;
        private const float MapTitleFontSize = 56f;
        private const float MapCloseWidth = 220f;

        // 카드: 위는 지역 그림(PlaceholderMap 의 그림 칸, 카드 폭을 가득 채우고 카드의 둥근 모서리로 잘린다), 아래는 크림 띠(이름 알약, 주민 얼굴).
        // 카드는 지도 칸마다 가로 MapCardPitchX, 세로 MapCardPitchY 씩 떨어진다. 그 틈(가로 60, 세로 28)에 길이 보인다.
        private const float MapCardWidth = PlaceholderMap.PictureCanvasWidth;
        private const float MapPictureHeight = PlaceholderMap.PictureCanvasHeight;
        private const float MapStripHeight = 84f;
        private const float MapCardHeight = MapPictureHeight + MapStripHeight;
        private const float MapCardPitchX = 480f;
        private const float MapCardPitchY = MapCardHeight + 28f;
        private const float MapWindowHeight =
            MapHeaderTopInset + MapHeaderHeight + MapCardsTopGap + MapCardPitchY + MapCardHeight + MapCardsBottomInset;
        private const float MapHeaderY = MapWindowHeight * 0.5f - MapHeaderTopInset - MapHeaderHeight * 0.5f;

        // 그림과 띠 사이의 선 (카드의 테와 같은 갈색, 버튼 선 굵기).
        private const string MapDividerName = "Divider";

        // 띠 안 (카드의 가운데가 원점): 왼쪽의 이름 알약, 오른쪽 끝부터 왼쪽으로 주민 얼굴.
        // 얼굴의 지름 72 는 1334 × 750 캡처에서 50 px 이다 (아트 리뷰의 하한 48).
        private const float MapCardInset = 12f;
        private const float MapNameWidth = 150f;
        private const float MapNameHeight = 56f;
        private const float MapNameFontSize = 34f;
        private const float MapFaceSize = 72f;
        private const float MapFacePitch = 80f;

        // 잠김: 채도를 뺀 그림(없으면 회색 막)을 그림 칸에 덮고, 가운데에 큰 자물쇠, 그 아래에 알약 위의 안내 한 줄.
        // 한 줄이다: 다른 라벨처럼 줄바꿈을 끄고 폭을 글자로 잰다 (KoreanLayoutTests). 영어 28pt "Restore the barn to open" 이 든다.
        private const float MapLockShade = 0.82f;
        private const float MapLockIconY = 20f;
        private const float MapLockHintY = -44f;
        private const float MapLockHintWidth = 380f;
        private const float MapLockHintHeight = 40f;
        private const float MapLockHintFontSize = 28f;

        // 여기: 카드를 두르는 고른 테와, 그림 왼쪽 위의 알약 하나 (고양이 얼굴 + "여기"). 알약은 고른 테 안쪽에 든다.
        private const float MapHerePillWidth = 180f;
        private const float MapHerePillHeight = 64f;
        private const float MapHereFaceSize = 56f;
        private const float MapHereFaceInset = 4f;
        private const float MapHereFontSize = 30f;

        // 카드 사이의 길: 두 카드의 마주 보는 변 사이에만 놓이는 띠 (카드 뒤로 들어가지 않는다). 잠긴 지역으로 가는 길은 옅다.
        private const float MapPathWidth = 28f;
        private static readonly Color32 s_mapPathColor = new Color32(226, 200, 156, 255);
        private const float MapLockedPathAlpha = 0.35f;

        private const string MapButtonIconName = "Icon";

        // 카드를 누른 티: 카드 전체를 덮는 갈색 막의 색과 알파. 누른 동안만 보인다.
        private const string MapPressName = "Press";
        private static readonly Color s_mapPressColorBase = new Color32(92, 64, 40, 255);
        private const float MapPressAlpha = 0.28f;
        private static Color MapPressColor => new Color(s_mapPressColorBase.r, s_mapPressColorBase.g, s_mapPressColorBase.b, MapPressAlpha);

        // 집 안 주민의 얼굴에 곱하는 색 (흐리게).
        private const float MapIndoorAlpha = 0.45f;

        // 엄지가 닿는 화면 오른쪽 아래 뭉치의 왼쪽 끝 (오른쪽부터 동작 · 든 것 · 지도, M10d S6a). 든 것 칸과 같은 크기·같은 아랫변이다 (M10c R2, 전에는 위 톱니 옆).
        // 크림 원판(HudDisc, 갈색 테)이 버튼이고 그 위에 접힌 지도 그림을 얹는다. 원판이 풀밭·흙 위에서 버튼을 읽히게 한다. 글자가 없다.
        // 누르는 영역은 원판보다 사방으로 넓혀 MinHitSize 다. Safe Area 는 핫바처럼 오른쪽 아래 구석을 따른다 (SafeAreaFitter 가 앵커로 옮긴다).
        private static Button CreateMapButton(Transform parent)
        {
            Image disc = CreateImage(parent, MapButtonName, Color.white);
            disc.sprite = UiKit.Load(UiKit.HudDisc);
            disc.raycastTarget = true;
            var discSize = new Vector2(HotbarHeldSize, HotbarHeldSize);
            EnsureHitSize(disc, discSize);
            PlaceAt(disc.rectTransform, new Vector2(1f, 0f), new Vector2(-MapRightOffset, HotbarEdgeMargin), discSize);

            Image icon = CreateImage(disc.transform, MapButtonIconName, Color.white);
            icon.sprite = UiKit.Load(UiKit.MapIcon);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            float iconSize = UiKit.MapIconSize * HotbarHeldSize / UiKit.HudDiscSize;
            Place(icon.rectTransform, Vector2.zero, new Vector2(iconSize, iconSize));

            // 꺼진 모습은 MapButton 이 원판과 그림을 바꿔 보인다 (비치는 원판은 배경 선이 비쳐 얼룩진다, M10d R3).
            var button = disc.gameObject.AddComponent<Button>();
            button.targetGraphic = disc;
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;

            var map = disc.gameObject.AddComponent<MapButton>();
            SetObject(map, "_disc", disc);
            SetObject(map, "_discSprite", disc.sprite);
            SetObject(map, "_offDiscSprite", UiKit.Load(UiKit.HudDiscIdle));
            SetObject(map, "_icon", icon);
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
            var cardIndex = new Dictionary<string, int>();
            for (int i = 0; i < count; i++)
            {
                definitions[i] = world.GetRegion(i);
                cardIndex[definitions[i].Id] = i;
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

            // 길은 카드보다 먼저 (뒤에) 그린다. 길마다 이어 주는 두 카드의 번호를 MapPanel 이 안다 (잠긴 쪽 길을 옅게).
            List<KeyValuePair<string, string>> links = PlaceholderMap.FindLinks(PlaceholderRegions.CreateSpecs());
            var paths = new List<Object>();
            var pathEnds = new List<int>();
            for (int i = 0; i < links.Count; i++)
            {
                paths.Add(CreateMapPath(window.transform, MapPathNamePrefix + i, positions[links[i].Key], positions[links[i].Value]));
                pathEnds.Add(cardIndex[links[i].Key]);
                pathEnds.Add(cardIndex[links[i].Value]);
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
            SetObjectArray(panel, "_paths", paths);
            SetIntArray(panel, "_pathEnds", pathEnds.ToArray());
            SetColor(panel, "_pathColor", (Color)s_mapPathColor);
            SetColor(panel, "_lockedPathColor", new Color(s_mapPathColor.r / 255f, s_mapPathColor.g / 255f, s_mapPathColor.b / 255f, MapLockedPathAlpha));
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

        // 두 카드의 마주 보는 변 사이의 띠. 지도 칸이 가로나 세로로만 이웃하므로 띠는 수평이거나 수직이다. 카드 밑으로 들어가지 않아
        // 카드의 둥근 모서리 옆으로 길이 비치지 않는다.
        private static Image CreateMapPath(Transform window, string name, Vector2 from, Vector2 to)
        {
            Image path = CreateImage(window, name, s_mapPathColor);
            path.raycastTarget = false;
            Vector2 delta = to - from;
            bool isHorizontal = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);
            var size = isHorizontal
                ? new Vector2(Mathf.Abs(delta.x) - MapCardWidth, MapPathWidth)
                : new Vector2(MapPathWidth, Mathf.Abs(delta.y) - MapCardHeight);
            Place(path.rectTransform, (from + to) * 0.5f, size);
            return path;
        }

        private static void CreateMapCard(
            Transform window, int index, RegionDefinition definition, Vector2 position, int facesPerCard, CatPoseSet heroPoses,
            List<Object> cards, List<Object> hereMarks, List<Object> lockMarks, List<Object> playerFaces,
            List<Object> residentFrames, List<Object> residentFaces)
        {
            UiStyle style = UiStyle.Current;
            float halfWidth = MapCardWidth * 0.5f;
            float halfHeight = MapCardHeight * 0.5f;

            // 판이 곧 버튼이다 (판이 탭을 받는다). 크림 바탕에 갈색 테이고, 판의 모양이 그 안의 것(그림, 누른 티)을 둥근 모서리로 자르는 마스크다.
            // 잠기면 버튼이 꺼진다.
            Image frame = CreateSlicedImage(window, MapCardNamePrefix + index, UiKit.HudSlot);
            frame.raycastTarget = true;
            Place(frame.rectTransform, position, new Vector2(MapCardWidth, MapCardHeight));
            var cardMask = frame.gameObject.AddComponent<Mask>();
            cardMask.showMaskGraphic = true;
            var button = frame.gameObject.AddComponent<Button>();
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            cards.Add(button);

            // 그림: 카드의 위쪽을 가득 채운다 (옆에 흰 띠가 없다). 그림의 비율이 그림 칸과 같다.
            var pictureSize = new Vector2(MapCardWidth, MapPictureHeight);
            var pictureCenter = new Vector2(0f, halfHeight - MapPictureHeight * 0.5f);
            Image picture = CreateImage(frame.transform, "Picture", Color.white);
            picture.sprite = definition.MapPicture;
            picture.raycastTarget = false;
            Place(picture.rectTransform, pictureCenter, pictureSize);

            // 잠김: 그림 칸을 채도를 뺀 그림(없으면 회색 막)으로 덮고, 가운데에 큰 자물쇠, 그 아래에 알약 위의 안내. 꺼진 채로 저장한다.
            var lockObject = new GameObject("Lock", typeof(RectTransform));
            lockObject.transform.SetParent(frame.transform, false);
            Place((RectTransform)lockObject.transform, pictureCenter, pictureSize);
            string lockedPath = PlaceholderMap.LockedPicturePath(definition.Id);
            Sprite lockedPicture = System.IO.File.Exists(lockedPath) ? LoadRequiredAsset<Sprite>(lockedPath) : null;
            Color32 shadeColor = style.DisabledFill;
            Image shade = CreateImage(lockObject.transform, "Shade", lockedPicture != null
                ? Color.white
                : (Color)new Color32(shadeColor.r, shadeColor.g, shadeColor.b, (byte)Mathf.RoundToInt(MapLockShade * byte.MaxValue)));
            shade.sprite = lockedPicture;
            shade.raycastTarget = false;
            Stretch(shade.rectTransform);
            Image lockIcon = CreateImage(lockObject.transform, "Icon", Color.white);
            lockIcon.sprite = UiKit.Load(UiKit.Lock);
            lockIcon.raycastTarget = false;
            Place(lockIcon.rectTransform, new Vector2(0f, MapLockIconY), new Vector2(UiKit.LockWidth, UiKit.LockHeight));
            Image hintPlate = CreatePillImage(lockObject.transform, "HintPlate");
            hintPlate.raycastTarget = false;
            Place(hintPlate.rectTransform, new Vector2(0f, MapLockHintY), new Vector2(MapLockHintWidth, MapLockHintHeight));
            CreateLocalizedText(lockObject.transform, "Hint", TextKeys.MapLocked, MapLockHintFontSize, style.Text,
                new Vector2(0f, MapLockHintY), new Vector2(MapLockHintWidth - MapCardInset, MapLockHintHeight));
            lockMarks.Add(lockObject);
            lockObject.SetActive(false);

            // 그림과 띠 사이의 선.
            Image divider = CreateImage(frame.transform, MapDividerName, style.Line);
            divider.raycastTarget = false;
            Place(divider.rectTransform, new Vector2(0f, halfHeight - MapPictureHeight), new Vector2(MapCardWidth, style.ButtonLine));

            // 띠: 이름은 왼쪽의 알약.
            float stripY = -halfHeight + MapStripHeight * 0.5f;
            Image namePlate = CreatePillImage(frame.transform, "NamePlate");
            namePlate.raycastTarget = false;
            Place(namePlate.rectTransform, new Vector2(-halfWidth + MapCardInset + MapNameWidth * 0.5f, stripY),
                new Vector2(MapNameWidth, MapNameHeight));
            TextMeshProUGUI label = CreateLocalizedText(namePlate.transform, "Name", definition.NameKey, MapNameFontSize, style.Text,
                Vector2.zero, Vector2.zero);
            Stretch(label.rectTransform);

            // 주민 얼굴: 띠의 오른쪽 끝부터 왼쪽으로. 꺼진 채로 저장하고 MapController 가 켠다.
            for (int slot = 0; slot < facesPerCard; slot++)
            {
                var center = new Vector2(halfWidth - MapCardInset - MapFaceSize * 0.5f - slot * MapFacePitch, stripY);
                Image cat = CreateMapFace(frame.transform, MapFaceNamePrefix + slot, center, MapFaceSize);
                residentFrames.Add(cat.transform.parent.gameObject);
                residentFaces.Add(cat);
                cat.transform.parent.gameObject.SetActive(false);
            }

            // 카드의 테를 그림 위에 다시 긋는다 (그림의 가장자리가 테 밑으로 들어가 카드 모서리로 잘린 것으로 보인다).
            Image outline = CreateSlicedImage(frame.transform, "Outline", UiKit.HudSlotLine);
            outline.raycastTarget = false;
            Stretch(outline.rectTransform);

            // 여기: 굵은 고른 테와 그림 왼쪽 위의 알약 하나(고양이 얼굴 + 글자). 알약은 고른 테 안쪽이다. 꺼진 채로 저장한다.
            var hereObject = new GameObject("Here", typeof(RectTransform));
            hereObject.transform.SetParent(frame.transform, false);
            Stretch((RectTransform)hereObject.transform);
            Image ring = CreateSlicedImage(hereObject.transform, "Frame", UiKit.SlotSelected);
            ring.raycastTarget = false;
            Stretch(ring.rectTransform);
            Image pill = CreatePillImage(hereObject.transform, "Pill");
            pill.raycastTarget = false;
            var pillCenter = new Vector2(
                -halfWidth + MapCardInset + MapHerePillWidth * 0.5f, halfHeight - MapCardInset - MapHerePillHeight * 0.5f);
            Place(pill.rectTransform, pillCenter, new Vector2(MapHerePillWidth, MapHerePillHeight));
            var faceCenter = new Vector2(-MapHerePillWidth * 0.5f + MapHereFaceInset + MapHereFaceSize * 0.5f, 0f);
            Image playerFace = CreateMapFace(pill.transform, MapFaceNamePrefix, faceCenter, MapHereFaceSize);
            playerFace.sprite = heroPoses.GetSprite(CatPose.Stand);
            playerFaces.Add(playerFace);
            float labelLeft = MapHereFaceInset * 2f + MapHereFaceSize;
            TextMeshProUGUI hereLabel = CreateLocalizedText(pill.transform, "Label", TextKeys.MapHere, MapHereFontSize, style.AccentText,
                Vector2.zero, Vector2.zero);
            Stretch(hereLabel.rectTransform);
            hereLabel.rectTransform.offsetMin = new Vector2(labelLeft, 0f);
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
