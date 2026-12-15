using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 사람과 리뷰어가 보는 화면을 남긴다 (M11 S5): 가게 줄의 여러 개 버튼이 켜진 줄과 꺼진 줄이 함께 보이는 창, 전부 켜진 창, 전부 꺼진 창을 두 언어로.
    /// CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class ShopBulkCaptureTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string FilePrefix = "m11_s5_shop_";
        private const string PngExtension = ".png";

        private const int CatnipSeedsRow = 0;
        private const int CarrotSeedsRow = 1;

        // Catnip 씨앗 열 개 (100) 는 되고 Carrot 씨앗 열 개 (200) 는 안 되는 재화, 둘 다 되는 재화, 하나만 겨우 되는 재화.
        private const int MixedCoins = 150;
        private const int PlentyCoins = 1000;
        private const int ScarceCoins = 20;

        private readonly Vector2Int _start = new Vector2Int(7, 12);

        [UnityTest]
        public IEnumerator Capture_Shop_BuyManyOnAndOffInBothLocales()
        {
            string directory = RequireCaptureDirectory();
            string[] codes = { EnglishCode, KoreanCode };
            try
            {
                yield return Shoot(directory, codes, MixedCoins, "mixed_", true, false);
                yield return Shoot(directory, codes, PlentyCoins, "plenty_", true, true);
                yield return Shoot(directory, codes, ScarceCoins, "scarce_", false, false);
            }
            finally
            {
                SelectLocale(EnglishCode);
            }
        }

        private IEnumerator Shoot(string directory, string[] codes, int coins, string name, bool catnipOn, bool carrotOn)
        {
            yield return LoadGameWithEconomy(
                true, VillageRegionId, _start, PlayModeTestHelpers.FarmJson(0), null, PlayModeTestHelpers.EconomyJson(coins));
            yield return OpenShop();
            Assert.AreEqual(catnipOn, Shop.IsRowBuyManyable(CatnipSeedsRow), "전제: Catnip 줄의 여러 개 버튼 (" + name + ")");
            Assert.AreEqual(carrotOn, Shop.IsRowBuyManyable(CarrotSeedsRow), "전제: Carrot 줄의 여러 개 버튼 (" + name + ")");
            foreach (string code in codes)
            {
                SelectLocale(code);
                yield return null;
                yield return null;
                SaveShot(directory, FilePrefix + name + code + PngExtension);
            }

            SelectLocale(EnglishCode);
            yield return CloseShop();
        }

        private static string RequireCaptureDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("그래픽 장치가 없어(-nographics) 그릴 수 없다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        private static void SaveShot(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
