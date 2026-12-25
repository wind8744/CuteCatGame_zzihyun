using NUnit.Framework;
using CatGames.Net;

namespace CatGames.Services.Editor.Tests
{
    /// <summary>
    /// 복사해 온 글에서 방 코드를 찾기: 초대 문장을 통째로 붙여 넣어도 코드가 나온다. 틀린 방을 두드리느니 못 찾는 쪽을 고른다 (없거나 여럿이면 null).
    /// </summary>
    public sealed class RoomCodeShapeTests
    {
        private static readonly RoomCodeShape Letters = new RoomCodeShape(6, 6, false);
        private static readonly RoomCodeShape Digits = new RoomCodeShape(5, 5, true);

        [TestCase("KREEBY", ExpectedResult = "KREEBY")]
        [TestCase("  W8W8W8\n", ExpectedResult = "W8W8W8")]
        [TestCase("\r\n\tKREEBY \r\n", ExpectedResult = "KREEBY")]
        [TestCase("kreeby", ExpectedResult = "kreeby", Description = "글 전체가 코드면 소문자로 적은 것도 받는다 (화면이 대문자로 바꾼다)")]
        [TestCase("friend", ExpectedResult = "friend", Description = "글 전체가 여섯 글자면 낱말이어도 코드로 본다: 그런 방이 없으면 방 서비스가 틀린 코드라고 답한다")]
        public string Find_WhenTheWholeTextIsACode_ReturnsIt(string text)
        {
            return Letters.Find(text);
        }

        [TestCase("뚫냥막냥에서 같이 놀자! 방 코드: KREEBY", ExpectedResult = "KREEBY")]
        [TestCase("Let's play None Shall Paws! Room code: KREEBY", ExpectedResult = "KREEBY")]
        [TestCase("방 코드: W8W8W8\n얼른 와", ExpectedResult = "W8W8W8", Description = "코드 뒤에 말을 덧붙였다")]
        [TestCase("KREEBY로 들어와", ExpectedResult = "KREEBY", Description = "조사가 붙었다")]
        [TestCase("code is (KREEBY).", ExpectedResult = "KREEBY")]
        [TestCase("KREEBY KREEBY", ExpectedResult = "KREEBY", Description = "같은 코드가 두 번")]
        [TestCase("123456 으로 와", ExpectedResult = "123456", Description = "숫자뿐인 토막도 영문자·숫자 코드다")]
        public string Find_InASentence_ReturnsTheOnlyPieceThatFits(string text)
        {
            return Letters.Find(text);
        }

        [TestCase(null, ExpectedResult = null)]
        [TestCase("", ExpectedResult = null)]
        [TestCase("   \n", ExpectedResult = null)]
        [TestCase("오늘 저녁에 같이 할래?", ExpectedResult = null)]
        [TestCase("please join my room", ExpectedResult = null, Description = "소문자 낱말은 길이가 맞아도 코드가 아니다 (please, 6 자)")]
        [TestCase("KREEBY or W8W8W8", ExpectedResult = null, Description = "여럿이면 짐작하지 않는다")]
        [TestCase("PLEASE JOIN: KREEBY", ExpectedResult = null, Description = "대문자 낱말이 코드와 가려지지 않는다")]
        [TestCase("KREEBYX", ExpectedResult = null, Description = "더 긴 토막의 한 부분은 코드가 아니다")]
        [TestCase("KREEB", ExpectedResult = null, Description = "모자란 길이")]
        [TestCase("KRE-EBY", ExpectedResult = null, Description = "끊긴 코드를 이어 붙이지 않는다")]
        public string Find_WhenThereIsNoneOrMoreThanOne_ReturnsNull(string text)
        {
            return Letters.Find(text);
        }

        [TestCase("51234", ExpectedResult = "51234")]
        [TestCase("방 코드: 51234", ExpectedResult = "51234")]
        [TestCase("Room code: 51234\n", ExpectedResult = "51234")]
        [TestCase("51234번 방", ExpectedResult = "51234")]
        [TestCase("A51234", ExpectedResult = null, Description = "글자가 붙은 토막은 숫자 코드가 아니다")]
        [TestCase("512345", ExpectedResult = null)]
        [TestCase("방 51234, 아니면 61234", ExpectedResult = null)]
        [TestCase("8시에 51234", ExpectedResult = "51234", Description = "길이가 다른 수는 후보가 아니다")]
        public string Find_ForDigitCodes_OnlyTakesDigitPiecesOfTheRightLength(string text)
        {
            return Digits.Find(text);
        }

        [Test]
        public void Find_ForARangeOfLengths_CountsEveryLengthInTheRange()
        {
            var shape = new RoomCodeShape(4, 6, true);

            Assert.AreEqual("1234", shape.Find("code 1234 only"));
            Assert.IsNull(shape.Find("1234 and 123456"), "둘 다 모양에 맞는다");
            Assert.IsNull(shape.Find("123 and 1234567"), "하나는 짧고 하나는 길다");
        }
    }
}
