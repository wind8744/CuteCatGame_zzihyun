using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim.Stickers;
using CatGames.Core;
using CatGames.Core.Events;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>엔딩 뒤의 화면 (M1 S5): 메뉴와 왕관, 열린 것을 알리는 카드, 매운맛 리그, 오늘의 골목, 자유 대전, 스티커북, 결과 카드의 소식.</summary>
    public sealed partial class LayoutTests
    {
        private const int TodayKey = 20261216;

        private static readonly string[] LeagueRounds = { "SpicyAlley", "SpicyRooftop", "SpicyMarket", "SpicyLiving" };

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator MenuAfterTheEnding_AndLeague_OnEveryDevice_Fit()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return FreshInstall(language);
                SeedCup(RoundNames.Length);
                yield return BootToTitle();
                yield return CheckAll("menu_stickers", TitleCanvas);
                Services.Get<CampaignProgress>().FinishEnding();
                yield return BootToTitle();
                yield return CheckAll("opening", OpeningCanvas, TitleCanvas);
                yield return Tap(OpeningCanvas + "/Content/Card/CloseButton");
                yield return CheckAll("menu_ended", TitleCanvas);

                yield return Tap(StartButton);
                foreach (string round in LeagueRounds)
                {
                    yield return Tap(LeagueCanvas + "/Card/Round_" + round);
                    yield return CheckAll("league_" + round, LeagueCanvas);
                }

                yield return Tap(LeagueCanvas + "/Card/OtherButton");
                yield return CheckAll("bracket_ended", BracketCanvas);
                for (int i = 0; i < LeagueRounds.Length; i++)
                {
                    Services.Get<CampaignProgress>().Win(LeagueRounds[i], false);
                    if (i == 1) yield return CheckLeague("league_half");
                }

                yield return CheckLeague("league_crowned");
                StampToday(true);
                yield return BootToTitle();
                yield return CheckAll("menu_crowned", TitleCanvas);
            }
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Daily_OnEveryDevice_EveryRuleAndResultFits()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return OpenAfterEnding(language);
                SeedCalendar();
                var today = new TestCalendar(TodayKey);
                Services.Unregister<ITodaySource>();
                Services.Register<ITodaySource>(today);
                yield return BootToTitle();
                yield return Tap(DailyButton);

                // 주머니 하나(다섯 날)에 변형 규칙이 다 나온다. 여덟 날이면 코스도 다 나온다.
                for (int i = 0; i < 8; i++)
                {
                    yield return CheckAll("daily" + i, DailyCanvas);
                    today.Today = today.Today.AddDays(-1);
                    Object.FindAnyObjectByType<CatGames.CatMakja.UI.DailyPage>().Refresh();
                }
            }
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Free_OnEveryDevice_EveryChoiceFits()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return OpenAfterEnding(language);
                var records = Services.Get<CourseRecords>();
                records.OfferRun("RooftopB", 59 * 60 + 59);
                records.OfferHold("RooftopB", new HoldRecord(60 * 60, 999));
                records.OfferRun("AlleyA", 1234);
                records.OfferHold("AlleyA", new HoldRecord(2345, HoldRecord.FullReach));
                yield return BootToTitle();
                yield return Tap(FreeButton);
                yield return CheckAll("free0", FreeCanvas);
                for (int i = 1; i <= 5; i++)
                {
                    yield return Tap(FreeCard + "/Map");
                    if (i == 1) yield return Tap(FreeCard + "/Course");
                    yield return Tap(FreeCard + "/Partner");
                    yield return Tap(FreeCard + "/Enemy");
                    yield return Tap(FreeCard + "/Level");
                    yield return Tap(FreeCard + "/Order");
                    yield return Tap(FreeCard + "/Mutator");
                    yield return CheckAll("free" + i, FreeCanvas);
                }
            }
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Stickers_OnEveryDevice_EveryNameAndHintFits()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return OpenAfterEnding(language);
                StickerSet some = default;
                for (int i = 0; i < StickerSet.StickerCount; i += 3) some = some.With((StickerId)i);
                Services.Get<StickerBook>().Add(some);
                yield return BootToTitle();
                yield return Tap(StickersButton);
                for (int i = 0; i < StickerSet.StickerCount; i++)
                {
                    yield return Tap(StickersCanvas + "/Card/Sticker_" + (StickerId)i);
                    yield return CheckAll("stickers" + i.ToString("00"), StickersCanvas);
                }

                StickerSet all = default;
                for (int i = 0; i < StickerSet.StickerCount; i++) all = all.With((StickerId)i);
                Services.Get<StickerBook>().Add(all);
                yield return BootToTitle();
                yield return Tap(StickersButton);
                yield return CheckAll("stickers_all", StickersCanvas);
            }
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator News_OnEveryDevice_EveryChipFits()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return OpenAfterEnding(language);
                yield return BootToTitle();
                yield return Tap(FreeButton);
                yield return Tap(FreeCard + "/StartButton");
                yield return WaitForScene(SceneNames.Game);
                Match.enabled = false;
                while (Director.Stage != MatchStage.Result) Step();
                var win = new TeamScore(true, 21.37f, 1f);
                var lose = new TeamScore(true, 24.02f, 1f);
                var bus = Services.Get<EventBus>();

                // 스티커의 이름 스물넷을 넷씩
                for (int i = 0; i < StickerSet.StickerCount; i += 4)
                {
                    StickerSet four = default;
                    for (int j = 0; j < 4; j++) four = four.With((StickerId)(i + j));
                    bus.Publish(new ResultReady { Mode = MatchMode.Free, Next = ResultNext.Again, News = new MatchNews { Stickers = four } });
                    yield return CheckResult("news_stickers" + i.ToString("00"), i % 8 == 0, i % 8 == 0 ? win : lose, i % 8 == 0 ? lose : win);
                }

                StickerSet one = default(StickerSet).With(StickerId.CucumberCombo);
                var news = new[]
                {
                    default(MatchNews),
                    new MatchNews { Stickers = one },
                    new MatchNews { IsRunRecord = true, RunTicks = 1282, IsHoldRecord = true, HoldTicks = 3600 },
                    new MatchNews { IsStamped = true, Stickers = one, IsRunRecord = true, RunTicks = 1282 },
                    new MatchNews { IsCrowned = true, Stickers = one.With(StickerId.SpicyCrown).With(StickerId.LastInch), IsRunRecord = true, RunTicks = 1282, IsHoldRecord = true, HoldTicks = 3600 },
                };
                MatchMode[] modes = { MatchMode.Free, MatchMode.Free, MatchMode.Free, MatchMode.Daily, MatchMode.League };
                for (int i = 0; i < news.Length; i++)
                {
                    foreach (bool won in new[] { true, false })
                    {
                        bus.Publish(new ResultReady { Mode = modes[i], Next = won && modes[i] == MatchMode.League ? ResultNext.Advance : ResultNext.Again, News = news[i] });
                        yield return CheckResult("news" + i + (won ? "_win" : "_lose"), won, won ? win : lose, won ? lose : win);
                    }
                }
            }
        }

        private IEnumerator CheckLeague(string screen)
        {
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return CheckAll(screen, LeagueCanvas);
        }

        private IEnumerator OpenAfterEnding(SystemLanguage language)
        {
            yield return FreshInstall(language);
            SeedCup(RoundNames.Length);
            Services.Get<CampaignProgress>().FinishEnding();
            Services.Get<StickerBook>().FinishOpening();
        }

        private static void StampToday(bool won)
        {
            Services.Get<DailyDiary>().Offer(Services.Get<ITodaySource>().Today, new DailyResult("AlleyA", won, 2000, HoldRecord.FullReach));
        }

        // 이긴 날, 해 본 날, 안 한 날이 섞인 달력. 결과의 글 네 가지가 앞의 네 날에 있다.
        private static void SeedCalendar()
        {
            CalendarDay.TryParse(TodayKey, out CalendarDay day);
            var diary = Services.Get<DailyDiary>();
            var results = new[]
            {
                new DailyResult("AlleyA", true, 2137, 1000), new DailyResult("AlleyA", false, 3599, 1000), new DailyResult("AlleyA", true, 0, 999), new DailyResult("AlleyA", false, 0, 480),
            };
            for (int i = 0; i < DailyDiary.CalendarDays; i++)
            {
                if (i % 5 != 4) diary.Offer(day.AddDays(-i), results[i % 4]);
            }
        }

        private sealed class TestCalendar : ITodaySource
        {
            public TestCalendar(int key)
            {
                Assert.IsTrue(CalendarDay.TryParse(key, out CalendarDay day));
                Today = day;
            }

            public CalendarDay Today { get; set; }
        }
    }
}
