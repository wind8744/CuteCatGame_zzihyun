using System;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Stickers;
using CatGames.Core.Save;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기 하나의 결과를 적는 한 곳: 대회의 진행, 코스 기록, 오늘의 골목, 스티커.
    /// 섹션들의 메모리를 먼저 다 바꾸고 파일에는 한 번에 쓴다. 쓰다가 꺼지면 그 경기가 통째로 있거나 통째로 없다.
    /// </summary>
    public sealed class MatchLedger
    {
        private readonly SaveSystem _saves;
        private readonly CourseRecords _records;
        private readonly StickerBook _book;
        private readonly DailyDiary _diary;
        private readonly CupBoard _cup;
        private readonly CupBoard _league;
        private readonly MatchMenuAsset _menu;

        public MatchLedger(SaveSystem saves, CourseRecords records, StickerBook book, DailyDiary diary, CupBoard cup, CupBoard league, MatchMenuAsset menu)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _records = records ?? throw new ArgumentNullException(nameof(records));
            _book = book ?? throw new ArgumentNullException(nameof(book));
            _diary = diary ?? throw new ArgumentNullException(nameof(diary));
            _cup = cup ?? throw new ArgumentNullException(nameof(cup));
            _league = league ?? throw new ArgumentNullException(nameof(league));
            _menu = menu != null ? menu : throw new ArgumentNullException(nameof(menu));
        }

        /// <summary>승패가 정해진 순간에 한 번 부른다. run 은 대회나 리그의 판일 때만 있다.</summary>
        public MatchNews Record(in MatchReport report, CupRun run)
        {
            var news = new MatchNews();
            if (report.Plan.CountsForRecords) NoteRecords(report, ref news);
            if (!report.Day.IsNone) NoteDay(report, ref news);
            if (report.PlayerWon) _book.NoteWin(report.Item);
            news.Stickers = _book.Add(report.Stickers);

            // 판이 갈렸으면 여기서 파일에 쓰인다. 위에서 바꾼 것도 함께 담긴다.
            bool wasCrowned = _league.IsChampion;
            run?.Record(report.PlayerWon);
            news.IsCrowned = !wasCrowned && _league.IsChampion;

            // 진행 스티커는 방금 적힌 진행에서 나온다. 이 앞에서 꺼져도 다음에 켤 때 CatchUp 이 붙인다.
            news.Stickers = news.Stickers.Union(AddFromProgress());
            _saves.Save();
            return news;
        }

        /// <summary>저장된 진행에 걸맞은 스티커가 빠져 있으면 조용히 붙인다. 타이틀이 열릴 때 부른다.</summary>
        public void CatchUp()
        {
            if (!AddFromProgress().IsEmpty) _saves.Save();
        }

        private StickerSet AddFromProgress()
        {
            return _book.Add(StickerRules.FromProgress(_cup, _league, _records, _book, _diary, _menu));
        }

        private void NoteRecords(in MatchReport report, ref MatchNews news)
        {
            string course = report.Plan.Course.CourseName;
            if (report.Ours.Finished && _records.OfferRun(course, report.Ours.Ticks) == RecordNews.Better)
            {
                news.IsRunRecord = true;
                news.RunTicks = report.Ours.Ticks;
            }

            if (report.Theirs.Ticks > 0 && _records.OfferHold(course, new HoldRecord(report.Theirs.Ticks, ReachOf(report.Theirs))) == RecordNews.Better)
            {
                news.IsHoldRecord = true;
                news.HoldTicks = report.Theirs.Ticks;
            }
        }

        private void NoteDay(in MatchReport report, ref MatchNews news)
        {
            bool hadWin = _diary.TryGet(report.Day, out DailyResult before) && before.IsWon;
            var result = new DailyResult(report.Plan.Course.CourseName, report.PlayerWon, report.Ours.Finished ? report.Ours.Ticks : 0, ReachOf(report.Ours));
            _diary.Offer(report.Day, result);
            news.IsStamped = report.PlayerWon && !hadWin;
        }

        // 천분율로 내린다. 결승선을 넘었을 때만 꽉 찬다.
        private static int ReachOf(TurnRecord record)
        {
            if (record.Finished) return HoldRecord.FullReach;
            int reach = (int)(record.Progress * HoldRecord.FullReach);
            return Math.Min(Math.Max(reach, 0), HoldRecord.FullReach - 1);
        }
    }
}
