using System.Collections.Generic;
using System.Linq;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.Editor
{
    /// <summary>볼 때만 읽는 그림을 Addressables 에 올린다: 털마다의 고양이(HeroWardrobe), 이야기와 규칙서의 큰 그림(PictureShelf). 씬은 이것들을 직접 가리키지 않는다.</summary>
    internal static class PictureBuilder
    {
        public const string LookGroup = "Looks";
        public const string PictureGroup = "Pictures";

        public static void Build()
        {
            AddressGroup.Fill(LookGroup, HeroFurs.All.Select(fur => (GolfPaths.HeroLook(fur), HeroWardrobe.AddressOf(fur))));
            AddressGroup.Fill(PictureGroup, Pictures());
        }

        /// <summary>큰 그림의 경로와 주소.</summary>
        public static IEnumerable<(string Path, string Address)> Pictures()
        {
            // 이야기의 그림은 1 부터, 주소는 StoryPage 의 차례라 0 부터다. 다섯째가 엔딩이다.
            for (int i = 0; i <= PictureShelf.EndingStory; i++) yield return (Picture("Story/SPR_Story_" + (i + 1)), PictureShelf.Story(i));
            string[] courses = { "Living", "Backyard", "Alley", "Lawn" };
            for (int i = 0; i < courses.Length; i++) yield return (Picture("Book/SPR_Card_" + courses[i]), PictureShelf.Card(i));
            yield return (Picture("Book/SPR_Book_Cover"), PictureShelf.Cover);
            yield return (Picture("Story/SPR_Hand_Pick"), PictureShelf.HandPick);
            yield return (Picture("Story/SPR_Hand_Roll"), PictureShelf.HandRoll);
            yield return (Picture("Story/SPR_Golf_Shoes"), PictureShelf.Shoes);
        }

        private static string Picture(string name)
        {
            return GolfPaths.ArtFolder + "/" + name + ".png";
        }
    }
}
