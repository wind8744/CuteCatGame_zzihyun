using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Progress;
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
        private const float WindowWidth = 288f;
        private const float WindowHeight = 200f;
        private const float WindowY = 66f;
        private const float SillY = -40f;

        // 창짝의 그림은 3 px 이 1 pt 가 아니라 테의 굵기로 맞춘다 (그림 96 px, 테 22 px)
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
            RectTransform backdrop = UiSceneKit.CreateFill(canvas, "Backdrop");
            RectTransform content = UiSceneKit.CreateFill(canvas, "Content");
            UiSceneKit.FitSafeArea(canvas, content);

            RectTransform home = UiSceneKit.CreateFill(content, "Home");
            RectTransform box = PoolUi.AddFitBox(home, "HomeBox", Box);
            AddWall(backdrop, art);
            TitleRoom room = AddRoom(box, shapes, art, cats);
            AddName(box, art);
            Button start = PoolUi.AddButton(box, "StartButton", PoolUi.Middle, new Vector2(0f, -119f), new Vector2(236f, 76f), GameText.TitleStart, "시작", 28f);
            GameObject startText = start.transform.GetChild(0).gameObject;
            TMP_Text resume = PoolUi.AddLabel(start.transform, "ResumeText", new Vector2(0f, 10f), new Vector2(212f, 34f), GameText.NightResume, "이어 하기", 26f);
            TMP_Text going = PoolUi.AddLine(start.transform, "GoingLine", new Vector2(0f, -19f), new Vector2(212f, 22f), 16f);
            Button openLooks = PoolUi.AddButton(box, "LooksButton", PoolUi.Middle, new Vector2(-62f, -202f), new Vector2(112f, 56f), GameText.LooksTitle, "꾸미기", 21f);
            Button openSettings = PoolUi.AddButton(box, "SettingsButton", PoolUi.Middle, new Vector2(62f, -202f), new Vector2(112f, 56f), GameText.SettingsTitle, "설정", 21f);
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
            back = PoolClockBuilder.AddBack(box, shapes, HeadY);
            back.name = name + "BackButton";
            PoolUi.AddLabel(box, name + "Title", new Vector2(0f, HeadY), new Vector2(150f, 34f), titleKey, preview, 25f);
            return root;
        }

        // 화면 끝까지 가는 마루. 창가의 상자는 안전 영역 안에 있고 이것만 그 밖으로 나간다.
        private static void AddWall(RectTransform backdrop, TableArtAsset art)
        {
            const float FloorShare = 0.16f;
            RectTransform floor = UiSceneKit.CreateFill(backdrop, "Floor");
            floor.anchorMax = new Vector2(1f, FloorShare);
            var image = floor.gameObject.AddComponent<Image>();
            image.sprite = art.Floor;
            image.type = Image.Type.Tiled;
            image.raycastTarget = false;
        }

        private static void AddName(Transform box, TableArtAsset art)
        {
            Image board = PoolUi.AddImage(box, "NameBoard", new Vector2(0f, 217f), new Vector2(288f, 72f), art.Board, Color.white);
            board.type = Image.Type.Sliced;
            RectTransform name = UiSceneKit.CreateRect(box, "GameName", PoolUi.Middle, new Vector2(0f, 217f), new Vector2(256f, 52f));
            PoolUi.Labels.AddLabel(name, GameText.TitleName, GameName.Korean, 38f, PoolUi.LeastTextSize, PoolPalette.Chalk);
        }

        private static TitleRoom AddRoom(Transform box, PoolShapesAsset shapes, TableArtAsset art, CatLooksAsset cats)
        {
            RectTransform window = UiSceneKit.CreateRect(box, "Window", PoolUi.Middle, new Vector2(0f, WindowY), new Vector2(WindowWidth, WindowHeight));
            window.gameObject.AddComponent<RectMask2D>();

            // 하늘의 그림은 2:1 이다. 높이를 채우고 양옆이 잘린다.
            Image sky = PoolUi.AddImage(window, "Sky", Vector2.zero, new Vector2(WindowHeight * 2f, WindowHeight), art.Sky(NightSky.Dusk), Color.white);
            const float Overlap = 10f;
            float half = WindowHeight * 0.5f;
            RectTransform lower = AddSash(window, "SashLower", new Vector2(0f, -half * 0.5f), new Vector2(WindowWidth, half));
            AddSash(window, "SashUpper", new Vector2(0f, half * 0.5f - Overlap * 0.5f), new Vector2(WindowWidth, half + Overlap));

            Image sill = PoolUi.AddImage(box, "Sill", new Vector2(0f, SillY), new Vector2(312f, 18f), art.Sill, Color.white);
            sill.type = Image.Type.Sliced;
            Image cat = PoolUi.AddImage(box, "TitleCat", new Vector2(-64f, SillY + 68f), Vector2.one * 136f, cats.Mine(FurChoice.Cheese).Poses.GetSprite(CatPose.Stand), Color.white);
            cat.preserveAspect = true;
            Image chalk = PoolUi.AddImage(box, "TitleChalk", new Vector2(74f, SillY + 21f), Vector2.one * 28f, art.Chalk(ChalkChoice.Blue), Color.white);
            var room = window.gameObject.AddComponent<TitleRoom>();
            SceneFields.Fill(
                room,
                ("_night", PoolArtBuilder.Load<NightAsset>(PoolPaths.Night)),
                ("_cats", cats),
                ("_art", art),
                ("_sky", sky),
                ("_sash", lower),
                ("_cat", cat),
                ("_chalk", chalk));
            return room;
        }

        private static RectTransform AddSash(Transform window, string name, Vector2 position, Vector2 size)
        {
            Image sash = PoolUi.AddImage(window, name, position, size, PoolArtBuilder.Art("Room", "Room_Sash"), Color.white);
            sash.type = Image.Type.Sliced;
            sash.pixelsPerUnitMultiplier = SashScale;
            return sash.rectTransform;
        }

        private static LooksPanel AddLooks(Transform content, PoolShapesAsset shapes, TableArtAsset art, CatLooksAsset cats)
        {
            RectTransform root = AddPanel(content, "Looks", GameText.LooksTitle, "꾸미기", shapes, out RectTransform box, out Button back);
            var panel = root.gameObject.AddComponent<LooksPanel>();

            // 천 한 조각 위에 내 고양이와 초크, 뛰어나온 발자국
            const float PreviewY = 154f;
            RectTransform preview = UiSceneKit.CreateRect(box, "Preview", PoolUi.Middle, new Vector2(0f, PreviewY), new Vector2(300f, 132f));
            Image cloth = PoolUi.AddImage(preview, "PreviewCloth", Vector2.zero, new Vector2(284f, 116f), shapes.Square, PoolPalette.ClothOf(ClothChoice.Green));
            AddSash(preview, "PreviewRail", Vector2.zero, new Vector2(300f, 132f));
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
            SaveNotice notice = PoolClockBuilder.AddNotice(box, new Vector2(0f, -258f), new Vector2(304f, 22f));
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
                choices[i] = PoolSettingsBuilder.AddChoice(image, shapes, new Vector2(17f, 17f), picture);
            }

            var row = rect.gameObject.AddComponent<LooksRow>();
            SceneFields.Fill(row, ("_line", line));
            SceneFields.FillArray(row, "_choices", choices);
            return row;
        }
    }
}
