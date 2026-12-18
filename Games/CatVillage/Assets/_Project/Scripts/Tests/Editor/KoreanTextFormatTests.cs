using UnityEngine.Localization.Tables;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 한국어 표로 만든 문구. 어순이 영어와 다른 문구는 영어 쪽 코드가 아니라 글자 그대로를 기대값으로 둔다 (표의 키를 거치지 않는다).
    /// </summary>
    public sealed class KoreanTextFormatTests
    {
        private const int DisplayStepMinutes = 10;
        private const int DaysPerSeason = 28;
        private const int AwayFirstDay = 4;
        private const int AwayLeftAtMinute = 600;
        // 봄의 마지막 날 (날은 1 부터 센다). 이날 잠들면 다음 날이 여름이다.
        private const int SpringLastDay = 28;
        private const int SummaryLineCount = 12;
        private const int SummaryLineOrder = 10;
        private const int ExpectedBodyLines = 13;

        [Test]
        public void FormatDate_InKorean_PutsDayAfterSeason()
        {
            Assert.AreEqual("여름 28일", ClockTextFormatter.FormatDate(Ko(), Season.Summer, 28));
        }

        [Test]
        public void FormatClock_InKorean_UsesTwoSpaces()
        {
            Assert.AreEqual("봄 3일  10:10", ClockTextFormatter.FormatClock(Ko(), Season.Spring, 3, 615, 10));
        }

        [Test]
        public void FormatTitle_InKorean_PutsYearFirst()
        {
            Assert.AreEqual("1년 봄 3일", DaySummaryFormatter.FormatTitle(Ko(), new DaySummary(3, 1360, false), DaysPerSeason));
        }

        [Test]
        public void FormatTitle_AwayInKorean_ShowsWhileYouWereAway()
        {
            DaySummary summary = DaySummary.CreateAway(AwayFirstDay, AwayLeftAtMinute, 2);

            Assert.AreEqual("자리를 비운 사이", DaySummaryFormatter.FormatTitle(Ko(), summary, DaysPerSeason));
        }

        [Test]
        public void FormatBody_SleptInKorean_ShowsBedtime()
        {
            Assert.AreEqual("22:40에 잠들었어요.", DaySummaryFormatter.FormatBody(Ko(), new DaySummary(3, 1360, false), DisplayStepMinutes));
        }

        [Test]
        public void FormatBody_ForcedInKorean_ShowsNeighborLine()
        {
            Assert.AreEqual(
                "깜빡 졸았어요. 이웃이 집에 데려다줬어요.",
                DaySummaryFormatter.FormatBody(Ko(), new DaySummary(3, 1440, true), DisplayStepMinutes));
        }

        [Test]
        public void FormatBody_AwayOneDayInKorean_HasNoCount()
        {
            DaySummary summary = DaySummary.CreateAway(AwayFirstDay, AwayLeftAtMinute, 1);

            Assert.AreEqual("하루가 지났어요.", DaySummaryFormatter.FormatBody(Ko(), summary, DisplayStepMinutes));
        }

        [Test]
        public void FormatBody_AwayDaysInKorean_ShowsCount()
        {
            DaySummary summary = DaySummary.CreateAway(AwayFirstDay, AwayLeftAtMinute, 3);

            Assert.AreEqual("3일이 지났어요.", DaySummaryFormatter.FormatBody(Ko(), summary, DisplayStepMinutes));
        }

        [Test]
        public void FormatBody_SeasonChangeInKorean_AppendsSeasonCome()
        {
            // 계절 이름이 받침으로 끝나서 "{0}이" 가 맞다.
            string body = DaySummaryFormatter.FormatBody(Ko(), new DaySummary(SpringLastDay, 1360, false), DisplayStepMinutes, DaysPerSeason);

            Assert.AreEqual("22:40에 잠들었어요.\n여름이 왔어요.", body);
        }

        [Test]
        public void FormatBody_AllLinesInKorean_HasThirteenLines()
        {
            var summary = new DaySummary(3, 1360, false);
            string[] labelKeys =
            {
                TextKeys.SummaryLineHarvested, TextKeys.SummaryLineGrew, TextKeys.SummaryLineOutOfSeason, TextKeys.SummaryLineQuestCompleted,
                TextKeys.SummaryLineCollected, TextKeys.SummaryLineBrought, TextKeys.SummaryLineWages, TextKeys.SummaryLineSkipped,
                TextKeys.SummaryLineCaught, TextKeys.SummaryLineShipped, TextKeys.SummaryLineEarned, TextKeys.SummaryLineForaged,
            };
            Assert.AreEqual(SummaryLineCount, labelKeys.Length);
            for (int i = 0; i < labelKeys.Length; i++)
            {
                summary.AddCount(GameText.Get(Ko(), labelKeys[i]), i + 1, SummaryLineOrder);
            }

            string body = DaySummaryFormatter.FormatBody(Ko(), summary, DisplayStepMinutes);

            Assert.AreEqual(ExpectedBodyLines, body.Split('\n').Length);
            StringAssert.StartsWith("22:40에 잠들었어요.\n", body);
        }

        [Test]
        public void FormatBody_DialogueInKorean_EndsWithFriendship()
        {
            Assert.AreEqual("안녕\n호감도 2 / 5", DialogueFormatter.FormatBody(Ko(), "안녕", 2, 5));
        }

        [Test]
        public void FormatHint_InKorean_ShowsMinimumFriendship()
        {
            Assert.AreEqual("호감도 2 이상", WorkPanel.FormatHint(Ko(), 2));
        }

        [Test]
        public void FormatCrate_InKorean_ShowsCount()
        {
            Assert.AreEqual("상자 12/60", WorkPanel.FormatCrate(Ko(), 12, 60));
        }

        [TestCase(WorkStatus.DayOff, "쉬는 날")]
        [TestCase(WorkStatus.Worked, "일함")]
        [TestCase(WorkStatus.Unpaid, "돈 부족")]
        [TestCase(WorkStatus.NoBarn, "축사 없음")]
        [TestCase(WorkStatus.BoxFull, "상자 가득")]
        [TestCase(WorkStatus.NoAtelier, "공방 없음")]
        [TestCase(WorkStatus.NoRancher, "동물 일꾼 없음")]
        [TestCase(WorkStatus.NoIngredients, "재료 없음")]
        public void FormatStatus_InKorean_ShowsStatus(WorkStatus status, string expected)
        {
            Assert.AreEqual(expected, WorkPanel.FormatStatus(Ko(), status));
        }

        [Test]
        public void FormatLevel_HeartsInKorean_ShowsHearts()
        {
            Assert.AreEqual("하트 2/5", AlmanacPanel.FormatLevel(Ko(), TextKeys.AlmanacHearts, 2, 5));
        }

        [Test]
        public void FormatLevel_FriendshipInKorean_ShowsFriendship()
        {
            Assert.AreEqual("호감도 0/5", AlmanacPanel.FormatLevel(Ko(), TextKeys.AlmanacFriendship, 0, 5));
        }

        [Test]
        public void Notice_ShippedInKorean_PutsCountFirst()
        {
            Assert.AreEqual("12개 출하", GameText.Format(Ko(), TextKeys.NoticeShipped, "12"));
        }

        [Test]
        public void Notice_NewEntryMoreInKorean_ShowsNameAndCount()
        {
            Assert.AreEqual("새 항목: 당근 +3", GameText.Format(Ko(), TextKeys.NoticeNewEntryMore, GameText.Get(Ko(), TextKeys.ItemName("Carrot")), "3"));
        }

        [Test]
        public void Notice_FestivalNextInKorean_ShowsDate()
        {
            Assert.AreEqual(
                "다음 축제: 여름 28일",
                GameText.Format(Ko(), TextKeys.NoticeFestivalNext, ClockTextFormatter.FormatDate(Ko(), Season.Summer, 28)));
        }

        [Test]
        public void Notice_FestivalOpensAtInKorean_ShowsTime()
        {
            Assert.AreEqual("10:00에 열려요", GameText.Format(Ko(), TextKeys.NoticeFestivalOpensAt, ClockTextFormatter.FormatTime(600)));
        }

        [Test]
        public void Notice_FestivalEveInKorean_ShowsTomorrowsFestival()
        {
            string title = GameText.Get(Ko(), TextKeys.FestivalTitle(Season.Summer));

            Assert.AreEqual("내일은 물고기 축제", GameText.Format(Ko(), TextKeys.NoticeFestivalEve, title));
        }

        private static StringTable Ko()
        {
            return TestStrings.Korean();
        }
    }
}
