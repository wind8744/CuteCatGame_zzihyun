using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.UI;
using CatGames.Cats.Editor;
using CatGames.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>엔딩(`UI_Ending`)과 크레딧(`UI_Credits`)의 컷을 만든다 (허브 §11.1 의 4). 그림은 게임에 있는 것과 리본 하나다.</summary>
    internal static class CutBuilder
    {
        internal const string EndingCanvasName = "UI_Ending";
        internal const string CreditsCanvasName = "UI_Credits";

        private const int Order = 30;
        private const string BackdropName = "Backdrop";

        // 컷의 그림이 선 바닥의 높이 (화면 가운데에서)
        private const float FloorY = -250f;
        private const float HorizonY = 0.5f;
        private const float BoardHeight = 26f;

        // 벽의 가구와 장식. 주인공의 뒤로 물러나 보이게 벽의 색에 반쯤 녹인다. 깃발 줄은 잔치의 표시라 조금 더 또렷하다.
        private const float WallFade = 0.6f;
        private const float BuntingFade = 0.7f;
        private const float FurnitureScale = 1.6f;
        private const string LivingGroup = "Living";
        private const string BuntingName = "Bunting";

        // 건너뛰기 단추의 가운데 (화면 위에서). 깃발 줄은 그 바로 밑에 건다: 단추의 반 높이와 틈만큼 더 내려서.
        private const float SkipDrop = 88f;
        private const float BuntingDrop = SkipDrop + CardBuilder.MinTouch * 0.5f + 14f;

        // 책장: 가운데의 책 칸이 되풀이된다. 폰에서는 오른쪽 끝이 화면 밖으로 나간다.
        private const float ShelfX = 150f;
        private const int ShelfBays = 3;

        private static readonly Vector2 Middle = CardBuilder.Middle;
        private static readonly Color32 RoomWall = new Color32(250, 224, 200, 255);

        public static CutShow BuildEnding()
        {
            RectTransform canvas = CreateShow(EndingCanvasName, RoomWall);
            RectTransform bunting = BuildRoom(canvas);
            RectTransform[] cuts =
            {
                Podium(Cut(canvas, 1)), Prize(Cut(canvas, 2)), Mochi(Cut(canvas, 3)), Nabi(Cut(canvas, 4)), Kkami(Cut(canvas, 5)),
            };

            // 까미는 이 게임에서 거의 울지 않는다 (cat-roster.md). 마지막 컷에서 한 번 운다.
            CutShow show = Finish(
                canvas, cuts,
                new[] { BalanceReport.Hero, null, BalanceReport.Mochi, BalanceReport.Nabi, BalanceReport.Kkami },
                new[] { CatVoiceId.Happy, CatVoiceId.Happy, CatVoiceId.Startle, CatVoiceId.Happy, CatVoiceId.Meow });
            AlsoFit(canvas, bunting);
            return show;
        }

        public static CutShow BuildCredits()
        {
            RectTransform canvas = CreateShow(CreditsCanvasName, UiPalette.Cream);
            RectTransform sources = Sources(Page(canvas, 2), out Button licenses);
            RectTransform[] cuts = { Cast(Page(canvas, 1)), sources, Thanks(Page(canvas, 3)) };
            CutShow show = Finish(canvas, cuts, new string[cuts.Length], new CatVoiceId[cuts.Length], licenses);
            BuildLicenses(canvas, licenses);
            return show;
        }

        // 글꼴 라이선스의 전문. 손가락으로 밀어 읽는다.
        private static void BuildLicenses(RectTransform canvas, Button open)
        {
            const float Width = 880f;
            const float Height = 1290f;
            RectTransform screen = CardBuilder.Screen(canvas, "Licenses");
            screen.GetComponentInChildren<Image>().raycastTarget = true;
            Image card = SceneKit.CreateImage(screen, "Card", CardBuilder.Panel, Middle, Vector2.zero, new Vector2(1000f, 1640f));
            RectTransform view = SceneKit.CreateRect(card.transform, "View", Middle, new Vector2(0f, 110f), new Vector2(Width, Height));
            view.gameObject.AddComponent<RectMask2D>();

            // 보이지 않는 판이 손가락을 받는다
            var plate = view.gameObject.AddComponent<Image>();
            plate.color = Color.clear;
            plate.canvasRenderer.cullTransparentMesh = true;
            RectTransform body = SceneKit.CreateRect(view, "Text", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(Width, Height));
            body.pivot = new Vector2(0.5f, 1f);
            TextMeshProUGUI text = SceneKit.AddWrittenText(body, 40f, 40f, UiPalette.Ink);
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.Normal;
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = body;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;
            Button close = SceneKit.CreateButton(
                card.transform, "CloseButton", MakjaStrings.SettingsClose, CardBuilder.Primary, SoundId.UiBack, Middle, new Vector2(0f, -676f), new Vector2(560f, 164f),
                CardBuilder.ButtonFont, UiPalette.Ink);

            var page = new SerializedObject(canvas.gameObject.AddComponent<LicensePage>());
            SceneKit.SetObject(page, "_content", screen.gameObject);
            SceneKit.SetObject(page, "_openButton", open);
            SceneKit.SetObject(page, "_closeButton", close);
            SceneKit.SetObject(page, "_scroll", scroll);
            SceneKit.SetObject(page, "_text", text);
            SceneKit.SetObjects(page, "_licenses", System.Array.ConvertAll(MakjaPaths.FontLicenses, path => (Object)MakjaDataBuilder.LoadRequired<TextAsset>(path)));
            SceneKit.SetObject(page, "_keysBehind", canvas.GetComponent<KeyMenu>());
            SceneKit.SetObject(page, "_skipBehind", canvas.Find("SkipButton").gameObject);
            page.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.AddKeyMenu(screen, close, close, close);
            AlsoFit(canvas, card.transform);
            screen.gameObject.SetActive(false);
        }

        // Finish 가 넣은 목록의 뒤에 하나를 더 세이프에어리어에 맞춘다
        private static void AlsoFit(RectTransform canvas, Transform target)
        {
            var fitter = new SerializedObject(canvas.GetComponent<SafeAreaFitter>());
            SerializedProperty targets = SceneKit.Find(fitter, "_targets");
            targets.arraySize++;
            targets.GetArrayElementAtIndex(targets.arraySize - 1).objectReferenceValue = target;
            fitter.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform CreateShow(string name, Color wall)
        {
            RectTransform canvas = SceneKit.CreateCanvas(name, Order, true);
            RectTransform backdrop = SceneKit.CreateRect(canvas, BackdropName, Vector2.zero, Vector2.zero, Vector2.zero);
            backdrop.anchorMax = Vector2.one;
            backdrop.gameObject.AddComponent<Image>().color = wall;
            return canvas;
        }

        private static CutShow Finish(RectTransform canvas, RectTransform[] cuts, string[] voices, CatVoiceId[] voiceIds, params Button[] inside)
        {
            // 컷의 뒤에 깐다: 그림은 누름을 받지 않고 지나 보내고, 컷 안의 단추가 있으면 그것이 먼저다
            Button next = HudBuilder.CreateSkipArea(canvas);
            next.transform.SetSiblingIndex(canvas.Find(BackdropName).GetSiblingIndex() + 1);
            RectTransform hint = SceneKit.CreateRect(canvas, "Hint", new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(800f, 70f));
            SceneKit.AddLabel(hint, MakjaStrings.CardSkip, CardBuilder.SmallFont, 38f, UiPalette.Ink);
            Button skip = SceneKit.CreateButton(
                canvas, "SkipButton", MakjaStrings.PracticeSkip, CardBuilder.Secondary, SoundId.UiBack, HudBuilder.TopRight, new Vector2(-170f, -SkipDrop), new Vector2(290f, CardBuilder.MinTouch),
                CardBuilder.SmallFont, UiPalette.Ink);

            var component = canvas.gameObject.AddComponent<CutShow>();
            var show = new SerializedObject(component);
            SceneKit.SetObjects(show, "_cuts", System.Array.ConvertAll(cuts, cut => (Object)cut.gameObject));
            SceneKit.SetObjects(show, "_voices", System.Array.ConvertAll(voices, cat => cat == null ? null : (Object)MakjaDataBuilder.LoadRequired<CatVoice>(CatVoiceBuilder.VoicePath(cat))));
            SerializedProperty ids = SceneKit.Find(show, "_voiceIds");
            ids.arraySize = voiceIds.Length;
            for (int i = 0; i < voiceIds.Length; i++) ids.GetArrayElementAtIndex(i).intValue = (int)voiceIds[i];
            SceneKit.SetObject(show, "_nextButton", next);
            SceneKit.SetObject(show, "_skipButton", skip);
            SceneKit.SetObject(show, "_hint", HudBuilder.Group(hint, 0f));
            show.ApplyModifiedPropertiesWithoutUndo();
            SceneKit.AddKeyMenu(canvas, next, skip, inside);

            var fitted = new System.Collections.Generic.List<Component>(cuts) { hint, skip };
            SceneKit.Fit(canvas, fitted.ToArray());
            canvas.gameObject.SetActive(false);
            return component;
        }

        // 결승이 열린 거실. 벽의 것을 먼저 그려 가구의 발밑을 바닥과 걸레받이가 덮는다. 깃발 줄을 돌려준다 (세이프에어리어를 따른다).
        private static RectTransform BuildRoom(RectTransform canvas)
        {
            Transform backdrop = canvas.Find(BackdropName);
            RectTransform bunting = BuildWall(backdrop);
            Image floor = SceneKit.CreateImage(backdrop, BackdropName, MakjaViewBuilder.LoadSprite(LivingGroup, "SPR_LivingGround_A"), Vector2.zero, Vector2.zero, Vector2.zero);
            floor.rectTransform.anchorMax = new Vector2(1f, HorizonY);
            floor.type = Image.Type.Tiled;
            Image board = SceneKit.CreateRect(backdrop, BackdropName, new Vector2(0f, HorizonY), Vector2.zero, new Vector2(0f, BoardHeight)).gameObject.AddComponent<Image>();
            board.rectTransform.anchorMax = new Vector2(1f, HorizonY);
            board.color = UiPalette.Ink;
            Picture(backdrop, LivingGroup, "SPR_Living_Rug", 0f, FloorY - 30f, 2f).name = BackdropName;
            return bunting;
        }

        // 빈 벽을 채운다: 왼쪽은 캣타워, 오른쪽은 책장과 그 위의 화분, 위에는 결승의 깃발 줄. 가운데는 주인공의 자리라 비운다.
        // 가구는 지평선에서, 깃발 줄은 화면 위에서 잰다: 화면이 길어지면 둘의 사이만 벌어진다.
        private static RectTransform BuildWall(Transform backdrop)
        {
            Sprite banner = MakjaViewBuilder.LoadSprite("Common", "SPR_FinishArch_Banner");
            Image bunting = SceneKit.CreateImage(backdrop, BuntingName, banner, HudBuilder.Top, Vector2.zero, banner.rect.size);
            bunting.rectTransform.pivot = HudBuilder.Top;
            bunting.rectTransform.anchoredPosition = new Vector2(0f, -BuntingDrop);
            Fade(bunting, BuntingFade);

            Stand(backdrop, LivingGroup, "SPR_Living_CatTower", -350f, 0f, FurnitureScale);

            // iPad 의 넓은 옆자리에만 보인다 (폰에서는 화면 밖이다)
            Stand(backdrop, LivingGroup, "SPR_Living_Plant", -650f, 0f, 1.4f);

            Image shelf = Stand(backdrop, LivingGroup, "SPR_LivingChoke_Shelf", ShelfX, 0f, FurnitureScale);
            Vector4 border = shelf.sprite.border;
            float bay = shelf.sprite.rect.width - border.x - border.z;
            shelf.type = Image.Type.Tiled;
            shelf.pixelsPerUnitMultiplier = 1f / FurnitureScale;
            shelf.rectTransform.pivot = new Vector2(0f, shelf.rectTransform.pivot.y);
            shelf.rectTransform.sizeDelta = new Vector2((border.x + border.z + bay * ShelfBays) * FurnitureScale, shelf.rectTransform.sizeDelta.y);

            // 책장의 위에 놓인 것. 털실 바구니도 iPad 에서만 보인다.
            float top = shelf.rectTransform.sizeDelta.y * (1f - shelf.rectTransform.pivot.y);
            Stand(backdrop, "Alley", "SPR_Alley_FlowerPot_B", ShelfX + 250f, top, 1.3f);
            Stand(backdrop, LivingGroup, "SPR_Living_YarnBasket", ShelfX + 482f, top, 1.3f);
            return bunting.rectTransform;
        }

        // 벽에 붙여 세운 것 하나. 그림의 발(피벗)이 걸레받이의 윗변에서 lift 만큼 위에 선다.
        private static Image Stand(Transform backdrop, string group, string sprite, float x, float lift, float scale)
        {
            Sprite picture = MakjaViewBuilder.LoadSprite(group, sprite);
            Image prop = SceneKit.CreateImage(backdrop, BackdropName, picture, new Vector2(0.5f, HorizonY), Vector2.zero, picture.rect.size * scale);
            prop.rectTransform.pivot = new Vector2(0.5f, picture.pivot.y / picture.rect.height);
            prop.rectTransform.anchoredPosition = new Vector2(x, BoardHeight * 0.5f + lift);
            Fade(prop, WallFade);
            return prop;
        }

        private static void Fade(Image prop, float alpha)
        {
            prop.color = new Color(1f, 1f, 1f, alpha);
        }

        private static RectTransform Cut(RectTransform canvas, int number)
        {
            RectTransform cut = SceneKit.CreateRect(canvas, "Cut" + number, Middle, Vector2.zero, Vector2.zero);
            Image plate = SceneKit.CreateImage(cut, "Caption", CardBuilder.Panel, Middle, new Vector2(0f, -620f), new Vector2(1000f, 290f));
            string key = MakjaStrings.EndingPrefix + number;
            CardBuilder.Label(plate.transform, "Line1", key + ".1", new Vector2(0f, 52f), new Vector2(880f, 80f), 56f, UiPalette.Ink);
            CardBuilder.Label(plate.transform, "Line2", key + ".2", new Vector2(0f, -38f), new Vector2(880f, 70f), 50f, UiPalette.SoftInk);
            return cut;
        }

        private static RectTransform Podium(RectTransform cut)
        {
            // 가운데가 두 단, 양옆이 한 단인 상자 시상대
            const float Box = 270f;
            const float BoxHeight = 190f;
            StackBox(cut, -Box, FloorY, Box);
            StackBox(cut, Box, FloorY, Box);
            StackBox(cut, 0f, FloorY, Box);
            StackBox(cut, 0f, FloorY + BoxHeight, Box);
            CardBuilder.Portrait(cut, BalanceReport.Nabi, CatPose.Stand, new Vector2(Box + 20f, FloorY + BoxHeight + 130f), 260f, 0.5f);
            CardBuilder.Portrait(cut, BalanceReport.Mochi, CatPose.Stand, new Vector2(-Box - 20f, FloorY + BoxHeight + 134f), 280f, 0.2f);
            CardBuilder.Portrait(cut, BalanceReport.Kkami, CatPose.Happy, new Vector2(96f, FloorY + BoxHeight * 2f + 140f), 270f, 0.8f);
            Image hero = CardBuilder.Portrait(cut, BalanceReport.Hero, CatPose.Happy, new Vector2(-80f, FloorY + BoxHeight * 2f + 155f), 320f, 0f);
            TitleBuilder.AddHeroFace(hero, CatPose.Happy);
            TitleBuilder.AddFlag(hero, new Vector2(150f, 186f));

            string[] confetti = { "SPR_Confetti_FishBone", "SPR_Confetti_Mint", "SPR_Confetti_Pink" };
            for (int i = 0; i < 14; i++)
            {
                float x = -460f + i * 71f;
                float y = 470f + (i * 5 % 7) * 34f;
                Image piece = Picture(cut, "Fx", confetti[i % confetti.Length], x, y, 1.5f);
                piece.transform.localRotation = Quaternion.Euler(0f, 0f, i * 47f);
            }

            return cut;
        }

        private static RectTransform Prize(RectTransform cut)
        {
            Image burst = Picture(cut, "Fx", "SPR_WordSticker_Burst", 0f, FloorY + 230f, 1f);
            burst.rectTransform.sizeDelta = new Vector2(980f, 660f);
            burst.gameObject.AddComponent<PopIn>();
            Vacuum(cut, 0f, FloorY + 200f, 3.4f);
            return cut;
        }

        private static RectTransform Mochi(RectTransform cut)
        {
            Vacuum(cut, 270f, FloorY + 20f, 2.2f);
            TitleBuilder.TitleCat(cut, BalanceReport.Mochi, -250f, FloorY + 180f, 500f, 0f, CatPose.Sad);
            Picture(cut, "Fx", "SPR_Warning_Idle", -60f, FloorY + 420f, 1.5f);
            return cut;
        }

        private static RectTransform Nabi(RectTransform cut)
        {
            // 상자의 앞면이 나비의 아래를 가린다
            Vacuum(cut, -320f, FloorY, 1.5f);
            CardBuilder.Portrait(cut, BalanceReport.Nabi, CatPose.Happy, new Vector2(150f, FloorY + 270f), 400f, 0f);
            StackBox(cut, 150f, FloorY, 480f);
            return cut;
        }

        private static RectTransform Kkami(RectTransform cut)
        {
            TitleBuilder.TitleCat(cut, BalanceReport.Kkami, 0f, FloorY + 240f, 620f, 0f);
            Image burst = Picture(cut, "Fx", "SPR_HitStar_Small", 250f, FloorY + 480f, 1.6f);
            burst.gameObject.AddComponent<PopIn>();
            return cut;
        }

        private static void Vacuum(Transform cut, float x, float y, float scale)
        {
            Image vacuum = Picture(cut, "Props", "SPR_Vacuum_Ride", x, y, scale);
            Image bow = SceneKit.CreateImage(vacuum.transform, "Bow", "SPR_Ribbon_Bow", new Vector2(0.5f, 0.8f), Vector2.zero, new Vector2(80f, 60f) * scale);
            bow.preserveAspect = true;
        }

        private static void StackBox(Transform cut, float x, float bottom, float width)
        {
            Sprite sprite = MakjaViewBuilder.LoadSprite("Props", "SPR_Box_Worn");
            var size = new Vector2(width, width * sprite.rect.height / sprite.rect.width);
            SceneKit.CreateImage(cut, "Box", sprite, Middle, new Vector2(x, bottom + size.y * 0.5f), size);
        }

        private static Image Picture(Transform parent, string group, string name, float x, float y, float scale)
        {
            Sprite sprite = MakjaViewBuilder.LoadSprite(group, name);
            return SceneKit.CreateImage(parent, name, sprite, Middle, new Vector2(x, y), sprite.rect.size * scale);
        }

        private static RectTransform Page(RectTransform canvas, int number)
        {
            RectTransform page = SceneKit.CreateRect(canvas, "Page" + number, Middle, Vector2.zero, Vector2.zero);
            SceneKit.CreateImage(page, "Card", CardBuilder.Panel, Middle, Vector2.zero, new Vector2(1000f, 1360f));
            return page;
        }

        private static RectTransform Cast(RectTransform page)
        {
            CardBuilder.Label(page, "Title", MakjaStrings.CreditsCast, new Vector2(0f, 560f), new Vector2(820f, 120f), CardBuilder.TitleFont * 0.85f, UiPalette.Ink);
            string[] cats = { BalanceReport.Hero, BalanceReport.Mochi, BalanceReport.Nabi, BalanceReport.Kkami };
            for (int i = 0; i < cats.Length; i++)
            {
                var at = new Vector2(i % 2 == 0 ? -220f : 220f, i < 2 ? 240f : -280f);
                Image cat = TitleBuilder.TitleCat(page, cats[i], at.x, at.y, 380f, i * 0.25f);
                if (cats[i] == BalanceReport.Hero) TitleBuilder.AddHeroFace(cat, CatPose.Stand);
                CardBuilder.Label(page, "Name_" + cats[i], MakjaStrings.CatPrefix + cats[i], at - new Vector2(0f, 232f), new Vector2(380f, 80f), 60f, UiPalette.Ink);
            }

            // 그림자가 카드의 밑으로 들어가지 않게 카드를 맨 뒤로 보낸다
            page.Find("Card").SetAsFirstSibling();
            return page;
        }

        // 허브 §16 의 표와 같은 항목
        private static RectTransform Sources(RectTransform page, out Button licenses)
        {
            float y = 570f;
            Heading(page, MakjaStrings.CreditsCatArt, ref y);
            Line(page, MakjaStrings.CreditsCatArtModel, UiPalette.Ink, ref y);
            Line(page, MakjaStrings.CreditsCatArtLicense, UiPalette.SoftInk, ref y);
            Line(page, MakjaStrings.CreditsCatArtTools, UiPalette.Ink, ref y);
            Line(page, MakjaStrings.CreditsCatArtToolsLicense, UiPalette.SoftInk, ref y);
            Heading(page, MakjaStrings.CreditsDrawn, ref y);
            Line(page, MakjaStrings.CreditsDrawnBy, UiPalette.SoftInk, ref y);
            Heading(page, MakjaStrings.CreditsSound, ref y);
            Line(page, MakjaStrings.CreditsSoundBy, UiPalette.SoftInk, ref y);
            Heading(page, MakjaStrings.CreditsFonts, ref y);
            Line(page, MakjaStrings.CreditsFontJua, UiPalette.SoftInk, ref y);
            Line(page, MakjaStrings.CreditsFontEnglish, UiPalette.SoftInk, ref y);
            Line(page, MakjaStrings.CreditsFontLiberation, UiPalette.SoftInk, ref y);
            licenses = SceneKit.CreateButton(
                page, "LicensesButton", MakjaStrings.CreditsLicenses, CardBuilder.Secondary, SoundId.UiTap, Middle, new Vector2(0f, -556f), new Vector2(640f, CardBuilder.MinTouch),
                CardBuilder.BodyFont, UiPalette.Ink);
            return page;
        }

        private static void Heading(Transform page, string key, ref float y)
        {
            y -= 38f;
            CardBuilder.Label(page, key, key, new Vector2(0f, y), new Vector2(840f, 84f), 64f, UiPalette.Ink);
            y -= 80f;
        }

        private static void Line(Transform page, string key, Color color, ref float y)
        {
            CardBuilder.Label(page, key, key, new Vector2(0f, y), new Vector2(860f, 60f), 44f, color);
            y -= 64f;
        }

        private static RectTransform Thanks(RectTransform page)
        {
            Image hero = TitleBuilder.TitleCat(page, BalanceReport.Hero, 0f, 130f, 620f, 0f, CatPose.Happy);
            TitleBuilder.AddHeroFace(hero, CatPose.Happy);
            CardBuilder.Label(page, "Title", MakjaStrings.CreditsThanks, new Vector2(0f, -330f), new Vector2(860f, 100f), 68f, UiPalette.Ink);
            CardBuilder.Label(page, "Note", MakjaStrings.CreditsThanksNote, new Vector2(0f, -440f), new Vector2(860f, 70f), CardBuilder.BodyFont, UiPalette.SoftInk);
            page.Find("Card").SetAsFirstSibling();
            return page;
        }
    }
}
