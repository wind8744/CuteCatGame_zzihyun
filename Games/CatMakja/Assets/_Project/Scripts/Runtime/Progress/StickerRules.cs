using System;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim.Stickers;

namespace CatGames.CatMakja.Progress
{
    /// <summary>
    /// 진행 스티커: 저장된 것에서 셈한다. 그래서 스티커북이 생기기 전에 대회를 끝낸 저장도, 적다가 꺼진 저장도 다음에 켤 때 제 것을 받는다.
    /// </summary>
    public static class StickerRules
    {
        public static StickerSet FromProgress(CupBoard cup, CupBoard league, CourseRecords records, StickerBook book, DailyDiary diary, MatchMenuAsset menu)
        {
            if (cup == null) throw new ArgumentNullException(nameof(cup));
            if (league == null) throw new ArgumentNullException(nameof(league));
            StickerSet earned = default;
            if (cup.IsChampion) earned = earned.With(StickerId.Champion);
            if (cup.IsCleanSweep) earned = earned.With(StickerId.NoGentle);
            if (league.IsChampion) earned = earned.With(StickerId.SpicyCrown);
            if (diary.HasWin) earned = earned.With(StickerId.DailyWin);
            if (book.HasWonWithEveryItem) earned = earned.With(StickerId.EveryItem);
            if (HasRunEverywhere(records, menu)) earned = earned.With(StickerId.EveryCourse);
            return earned;
        }

        private static bool HasRunEverywhere(CourseRecords records, MatchMenuAsset menu)
        {
            for (int i = 0; i < menu.CourseCount; i++)
            {
                if (records.RunOf(menu.GetCourse(i).CourseName) == 0) return false;
            }

            return menu.CourseCount > 0;
        }
    }
}
