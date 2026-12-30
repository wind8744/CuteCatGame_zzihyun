using System.Linq;
using NUnit.Framework;
using CatGames.CatPool.Editor;
using CatGames.Core.Editor;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>아이폰에 보이는 이름. 제출 파일의 나머지는 공통 패키지의 IosStoreFilesTests 가 본다.</summary>
    public sealed class IosSubmissionTests
    {
        [Test]
        public void Names_ForEveryLanguage_ComeFromGameName()
        {
            IosAppName[] names = GameName.ForIos();

            CollectionAssert.AreEquivalent(PoolLocalization.Plan.Locales.Select(locale => locale.LocaleCode), names.Select(name => name.LocaleCode));
            StringAssert.Contains("CFBundleDisplayName = \"" + GameName.Korean + "\";", IosStoreFiles.NamesFor(names.Single(name => name.LocaleCode == PoolStrings.KoreanCode)));
            StringAssert.Contains("CFBundleDisplayName = \"" + GameName.EnglishHome + "\";", IosStoreFiles.NamesFor(names.Single(name => name.LocaleCode == PoolStrings.EnglishCode)));
        }
    }
}
