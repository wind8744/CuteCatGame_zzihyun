using CatGames.CatGolf.Core;
using CatGames.Core.Localization.Editor;
using CatGames.UI.Editor;

namespace CatGames.CatGolf.Editor
{
    /// <summary>이 게임의 현지화: 한국어와 영어, 문구 표와 글꼴 표. 만드는 절차는 공통 패키지의 LocalizationProject 가 맡는다. 씬을 열기 전에 부른다.</summary>
    internal static class GolfLocalization
    {
        public static LocalizationPlan Plan => new LocalizationPlan(
            GolfPaths.LocalizationFolder,
            GameText.TableName,
            GameText.AssetTableName,
            GameText.FontKey,
            GolfStrings.EnglishCode,
            new LocaleFont(GolfStrings.KoreanCode, JuaFontBuilder.AssetPath),
            new LocaleFont(GolfStrings.EnglishCode, FredokaFontBuilder.AssetPath));

        public static void Build()
        {
            JuaFontBuilder.Ensure();
            FredokaFontBuilder.Ensure();
            LocalizationProject.Ensure(Plan);
            TextTables.AddMissing(GameText.TableName, GolfStrings.Lines());
            TextTables.Write(GameText.TableName, GolfStrings.Names());
        }
    }
}
