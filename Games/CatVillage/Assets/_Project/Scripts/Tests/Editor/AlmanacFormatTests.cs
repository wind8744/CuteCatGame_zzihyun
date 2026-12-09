using System.Globalization;
using UnityEditor;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 도감 창이 글자를 만드는 정적 메서드 셋을 확인한다: id 를 화면의 이름으로, 진행과 단계를 숫자로.
    /// 화면의 글자는 영어와 숫자뿐이다. 에셋의 칸 전부의 이름이 그런지도 여기서 본다.
    /// </summary>
    public sealed class AlmanacFormatTests
    {
        private const string SettingsAssetPath = "Assets/_Project/Data/SO_AlmanacSettings_Main.asset";

        private const char FirstPrintableAscii = ' ';
        private const char LastPrintableAscii = '~';

        // 숫자를 아라비아 숫자가 아닌 글자로 적는 문화권.
        private const string ArabicCultureName = "ar-SA";

        [Test]
        public void FormatName_SingleWord_IsUnchanged()
        {
            Assert.AreEqual("Carrot", AlmanacPanel.FormatName("Carrot"));
            Assert.AreEqual("Egg", AlmanacPanel.FormatName("Egg"));
        }

        [Test]
        public void FormatName_PascalCase_GetsSpaces()
        {
            Assert.AreEqual("Catnip Cookie", AlmanacPanel.FormatName("CatnipCookie"));
            Assert.AreEqual("Hot Pot", AlmanacPanel.FormatName("HotPot"));
            Assert.AreEqual("Fish Skewer", AlmanacPanel.FormatName("FishSkewer"));
            Assert.AreEqual("Pumpkin Lamp", AlmanacPanel.FormatName("PumpkinLamp"));
        }

        [Test]
        public void FormatName_NullOrEmpty_IsEmpty()
        {
            Assert.AreEqual(string.Empty, AlmanacPanel.FormatName(null));
            Assert.AreEqual(string.Empty, AlmanacPanel.FormatName(string.Empty));
        }

        [Test]
        public void FormatName_EveryAlmanacEntry_IsAscii()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AlmanacSettings>(SettingsAssetPath);
            Assert.IsTrue(settings != null, "에셋이 없다: " + SettingsAssetPath);
            int checkedCount = 0;

            for (int i = 0; i < settings.CategoryCount; i++)
            {
                AlmanacCategory category = settings.GetCategory(i);
                for (int cell = 0; cell < category.ItemCount; cell++)
                {
                    AssertAsciiName(category.GetItem(cell).Id, category.Title);
                    checkedCount++;
                }
            }

            for (int i = 0; i < settings.ResidentCount; i++)
            {
                AssertAsciiName(settings.GetResident(i).Id, "주민");
                checkedCount++;
            }

            for (int i = 0; i < settings.PetCount; i++)
            {
                AssertAsciiName(settings.GetPet(i).Id, "애완동물");
                checkedCount++;
            }

            Assert.Greater(checkedCount, 0, "도감에 칸이 없다");
        }

        [Test]
        public void FormatProgress_UsesInvariantDigits()
        {
            Assert.AreEqual("3/6", AlmanacPanel.FormatProgress(3, 6));
            Assert.AreEqual("26/29", AlmanacPanel.FormatProgress(26, 29));

            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo(ArabicCultureName);

                Assert.AreEqual("3/6", AlmanacPanel.FormatProgress(3, 6), "문화권에 따라 숫자가 달라진다");
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Test]
        public void FormatLevel_JoinsLabelValueAndMax()
        {
            Assert.AreEqual("Hearts 2/5", AlmanacPanel.FormatLevel(TestStrings.English(), TextKeys.AlmanacHearts, 2, 5));
            Assert.AreEqual("Friendship 0/5", AlmanacPanel.FormatLevel(TestStrings.English(), TextKeys.AlmanacFriendship, 0, 5));
        }

        private static void AssertAsciiName(string id, string owner)
        {
            string name = AlmanacPanel.FormatName(id);
            Assert.IsNotEmpty(name, owner + " 의 칸의 이름이 비어 있다");
            Assert.AreEqual(name.Trim(), name, owner + " 의 칸의 이름의 앞뒤에 빈칸이 있다: " + name);
            foreach (char letter in name)
            {
                Assert.IsTrue(
                    letter >= FirstPrintableAscii && letter <= LastPrintableAscii,
                    owner + " 의 칸의 이름에 ASCII 가 아닌 글자가 있다: " + name);
            }
        }
    }
}
