using CatGames.CatPool.Core;
using CatGames.Core.Localization.Editor;
using CatGames.UI.Editor;

namespace CatGames.CatPool.Editor
{
    /// <summary>이 게임의 현지화: 한국어와 영어, 문구 표와 글꼴 표. 만드는 절차는 공통 패키지의 LocalizationProject 가 맡는다. 씬을 열기 전에 부른다.</summary>
    internal static class PoolLocalization
    {
        public static LocalizationPlan Plan => new LocalizationPlan(
            PoolPaths.LocalizationFolder,
            GameText.TableName,
            GameText.AssetTableName,
            GameText.FontKey,
            PoolStrings.EnglishCode,
            new LocaleFont(PoolStrings.KoreanCode, JuaFontBuilder.AssetPath),
            new LocaleFont(PoolStrings.EnglishCode, FredokaFontBuilder.AssetPath));

        public static void Build()
        {
            JuaFontBuilder.Ensure();
            FredokaFontBuilder.Ensure();
            LocalizationProject.Ensure(Plan);
            TextTables.AddMissing(GameText.TableName, PoolStrings.Lines());
            TextTables.Write(GameText.TableName, PoolStrings.Names());
        }
    }
}
