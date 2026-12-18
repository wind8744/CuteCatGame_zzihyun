using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.Sim.Stickers;
using CatGames.CatMakja.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>스티커의 그림 모음(SO_StickerAlbum_Main), 스티커북(`UI_Stickers`), 엔딩 뒤에 열린 것을 알리는 카드(`UI_Opening`)를 만든다.</summary>
    internal static class StickerPageBuilder
    {
        internal const string CanvasName = "UI_Stickers";
        internal const string OpeningCanvasName = "UI_Opening";

        private const int Columns = 4;
        private const int CatPictureMark = '@';
        private const string UiGroup = "UI";
        private const string SpritePrefix = "SPR_";
        private const string EdgePrefix = "SPR_StickerEdge_";
        private const float ColumnGap = 226f;
        private const float RowGap = 166f;
        private const float FirstRowY = 560f;

        // 스티커의 큰 그림은 칸의 높이의 이만큼을 채운다
        private const float PictureFill = 0.8f;
        private static readonly Vector2 CellSize = new Vector2(212f, 152f);

        private static readonly Vector2 Middle = CardBuilder.Middle;

        // StickerId 의 순서: 큰 그림과 귀퉁이의 작은 그림. "@고양이/자세" 는 자세 그림이고 나머지는 "묶음/그림" 이다.
        private static readonly (StickerId Id, string Picture, string Badge)[] Art =
        {
            (StickerId.Untouched, "@Hero/Walk", "Props/SPR_FishFlag_A"),
            (StickerId.PhotoFinish, "UI/SPR_Icon_Clock", "Fx/SPR_HitStar_Big"),
            (StickerId.LastInch, "@Kkami/Stand", "Alley/SPR_Alley_FinishLine"),
            (StickerId.HeavyCounter, "Fx/SPR_HitStar_Big", "@Hero/Happy"),
            (StickerId.TripleStrike, "@Nabi/Sad", "Fx/SPR_HitStar_Big"),
            (StickerId.YarnReturn, "UI/SPR_Icon_Yarn", "Fx/SPR_HitStar_Small"),
            (StickerId.BoxWall, "Props/SPR_Box_Dented", "Fx/SPR_FrontGuard_Arc"),
            (StickerId.SpringOver, "Props/SPR_Spring_Popped", "@Hero/Happy"),
            (StickerId.CucumberCombo, "UI/SPR_Icon_Cucumber", "Fx/SPR_HitStar_Big"),
            (StickerId.VacuumSweep, "UI/SPR_Icon_Vacuum", "@Hero/Stand"),
            (StickerId.NewGap, "Alley/SPR_AlleyBoxPile_3", "@Hero/Walk"),
            (StickerId.OwnGoal, "@Nabi/Walk", "Props/SPR_FishFlag_A"),
            (StickerId.OwnCucumber, "@Hero/Sad", "UI/SPR_Icon_Cucumber"),
            (StickerId.BowledPartner, "@Mochi/Sad", "Fx/SPR_HitStar_Small"),
            (StickerId.VacuumCrash, "UI/SPR_Icon_Vacuum", "Fx/SPR_Warning_Idle"),
            (StickerId.LentSpring, "UI/SPR_Icon_Spring", "@Mochi/Happy"),
            (StickerId.FellAndFinished, "@Hero/Sleep", "Props/SPR_FishFlag_A"),
            (StickerId.PassingHelp, "Market/SPR_Boot_Stand", "@Mochi/Sad"),
            (StickerId.Champion, "@Hero/Happy", "UI/SPR_Ribbon_Bow"),
            (StickerId.NoGentle, "UI/SPR_Icon_Gentle", "UI/SPR_Stamp_Won"),
            (StickerId.SpicyCrown, "UI/SPR_Icon_Crown", null),
            (StickerId.DailyWin, "UI/SPR_Stamp_Won", null),
            (StickerId.EveryItem, "UI/SPR_Icon_Box", "UI/SPR_Icon_Yarn"),
            (StickerId.EveryCourse, "Props/SPR_FishFlag_A", "UI/SPR_Icon_Clock"),
        };

        public static void BuildAlbum()
        {
            var pictures = new Object[StickerSet.StickerCount];
            var badges = new Object[StickerSet.StickerCount];
            var pictureEdges = new Object[StickerSet.StickerCount];
            var badgeEdges = new Object[StickerSet.StickerCount];
            foreach ((StickerId id, string picture, string badge) in Art)
            {
                pictures[(int)id] = Load(picture);
                badges[(int)id] = badge == null ? null : Load(badge);
                pictureEdges[(int)id] = EdgeOf((Sprite)pictures[(int)id]);
                badgeEdges[(int)id] = badge == null ? null : EdgeOf((Sprite)badges[(int)id]);
            }

            int missing = Array.IndexOf(pictures, null);
            if (missing >= 0) throw new InvalidOperationException("스티커의 그림이 없다: " + (StickerId)missing);
            var album = new SerializedObject(MakjaDataBuilder.LoadOrCreate<StickerAlbumAsset>(MakjaPaths.StickerAlbum));
            SceneKit.SetObjects(album, "_pictures", pictures);
            SceneKit.SetObjects(album, "_badges", badges);
            SceneKit.SetObjects(album, "_pictureEdges", pictureEdges);
            SceneKit.SetObjects(album, "_badgeEdges", badgeEdges);
            album.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>그 그림의 흰 종이 테두리. 그림 파이프라인의 art_backing.py 가 이 표의 그림마다 같은 이름 규칙으로 만든다.</summary>
        internal static Sprite EdgeOf(Sprite picture)
        {
            string name = EdgePrefix + picture.name.Substring(SpritePrefix.Length).Replace("_", string.Empty);
            return MakjaViewBuilder.LoadSprite(UiGroup, name);
        }

        private static Sprite Load(string path)
        {
            string[] parts = path.TrimStart((char)CatPictureMark).Split('/');
            if (path[0] != CatPictureMark) return MakjaViewBuilder.LoadSprite(parts[0], parts[1]);
            CatLookAsset look = MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(parts[0])).Look;
            return look.GetPicture((CatPose)Enum.Parse(typeof(CatPose), parts[1]));
        }

        public static StickerPage Build(int order)
        {
            RectTransform canvas = SceneKit.CreateCanvas(CanvasName, order, true);
            Image card = CardBuilder.Card(canvas, Vector2.zero, new Vector2(1000f, 1700f));
            Transform root = card.transform;
            CardBuilder.Label(root, "Title", MakjaStrings.StickersTitle, new Vector2(0f, 772f), new Vector2(820f, 100f), CardBuilder.TitleFont * 0.8f, UiPalette.Ink);

            string[] kinds = Enum.GetNames(typeof(StickerKind));
            Color[] fills = { UiPalette.AllyFill, UiPalette.EnemyFill, UiPalette.Mint };
            var counts = new Object[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                Image plate = SceneKit.CreateImage(root, "Kind_" + kinds[i], CardBuilder.InnerPanel, Middle, new Vector2((i - 1) * 303f, 686f), new Vector2(288f, 78f));
                plate.color = fills[i];
                CardBuilder.Label(plate.transform, "Label", MakjaStrings.StickerKindPrefix + kinds[i], new Vector2(-50f, 0f), new Vector2(164f, 56f), CardBuilder.SmallFont, UiPalette.Ink);
                counts[i] = SceneKit.AddNumber(SceneKit.CreateRect(plate.transform, "Count", Middle, new Vector2(86f, 0f), new Vector2(100f, 56f)), 42f, UiPalette.SoftInk);
            }

            var album = MakjaDataBuilder.LoadRequired<StickerAlbumAsset>(MakjaPaths.StickerAlbum);
            var buttons = new Button[StickerSet.StickerCount];
            var pictures = new Object[StickerSet.StickerCount];
            for (int i = 0; i < buttons.Length; i++)
            {
                var id = (StickerId)i;
                var position = new Vector2((i % Columns - (Columns - 1) * 0.5f) * ColumnGap, FirstRowY - i / Columns * RowGap);
                Image plate = SceneKit.CreateImage(root, "Sticker_" + id, CardBuilder.InnerPanel, Middle, position, CellSize);
                plate.color = fills[(int)StickerAlbumAsset.KindOf(id)];
                buttons[i] = SceneKit.AddPlainButton(plate, SoundId.UiTap);
                pictures[i] = CardBuilder.AddPicture(plate.transform, "Picture", new Vector2(-8f, 0f), CellSize.y * PictureFill);
            }

            Image pointer = SceneKit.CreateImage(buttons[0].transform, "Pointer", "SPR_Focus_Ring", Vector2.zero, Vector2.zero, Vector2.zero);
            pointer.rectTransform.anchorMax = Vector2.one;
            pointer.rectTransform.offsetMin = new Vector2(-7f, -7f);
            pointer.rectTransform.offsetMax = new Vector2(7f, 7f);

            Image detail = SceneKit.CreateImage(root, "Detail", CardBuilder.InnerPanel, Middle, new Vector2(0f, -490f), new Vector2(900f, 216f));
            StickerPicture picked = CardBuilder.AddPicture(detail.transform, "Picture", new Vector2(-342f, 0f), 150f);
            TextMeshProUGUI name = CardBuilder.Label(detail.transform, "Name", MakjaStrings.StickerPrefix + StickerId.Untouched, new Vector2(82f, 62f), new Vector2(660f, 74f), 56f, UiPalette.Ink);
            TextMeshProUGUI how = CardBuilder.Label(
                detail.transform, "How", MakjaStrings.StickerHowPrefix + StickerId.Untouched, new Vector2(82f, -34f), new Vector2(660f, 108f), CardBuilder.SmallFont, UiPalette.SoftInk, 36f);
            how.textWrappingMode = TextWrappingModes.Normal;
            how.alignment = TextAlignmentOptions.Midline;
            Button back = SceneKit.CreateButton(
                root, "BackButton", MakjaStrings.CupBack, CardBuilder.Secondary, SoundId.UiBack, Middle, new Vector2(0f, -704f), new Vector2(360f, CardBuilder.MinTouch), CardBuilder.BodyFont, UiPalette.Ink);

            var component = canvas.gameObject.AddComponent<StickerPage>();
            var page = new SerializedObject(component);
            SceneKit.SetObject(page, "_album", album);
            SceneKit.SetObjects(page, "_buttons", buttons);
            SceneKit.SetObjects(page, "_pictures", pictures);
            SceneKit.SetObject(page, "_pointer", pointer.rectTransform);
            SceneKit.SetObjects(page, "_counts", counts);
            SceneKit.SetObject(page, "_pickedPicture", picked);
            SceneKit.SetObject(page, "_name", name.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObject(page, "_how", how.GetComponent<LocalizeStringEvent>());
            SceneKit.SetObject(page, "_backButton", back);
            SceneKit.SetKeys(page, ("_namePrefix", MakjaStrings.StickerPrefix), ("_howPrefix", MakjaStrings.StickerHowPrefix));
            page.ApplyModifiedPropertiesWithoutUndo();
            var keys = new Button[buttons.Length + 1];
            buttons.CopyTo(keys, 0);
            keys[buttons.Length] = back;
            SceneKit.AddKeyMenu(canvas, back, back, keys);

            // 리본으로 묶은 앨범
            RectTransform topper = CardBuilder.Topper(canvas, card, 116f);
            CardBuilder.Decor(topper, "UI", "SPR_Ribbon_Bow", 0f, -24f, 0.9f);
            CardBuilder.Sparrows(CardBuilder.Footer(canvas, card, 130f), 240f, -26f);
            SceneKit.Fit(canvas, card);
            canvas.gameObject.SetActive(false);
            return component;
        }

        public static OpeningCard BuildOpening(int order)
        {
            RectTransform canvas = SceneKit.CreateCanvas(OpeningCanvasName, order + 1, true);
            RectTransform content = CardBuilder.Screen(canvas, CardBuilder.ContentName);

            // 뒤의 메뉴가 눌리지 않게 바탕이 손가락을 받는다
            content.GetComponentInChildren<Image>().raycastTarget = true;
            Image card = CardBuilder.Card(content, Vector2.zero, new Vector2(980f, 1280f));
            Transform root = card.transform;
            CardBuilder.Label(root, "Title", MakjaStrings.OpeningTitle, new Vector2(0f, 525f), new Vector2(840f, 110f), 78f, UiPalette.Ink);
            Line(root, 0, "UI", "SPR_Icon_Crown", MakjaStrings.LeagueTitle, MakjaStrings.OpeningLeague);
            Line(root, 1, "UI", "SPR_Stamp_Won", MakjaStrings.DailyTitle, MakjaStrings.OpeningDaily);
            Line(root, 2, "Props", "SPR_FishFlag_A", MakjaStrings.FreeTitle, MakjaStrings.OpeningFree);
            Line(root, 3, "Fx", "SPR_HitStar_Big", MakjaStrings.StickersTitle, MakjaStrings.OpeningStickers);
            Button close = SceneKit.CreateButton(
                root, "CloseButton", MakjaStrings.OpeningClose, CardBuilder.Primary, SoundId.UiStart, Middle, new Vector2(0f, -490f), new Vector2(640f, 176f), CardBuilder.ButtonFont, UiPalette.Ink);

            var component = canvas.gameObject.AddComponent<OpeningCard>();
            var opening = new SerializedObject(component);
            SceneKit.SetObject(opening, "_closeButton", close);
            opening.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.AddKeyMenu(canvas, close, close, close);
            SceneKit.Fit(canvas, card);
            canvas.gameObject.SetActive(false);
            return component;
        }

        private static void Line(Transform root, int index, string group, string sprite, string nameKey, string noteKey)
        {
            Image plate = SceneKit.CreateImage(root, "Line" + index, CardBuilder.InnerPanel, Middle, new Vector2(0f, 352f - index * 200f), new Vector2(880f, 184f));
            Image icon = SceneKit.CreateImage(plate.transform, "Icon", MakjaViewBuilder.LoadSprite(group, sprite), Middle, new Vector2(-366f, 0f), new Vector2(120f, 120f));
            icon.preserveAspect = true;
            TextMeshProUGUI name = CardBuilder.Label(plate.transform, "Name", nameKey, new Vector2(58f, 34f), new Vector2(692f, 74f), 56f, UiPalette.Ink);
            TextMeshProUGUI note = CardBuilder.Label(plate.transform, "Note", noteKey, new Vector2(58f, -36f), new Vector2(692f, 56f), CardBuilder.SmallFont, UiPalette.SoftInk);
            name.alignment = TextAlignmentOptions.CaplineLeft;
            note.alignment = TextAlignmentOptions.CaplineLeft;
        }
    }
}
