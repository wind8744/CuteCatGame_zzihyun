using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.Cats;
using CatGames.UI.SceneBuilding;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 타이틀 씬의 화면 넷을 짠다: 창가, 꾸미기, 설정 (PoolSettingsBuilder), 크레딧 (PoolSettingsBuilder). 가장 작은 화면 (320×568) 에 꼭 맞는 상자로 짜고 나머지는 캔버스와 FitBox 가 키운다.
    /// </summary>
    internal static class PoolTitleBuilder
    {
        private const float HeadY = 252f;
        private const float SillY = -40f;

        // 꾸미기의 미리보기 틀은 3 px 이 1 pt 가 아니라 테의 굵기로 맞춘다 (그림 96 px, 테 22 px)
        private const float SashScale = 1.5f;

        // 가장 작은 화면에서도 글과 단추의 pt 가 줄지 않게 거기에 맞춘다
        private static Vector2 Smallest => new Vector2(320f, 568f);
        private static Vector2 Box => new Vector2(320f, 560f);

        internal static void Build()
        {
            UiSceneKit.CreateEventSystem(PoolPaths.UiActions);
            RectTransform canvas = UiSceneKit.CreateCanvas("UI_Title", 0, Smallest);
            var shapes = PoolArtBuilder.Load<PoolShapesAsset>(PoolPaths.PoolShapes);
            var art = PoolArtBuilder.Load<TableArtAsset>(PoolPaths.TableArt);
            var cats = PoolArtBuilder.Load<CatLooksAsset>(PoolPaths.CatLooks);
            RectTransform content = UiSceneKit.CreateFill(canvas, "Content");
            UiSceneKit.FitSafeArea(canvas, content);

            RectTransform home = UiSceneKit.CreateFill(content, "Home");
            RectTransform box = PoolUi.AddFitBox(home, "HomeBox", Box);
            TitleRoom room = AddRoom(box, shapes, art, cats);
            AddLogo(box);
            Button start = PoolUi.AddButton(box, "StartButton", PoolUi.Middle, new Vector2(0f, -124f), new Vector2(216f, 68f), GameText.TitleStart, "시작", 28f);
            PoolUi.Stress(start);
            GameObject startText = start.transform.GetChild(0).gameObject;
            TMP_Text resume = PoolUi.AddLabel(start.transform, "ResumeText", new Vector2(0f, 10f), new Vector2(212f, 34f), GameText.NightResume, "이어 하기", 26f);
            TMP_Text going = PoolUi.AddLine(start.transform, "GoingLine", new Vector2(0f, -19f), new Vector2(212f, 22f), 16f);

            // 옆 당구대 (M2 §5.1). 둘째 줄은 놀이 둘이거나 하던 판이다 (TitleScreen).
            Button carom = PoolUi.AddButton(box, "CaromButton", PoolUi.Middle, new Vector2(0f, -188f), new Vector2(216f, 52f), GameText.CaromTitle, "옆 당구대", 21f);
            var caromText = (RectTransform)carom.transform.GetChild(0);
            caromText.offsetMin = new Vector2(9f, 23f);
            caromText.offsetMax = new Vector2(-9f, -5f);
            TMP_Text caromLine = PoolUi.AddLine(carom.transform, "CaromLine", new Vector2(0f, -12f), new Vector2(200f, 20f), 15f);
            Button openLooks = PoolUi.AddButton(box, "LooksButton", PoolUi.Middle, new Vector2(-56f, -246f), new Vector2(104f, 48f), GameText.LooksTitle, "꾸미기", 21f);
            Button openSettings = PoolUi.AddButton(box, "SettingsButton", PoolUi.Middle, new Vector2(56f, -246f), new Vector2(104f, 48f), GameText.SettingsTitle, "설정", 21f);
            SaveNotice notice = PoolClockBuilder.AddNotice(box, new Vector2(0f, 269f), new Vector2(304f, 20f));

            LooksPanel looks = AddLooks(content, shapes, art, cats);
            SettingsPanel settings = PoolSettingsBuilder.AddSettings(content, shapes);
            CreditsPages credits = PoolSettingsBuilder.AddCredits(content, shapes);
            SceneFields.Fill(
                new GameObject(nameof(TitleScreen)).AddComponent<TitleScreen>(),
                ("_home", home.gameObject),
                ("_room", room),
                ("_start", start),
                ("_startText", startText),
                ("_resumeText", resume.gameObject),
                ("_going", going),
                ("_carom", carom),
                ("_caromLine", caromLine),
                ("_openLooks", openLooks),
                ("_openSettings", openSettings),
                ("_notice", notice),
                ("_looks", looks),
                ("_settings", settings),
                ("_credits", credits));
        }

        /// <summary>화면 하나의 뿌리와 상자, 맨 위의 돌아가기와 이름.</summary>
        internal static RectTransform AddPanel(Transform content, string name, string titleKey, string preview, PoolShapesAsset shapes, out RectTransform box, out Button back)
        {
            RectTransform root = UiSceneKit.CreateFill(content, name);
            box = PoolUi.AddFitBox(root, name + "Box", Box);
            PoolUi.AddShop(box);
            back = PoolClockBuilder.AddBack(box, shapes, HeadY);
            back.name = name + "BackButton";
            PoolUi.AddLabel(box, name + "Title", new Vector2(0f, HeadY), new Vector2(150f, 34f), titleKey, preview, 25f);
            return root;
        }

        // 이름은 언어마다 다른 그림이다 (Art/Pipeline/pool/pool_logo.py)
        private static void AddLogo(Transform box)
        {
            const float LogoY = 218f;
            const float CordAt = 130f;
            const float CordTop = 700f;
            foreach (float side in new[] { -CordAt, CordAt })
            {
                Image cord = PoolUi.AddImage(box, "LogoCord", new Vector2(side, LogoY + 28f + CordTop * 0.5f), new Vector2(12f, CordTop), PoolArtBuilder.Art("Title", "Title_Cord"), Color.white);
                cord.type = Image.Type.Sliced;
            }

            Image logo = PoolUi.AddImage(box, "Logo", new Vector2(0f, LogoY), new Vector2(282f, 86.5f), PoolArtBuilder.Load<Sprite>(PoolPaths.Logo(PoolStrings.KoreanCode)), Color.white);
            logo.preserveAspect = true;
            var localized = logo.gameObject.AddComponent<LocalizeSpriteEvent>();
            localized.AssetReference.SetReference(GameText.AssetTableName, GameText.LogoKey);
            var setSprite = (UnityAction<Sprite>)Delegate.CreateDelegate(typeof(UnityAction<Sprite>), logo, "set_sprite");
            UnityEventTools.AddPersistentListener(localized.OnUpdateAsset, setSprite);
        }

        // 벽은 상자를 넘쳐 화면 끝까지 간다: 창과 당구대가 벽의 단에 꼭 맞아야 해서 상자 안에 둔다
        private static Image[] AddWalls(Transform box, TableArtAsset art)
        {
            const float Wide = 2400f;
            const float Tall = 1400f;
            const float SkirtTop = -26f;
            const float SkirtHeight = 60f;
            Image wall = PoolUi.AddTiled(box, "Wall", new Vector2(0f, SkirtTop + Tall * 0.5f), new Vector2(Wide, Tall), PoolArtBuilder.Art("Title", "Title_Wall"));
            Image floor = PoolUi.AddTiled(box, "Floor", new Vector2(0f, SkirtTop - Tall * 0.5f), new Vector2(Wide, Tall), art.Floor);
            Image skirt = PoolUi.AddTiled(box, "Skirt", new Vector2(0f, SkirtTop - SkirtHeight * 0.5f), new Vector2(Wide, SkirtHeight), PoolArtBuilder.Art("Title", "Title_Skirt"));
            return new[] { wall, floor, skirt };
        }

        private static TitleRoom AddRoom(Transform box, PoolShapesAsset shapes, TableArtAsset art, CatLooksAsset cats)
        {
            var dim = new List<Object>(AddWalls(box, art));

            // 창: 유리 밖의 하늘, 오르내리는 창짝 둘, 벽에 박힌 틀
            var middle = new Vector2(-40f, 68f);
            var size = new Vector2(222f, 212f);
            const float Rim = 10f;
            const float SkyHeight = 196f;
            RectTransform window = UiSceneKit.CreateRect(box, "Window", PoolUi.Middle, middle, size - Vector2.one * (Rim * 2f));
            window.gameObject.AddComponent<RectMask2D>();
            Image sky = PoolUi.AddImage(window, "Sky", Vector2.zero, new Vector2(SkyHeight * 2f, SkyHeight), art.Sky(NightSky.Dusk), Color.white);
            Image moon = PoolUi.AddImage(sky.transform, "Moon", Vector2.zero, Vector2.one, art.Moon(NightSky.Dusk), Color.white);
            moon.rectTransform.anchorMin = moon.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            float half = size.y * 0.5f - 11f;
            Image lower = AddSash(window, "SashLower", new Vector2(0f, -half * 0.5f), new Vector2(size.x - Rim * 2f, half + 4f), "Title", "Title_Sash");
            Image upper = AddSash(window, "SashUpper", new Vector2(0f, half * 0.5f), new Vector2(size.x - Rim * 2f, half + 6f), "Title", "Title_Sash");
            Image frame = AddSash(box, "WindowFrame", middle, size, "Title", "Title_Frame");
            Image sign = Prop(box, "TitleSign", "Title_Sign", new Vector2(-46f, 125f));
            Image clock = Prop(box, "TitleClock", "Title_Clock", new Vector2(114f, 146f));
            Image hand = Prop(box, "ClockHand", "Title_ClockHand", new Vector2(114f, 146f));
            hand.rectTransform.pivot = new Vector2(0.5f, 0.25f);
            hand.rectTransform.anchoredPosition = clock.rectTransform.anchoredPosition;
            Image rack = Prop(box, "TitleRack", "Title_Rack", new Vector2(114f, 34f));
            dim.AddRange(new Object[] { lower, upper, frame, sign, clock, hand, rack });

            Image table = AddTable(box, shapes, art);
            dim.Add(table);
            dim.Add(AddSill(box, new Vector2(middle.x, SillY - 4f), 244f, art));

            Image cat = PoolUi.AddImage(box, "TitleCat", new Vector2(-92f, SillY + 67f), Vector2.one * 136f, cats.Mine(FurChoice.Cheese).Poses.GetSprite(CatPose.Stand), Color.white);
            cat.preserveAspect = true;
            Image chalk = PoolUi.AddImage(box, "TitleChalk", new Vector2(30f, SillY + 17f), Vector2.one * 28f, art.Chalk(ChalkChoice.Blue), Color.white);

            // 흰 공까지 걸어 올라간 발자국. 천의 가운데는 단추 넷이 쓰므로 왼쪽 가장자리로 간다.
            var prints = new Object[6];
            for (int i = 0; i < prints.Length; i++)
            {
                const float Step = 20f;
                Image print = PoolUi.AddImage(box, "TitlePrint" + i, new Vector2(i % 2 == 0 ? -128f : -117f, -226f + Step * i), Vector2.one * 13f, shapes.PawPrint, PoolPalette.ChalkOf(ChalkChoice.Blue));
                prints[i] = print;
            }

            foreach ((int ball, Vector2 place) in new[] { (0, new Vector2(-122f, -94f)), (3, new Vector2(122f, -152f)), (5, new Vector2(123f, -214f)) })
            {
                PoolUi.AddImage(box, "TitleBall" + ball, place, Vector2.one * 25f, art.Ball(ball), Color.white);
            }

            var room = window.gameObject.AddComponent<TitleRoom>();
            SceneFields.Fill(
                room,
                ("_night", PoolArtBuilder.Load<NightAsset>(PoolPaths.Night)),
                ("_cats", cats),
                ("_art", art),
                ("_sky", sky),
                ("_moon", moon),
                ("_sash", lower.rectTransform),
                ("_clockHand", hand.rectTransform),
                ("_table", table),
                ("_cat", cat),
                ("_chalk", chalk));
            SceneFields.FillArray(room, "_dim", dim.ToArray());
            SceneFields.FillArray(room, "_prints", prints);
            return room;
        }

        // 창턱의 그림은 옆으로 늘이는 것이라 끝선이 없다: 양끝을 먹선으로 막는다
        internal static Image AddSill(Transform box, Vector2 position, float width, TableArtAsset art)
        {
            const float Height = 18f;
            const float LineHeight = 14.2f;
            const float LineWidth = 1.7f;
            Image sill = PoolUi.AddImage(box, "Sill", position, new Vector2(width, Height), art.Sill, Color.white);
            sill.type = Image.Type.Sliced;
            var square = PoolArtBuilder.Load<PoolShapesAsset>(PoolPaths.PoolShapes).Square;
            PoolUi.AddImage(box, "SillEndLeft", position + Vector2.left * (width * 0.5f), new Vector2(LineWidth, LineHeight), square, PoolUi.Ink);
            PoolUi.AddImage(box, "SillEndRight", position + Vector2.right * (width * 0.5f), new Vector2(LineWidth, LineHeight), square, PoolUi.Ink);
            return sill;
        }

        // 놀이의 당구대를 그대로 놓는다. 단추가 천 위에 선다. 구멍의 자리는 당구대의 것이다.
        private static Image AddTable(Transform box, PoolShapesAsset shapes, TableArtAsset art)
        {
            const float Top = -56f;
            const float Unit = 273f;
            PoolTable table = PoolArtBuilder.Load<PoolTableAsset>(PoolPaths.TableAsset("Plain")).ToTable();
            Sprite picture = art.Table(ClothChoice.Green);
            Vector2 size = picture.bounds.size * Unit;
            Image image = PoolUi.AddImage(box, "TitleTable", new Vector2(0f, Top - size.y * 0.5f), size, picture, Color.white);
            Vector2 corner = picture.pivot / picture.pixelsPerUnit * Unit - size * 0.5f;
            for (int i = 0; i < table.PocketCount; i++)
            {
                ref readonly Pocket hole = ref table.PocketAt(i);
                PoolUi.AddImage(image.transform, "TitleHole" + i, corner + new Vector2((float)hole.X, (float)hole.Y) * Unit, Vector2.one * ((float)hole.Radius * 2f * Unit), shapes.Disc, PoolPalette.Hole);
            }

            return image;
        }

        // 창가의 물건. 그림의 크기 그대로다 (3 px 이 1 pt).
        private static Image Prop(Transform box, string name, string art, Vector2 position)
        {
            Sprite sprite = PoolArtBuilder.Art("Title", art);
            return PoolUi.AddImage(box, name, position, sprite.rect.size / 3f, sprite, Color.white);
        }

        private static Image AddSash(Transform window, string name, Vector2 position, Vector2 size, string group, string art)
        {
            Image sash = PoolUi.AddImage(window, name, position, size, PoolArtBuilder.Art(group, art), Color.white);
            sash.type = Image.Type.Sliced;
            return sash;
        }

        private static LooksPanel AddLooks(Transform content, PoolShapesAsset shapes, TableArtAsset art, CatLooksAsset cats)
        {
            RectTransform root = AddPanel(content, "Looks", GameText.LooksTitle, "꾸미기", shapes, out RectTransform box, out Button back);
            var panel = root.gameObject.AddComponent<LooksPanel>();

            // 천 한 조각 위에 내 고양이와 초크, 뛰어나온 발자국
            const float PreviewY = 154f;
            RectTransform preview = UiSceneKit.CreateRect(box, "Preview", PoolUi.Middle, new Vector2(0f, PreviewY), new Vector2(300f, 132f));
            Image cloth = PoolUi.AddImage(preview, "PreviewCloth", Vector2.zero, new Vector2(284f, 116f), shapes.Square, PoolPalette.ClothOf(ClothChoice.Green));
            AddSash(preview, "PreviewRail", Vector2.zero, new Vector2(300f, 132f), "Room", "Room_Sash").pixelsPerUnitMultiplier = SashScale;
            var prints = new Object[6];
            for (int i = 0; i < prints.Length; i++)
            {
                const float Step = 21f;
                Image print = PoolUi.AddImage(preview, "PreviewPrint" + i, new Vector2(-14f + Step * i, i % 2 == 0 ? -14f : 0f), Vector2.one * 20f, shapes.PawPrint, PoolPalette.ChalkOf(ChalkChoice.Blue));
                print.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                prints[i] = print;
            }

            Image cat = PoolUi.AddImage(preview, "PreviewCat", new Vector2(-82f, 0f), Vector2.one * 98f, cats.Mine(FurChoice.Cheese).Poses.GetSprite(CatPose.Stand), Color.white);
            cat.preserveAspect = true;
            Image chalk = PoolUi.AddImage(preview, "PreviewChalk", new Vector2(112f, 26f), Vector2.one * 26f, art.Chalk(ChalkChoice.Blue), Color.white);

            FurChoice[] furs = (FurChoice[])Enum.GetValues(typeof(FurChoice));
            ChalkChoice[] chalks = (ChalkChoice[])Enum.GetValues(typeof(ChalkChoice));
            ClothChoice[] cloths = (ClothChoice[])Enum.GetValues(typeof(ClothChoice));
            LooksRow furRow = AddRow(box, "Fur", GameText.LooksFur, "털", 68f, shapes, furs.Select(fur => (cats.Mine(fur).Poses.GetSprite(CatPose.Stand), Color.white, 46f)).ToArray());
            LooksRow chalkRow = AddRow(box, "ChalkColour", GameText.LooksChalk, "초크", -34f, shapes, chalks.Select(one => (art.Chalk(one), Color.white, 34f)).ToArray());
            LooksRow clothRow = AddRow(box, "Cloth", GameText.LooksCloth, "천", -136f, shapes, cloths.Select(one => (shapes.Disc, PoolPalette.ClothOf(one), 36f)).ToArray());
            SaveNotice notice = PoolClockBuilder.AddNotice(box, new Vector2(0f, -230f), new Vector2(304f, 22f));
            SceneFields.Fill(
                panel,
                ("_cats", cats),
                ("_art", art),
                ("_back", back),
                ("_notice", notice),
                ("_cloth", cloth),
                ("_cat", cat),
                ("_chalk", chalk),
                ("_furs", furRow),
                ("_chalks", chalkRow),
                ("_cloths", clothRow));
            SceneFields.FillArray(panel, "_prints", prints);
            root.gameObject.SetActive(false);
            return panel;
        }

        // 위에 갈래의 이름과 한 줄, 밑에 고를 것들
        private static LooksRow AddRow(Transform box, string name, string key, string preview, float y, PoolShapesAsset shapes, (Sprite Sprite, Color Color, float Size)[] pictures)
        {
            const float Step = 60f;
            const float Size = 54f;
            const float Side = 152f;
            const float LabelWidth = 54f;
            const float LineWidth = 244f;
            RectTransform rect = UiSceneKit.CreateRect(box, name + "Row", PoolUi.Middle, new Vector2(0f, y), Vector2.zero);
            TMP_Text label = PoolUi.AddLabel(rect, name + "Label", new Vector2(-Side + LabelWidth * 0.5f, 0f), new Vector2(LabelWidth, 24f), key, preview, 19f);
            label.alignment = TextAlignmentOptions.CaplineLeft;
            TMP_Text line = PoolUi.AddLine(rect, name + "Line", new Vector2(Side - LineWidth * 0.5f, 0f), new Vector2(LineWidth, 24f), 16f);
            line.alignment = TextAlignmentOptions.CaplineRight;
            var choices = new Object[pictures.Length];
            for (int i = 0; i < pictures.Length; i++)
            {
                RectTransform plate = PoolUi.AddPlate(rect, name + i, PoolUi.Middle, new Vector2((i - (pictures.Length - 1) * 0.5f) * Step, -44f), Vector2.one * Size, out Image image);
                if (pictures[i].Sprite == shapes.Disc) PoolUi.AddImage(plate, "Rim", Vector2.zero, Vector2.one * (pictures[i].Size + 4f), shapes.Disc, PoolUi.Ink);
                Image picture = PoolUi.AddImage(plate, "Picture", Vector2.zero, Vector2.one * pictures[i].Size, pictures[i].Sprite, pictures[i].Color);
                picture.preserveAspect = true;
                choices[i] = PoolSettingsBuilder.AddChoice(image, shapes, new Vector2(15f, 16f), picture);
            }

            var row = rect.gameObject.AddComponent<LooksRow>();
            SceneFields.Fill(row, ("_line", line));
            SceneFields.FillArray(row, "_choices", choices);
            return row;
        }
    }
}
