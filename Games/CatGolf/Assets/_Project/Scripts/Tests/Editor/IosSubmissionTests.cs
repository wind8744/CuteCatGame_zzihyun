using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using CatGames.CatGolf.Editor;
using CatGames.Core.Editor;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>아이폰에 보이는 이름과 아이폰에서만 도는 코드의 이음새. 제출 파일의 나머지는 공통 패키지의 IosStoreFilesTests 가 본다.</summary>
    public sealed class IosSubmissionTests
    {
        private const string NativePath = "Assets/_Project/Scripts/Runtime/Plugins/iOS/CatGolfDeviceZone.mm";
        private const string BridgePath = "Assets/_Project/Scripts/Runtime/Core/DeviceZone.cs";

        // 이름이 어긋나면 iOS 링크에서야 드러난다
        [Test]
        public void NativeZone_HasTheNameAndTheTypesTheBridgeCalls()
        {
            const string Function = "CatGolfUtcOffset";
            string bridge = File.ReadAllText(BridgePath);

            StringAssert.Contains("extern \"C\" int32_t " + Function + "(int64_t utcSeconds)", File.ReadAllText(NativePath));
            StringAssert.Contains("[DllImport(\"__Internal\")]", bridge);
            StringAssert.Contains("static extern int " + Function + "(long utcSeconds);", bridge);
            StringAssert.Contains("return " + Function + "(utc);", bridge);
        }

        [Test]
        public void NativeZone_IsBuiltForIosOnly()
        {
            var importer = (PluginImporter)AssetImporter.GetAtPath(NativePath);

            Assert.IsTrue(importer.GetCompatibleWithPlatform(BuildTarget.iOS));
            Assert.IsFalse(importer.GetCompatibleWithAnyPlatform());
            Assert.IsFalse(importer.GetCompatibleWithEditor());
            foreach (BuildTarget target in new[] { BuildTarget.StandaloneOSX, BuildTarget.StandaloneWindows64, BuildTarget.Android })
            {
                Assert.IsFalse(importer.GetCompatibleWithPlatform(target), target.ToString());
            }

            StringAssert.Contains("iPhone: iOS", File.ReadAllText(NativePath + ".meta"), "폴더의 이름으로 짐작한 것이 아니라 적혀 있다");
        }

        [Test]
        public void Names_ForEveryLanguage_ComeFromGameName()
        {
            IosAppName[] names = GameName.ForIos();

            CollectionAssert.AreEquivalent(GolfLocalization.Plan.Locales.Select(locale => locale.LocaleCode), names.Select(name => name.LocaleCode));
            StringAssert.Contains("CFBundleDisplayName = \"" + GameName.Korean + "\";", IosStoreFiles.NamesFor(names.Single(name => name.LocaleCode == GolfStrings.KoreanCode)));
            StringAssert.Contains("CFBundleDisplayName = \"" + GameName.EnglishHome + "\";", IosStoreFiles.NamesFor(names.Single(name => name.LocaleCode == GolfStrings.EnglishCode)));
        }
    }
}
