using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 레시피 여덟이 된 요리 창과 여덟 칸이 된 도감의 요리 탭, 다섯 칸의 목장 탭을 두 언어와 두 화면비 (16:9, 노치 있는 19.5:9) 로 PNG 로 남긴다 (M11b S14).
    /// 찍기 전에 줄과 버튼이 그 화면의 Safe Area 안에 다 드는지 본다: 넘기기 없이 다 보이는지는 여기의 단언이 지킨다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 화면은 남기지 않고 단언만 한다.
    /// </summary>
    public sealed class ChainDishCaptureTests : SceneTestBase
    {
        private const string EnglishCode = "en";
        private const string KoreanCode = "ko";
        private const string CabbageItemId = "Cabbage";
        private const string FilePrefix = "m11b-s14-";

        // 요리 창의 줄: 6 CheeseOmelet, 7 EggSalad. 재료는 오믈렛만 다 있고 샐러드는 양배추가 없다.
        private const int RecipeCount = 8;
        private const int CheeseOmeletRow = 6;
        private const int EggSaladRow = 7;
        private const int PuddingRow = 3;
        private const int CatnipCookieCell = 4;
        private const int CheeseOmeletCell = 6;
        private const int EggSaladCell = 7;

        // 누르는 영역의 하한 (pt) 과 그 오차. 폭이 가장 좁은 폰은 가로 667 pt, 길쭉한 폰은 가로 844 pt 다.
        private const float MinTapPoints = 44f;
        private const float TapTolerance = 0.2f;
        private const float SmallPointWidth = 667f;
        private const float WidePointWidth = 844f;
        private const float PixelTolerance = 0.5f;

        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);

        [UnityTest]
        public IEnumerator Capture_Kitchen_EightRowsFitBothPhonesAndLocales([Values(false, true)] bool isWide)
        {
            string directory = CaptureDirectory();
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.CheeseItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 3),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PickledEggItemId, 1),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggSaladItemId, 1)));
            yield return OpenKitchen();
            Assert.AreEqual(RecipeCount, Kitchen.RowCount, "찍을 창의 줄의 수");
            Assert.IsTrue(Kitchen.IsRowCookable(PuddingRow), "찍을 푸딩의 Cook 이 꺼져 있다");
            Assert.IsTrue(Kitchen.IsRowCookable(CheeseOmeletRow), "찍을 오믈렛의 Cook 이 꺼져 있다");
            Assert.IsFalse(Kitchen.IsRowCookable(EggSaladRow), "찍을 샐러드의 Cook 이 켜져 있다");
            Assert.IsTrue(Kitchen.IsRowEatable(EggSaladRow), "찍을 샐러드의 Eat 이 꺼져 있다");

            PhoneView view = Begin(isWide);
            try
            {
                yield return view.Settle(isWide);
                float pixelsPerPoint = view.Width / (isWide ? WidePointWidth : SmallPointWidth);
                for (int row = 0; row < RecipeCount; row++)
                {
                    foreach (string name in new[] { CookButtonName, EatButtonName })
                    {
                        Transform button = KitchenRow(row).transform.Find(name);
                        Assert.IsNotNull(button, "줄에 버튼이 없다: " + name);
                        Rect hit = view.HitRectOf(button.GetComponent<Button>().targetGraphic);
                        string where = "줄 " + row + " 의 " + name;
                        Assert.GreaterOrEqual(hit.height / pixelsPerPoint, MinTapPoints - TapTolerance, where + " 의 누르는 높이 (pt)");
                        Assert.GreaterOrEqual(hit.width / pixelsPerPoint, MinTapPoints - TapTolerance, where + " 의 누르는 폭 (pt)");
                        AssertInside(view.SafeArea, hit, where);
                    }
                }

                foreach (string code in new[] { KoreanCode, EnglishCode })
                {
                    // 요리 창의 글자는 전부 표에 묶여 있어 연 채로 바꿔도 따라온다.
                    SelectLocale(code);
                    yield return Shoot(view, directory, "kitchen", isWide, code);
                }
            }
            finally
            {
                view.End();
                SelectLocale(EnglishCode);
            }

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Capture_AlmanacDishesAndRanchTabs_InBothPhonesAndLocales([Values(false, true)] bool isWide)
        {
            string directory = CaptureDirectory();

            // 요리는 캣닙 쿠키 하나만 모르고, 목장은 숙성 치즈만 모른다 (그림과 실루엣이 한 장에 섞인다).
            yield return LoadHome(
                true,
                _homeFloor,
                null,
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(
                    new[]
                    {
                        PlayModeTestHelpers.EggItemId, PlayModeTestHelpers.MilkItemId, PlayModeTestHelpers.CheeseItemId,
                        PlayModeTestHelpers.PickledEggItemId, PlayModeTestHelpers.FishSkewerItemId, PlayModeTestHelpers.SaladItemId,
                        PlayModeTestHelpers.HotPotItemId, PlayModeTestHelpers.PuddingItemId, PlayModeTestHelpers.CarrotCakeItemId,
                        PlayModeTestHelpers.CheeseOmeletItemId, PlayModeTestHelpers.EggSaladItemId, CabbageItemId,
                    }));
            foreach (string code in new[] { KoreanCode, EnglishCode })
            {
                // 창의 글자는 여는 순간 그 언어로 채워진다. 연 뒤에 언어를 바꾸면 탭과 칸의 이름이 앞 언어로 남는다.
                SelectLocale(code);
                yield return null;
                yield return OpenAlmanac();
                PhoneView view = Begin(isWide);
                try
                {
                    yield return view.Settle(isWide);
                    yield return ClickAlmanacTab(PlayModeTestHelpers.DishesTab);
                    AssertProgress("7/8");
                    AssertCell(CatnipCookieCell, PlayModeTestHelpers.UnknownName, false);
                    AssertCell(CheeseOmeletCell, code == KoreanCode ? "치즈 오믈렛" : "Cheese Omelet", true);
                    AssertCell(EggSaladCell, code == KoreanCode ? "달걀 샐러드" : "Egg Salad", true);
                    yield return Shoot(view, directory, "almanac-dishes", isWide, code);

                    yield return ClickAlmanacTab(PlayModeTestHelpers.RanchTab);
                    AssertProgress("4/5");
                    yield return Shoot(view, directory, "almanac-ranch", isWide, code);
                }
                finally
                {
                    view.End();
                    SelectLocale(EnglishCode);
                }

                yield return CloseAlmanac();
            }
        }

        private static PhoneView Begin(bool isWide)
        {
            return isWide
                ? PhoneView.Begin(PhoneView.WideWidth, PhoneView.WideHeight)
                : PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
        }

        private static void AssertInside(Rect outer, Rect inner, string where)
        {
            Assert.IsTrue(
                inner.xMin >= outer.xMin - PixelTolerance && inner.xMax <= outer.xMax + PixelTolerance
                    && inner.yMin >= outer.yMin - PixelTolerance && inner.yMax <= outer.yMax + PixelTolerance,
                where + " 이 화면의 Safe Area 밖이다: " + inner + " / " + outer);
        }

        // 지금의 화면을 찍는다. 캡처 폴더가 없으면 찍지 않는다.
        private static IEnumerator Shoot(PhoneView view, string directory, string name, bool isWide, string code)
        {
            if (directory == null)
            {
                yield break;
            }

            yield return null;
            yield return null;
            view.Save(Path.Combine(directory, FilePrefix + name + "-" + (isWide ? "wide-" : "small-") + code + ".png"));
        }

        private static string CaptureDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                return null;
            }

            Directory.CreateDirectory(directory);
            return directory;
        }
    }
}
