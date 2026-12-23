using System;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 곡과 환경음의 하루 시간표 (M10e §3). 상태가 없는 순수 함수이고 할당이 없다. 무엇이 났고 언제 넘어가는지는 MusicDirector 가 안다.
    /// 편곡과 쉬는 아침·저녁은 날짜에서 나오므로 저장하지 않는다. 방금 들었는가 (실제 시간) 만 MusicMoment 가 실어 온다.
    /// </summary>
    public static class MusicPlan
    {
        // DailyRoll 의 자리. 서로 다른 주사위다
        private const int RestSlot = 0;
        private const int ArrangementSlot = 1;
        private const int Arrangements = 2;

        private const int EveningRestSlot = 18;

        public static MusicRequest Decide(in MusicMoment moment, MusicSettings music)
        {
            SongTurn turn = PickTurn(moment, music);
            return new MusicRequest(turn, PickSong(turn, moment, music), PickBed(moment, music), moment.IsAtFestival ? AmbienceId.Festival : AmbienceId.None);
        }

        /// <summary>날짜가 정한, 곡 없이 환경음만 흐르는 아침인가. 계절의 첫날은 새 곡을 들려주려고 쉬지 않고, 이틀을 이어 쉬지 않는다.</summary>
        public static bool IsRestMorning(int day, int dayOfSeason, MusicSettings music)
        {
            return dayOfSeason > 1 && RollsRest(day, music) && !RollsRest(day - 1, music);
        }

        /// <summary>곡이 쉬는 동안 음악의 음량을 고를 때 들려줄 곡: 저녁부터는 저녁 곡, 그 전에는 그날의 낮 곡이다. 쉬는 아침·저녁에도 있다.</summary>
        public static SongId PickPreview(in MusicMoment moment, MusicSettings music)
        {
            return moment.MinuteOfDay >= music.EveningMinute ? SongId.Evening : PickDaySong(moment, IsFullDay(moment.Day, music));
        }

        // 하루를 짧게 사는 사람에게는 같은 가락이 몇 분마다 온다. 실제 시간으로 방금 들었으면 쉰다 (이틀을 이어 쉴 수도 있다). 계절의 첫날은 새 곡이라 앞선다
        private static bool IsQuietMorning(in MusicMoment moment, MusicSettings music)
        {
            return moment.DayOfSeason > 1 && (moment.IsDaySongRecent || IsRestMorning(moment.Day, moment.DayOfSeason, music));
        }

        // 아침이 쉰 날의 저녁은 쉬지 않는다: 오래 머문 하루에는 적어도 한 곡이 흐른다. 앞의 이틀이 모두 쉬는 주사위였으면 쉬지 않아 사흘을 잇지 않는다
        private static bool IsQuietEvening(in MusicMoment moment, MusicSettings music)
        {
            return moment.DayOfSeason > 1 && !IsQuietMorning(moment, music)
                && RollsRestEvening(moment.Day, music) && !(RollsRestEvening(moment.Day - 1, music) && RollsRestEvening(moment.Day - 2, music));
        }

        private static SongTurn PickTurn(in MusicMoment moment, MusicSettings music)
        {
            if (moment.IsAtFestival)
            {
                return SongTurn.Festival;
            }

            int minute = moment.MinuteOfDay;
            if (minute < music.DayLastMinute)
            {
                return IsQuietMorning(moment, music) ? SongTurn.None : SongTurn.Day;
            }

            if (music.HasAfternoon && minute >= music.AfternoonMinute && minute < music.AfternoonLastMinute)
            {
                return SongTurn.Afternoon;
            }

            bool isEvening = minute >= music.EveningMinute && minute < music.EveningLastMinute;
            return isEvening && !IsQuietEvening(moment, music) ? SongTurn.Evening : SongTurn.None;
        }

        private static SongId PickSong(SongTurn turn, in MusicMoment moment, MusicSettings music)
        {
            switch (turn)
            {
                case SongTurn.None:
                    return SongId.None;
                case SongTurn.Day:
                    return PickDaySong(moment, IsFullDay(moment.Day, music));
                case SongTurn.Afternoon:
                    // 아침에 들은 것의 다른 편곡
                    return PickDaySong(moment, !IsFullDay(moment.Day, music));
                case SongTurn.Evening:
                    return SongId.Evening;
                case SongTurn.Festival:
                    return SongId.Festival;
                default:
                    throw new ArgumentOutOfRangeException(nameof(turn), turn, "곡이 없는 차례다");
            }
        }

        private static SongId PickDaySong(in MusicMoment moment, bool isFull)
        {
            if (moment.Weather == Weather.Rain)
            {
                return SongId.DayRain;
            }

            switch (moment.Season)
            {
                case Season.Spring:
                    return isFull ? SongId.DaySpringFull : SongId.DaySpringLight;
                case Season.Summer:
                    return isFull ? SongId.DaySummerFull : SongId.DaySummerLight;
                case Season.Autumn:
                    return isFull ? SongId.DayAutumnFull : SongId.DayAutumnLight;
                case Season.Winter:
                    return isFull ? SongId.DayWinterFull : SongId.DayWinterLight;
                default:
                    throw new ArgumentOutOfRangeException(nameof(moment), moment.Season, "곡이 없는 계절이다");
            }
        }

        // 날씨의 소리가 낮과 밤을 대신한다. 눈은 소리가 없어 집 안에서는 맑은 날과 같다
        private static AmbienceId PickBed(in MusicMoment moment, MusicSettings music)
        {
            if (moment.IsIndoor)
            {
                return moment.Weather == Weather.Rain ? AmbienceId.HomeRain : AmbienceId.Home;
            }

            switch (moment.Weather)
            {
                case Weather.Rain:
                    return AmbienceId.Rain;
                case Weather.Snow:
                    return AmbienceId.Snow;
            }

            if (moment.MinuteOfDay >= music.NightMinute)
            {
                return moment.Season == Season.Winter ? AmbienceId.NightWinter : AmbienceId.NightWarm;
            }

            switch (moment.Season)
            {
                case Season.Spring:
                    return AmbienceId.DaySpring;
                case Season.Summer:
                    return AmbienceId.DaySummer;
                case Season.Autumn:
                    return AmbienceId.DayAutumn;
                case Season.Winter:
                    return AmbienceId.DayWinter;
                default:
                    throw new ArgumentOutOfRangeException(nameof(moment), moment.Season, "환경음이 없는 계절이다");
            }
        }

        private static bool RollsRest(int day, MusicSettings music)
        {
            return DailyRoll.Roll(day, RestSlot, music.Seed, GameCalendar.PercentScale) < music.RestMorningPercent;
        }

        private static bool RollsRestEvening(int day, MusicSettings music)
        {
            return DailyRoll.Roll(day, EveningRestSlot, music.Seed, GameCalendar.PercentScale) < music.RestEveningPercent;
        }

        // 이틀을 한 벌로 묶어 두 편곡을 하나씩 낸다. 날마다 따로 뽑으면 같은 편곡이 며칠씩 이어진다
        private static bool IsFullDay(int day, MusicSettings music)
        {
            bool isEvenFull = DailyRoll.Roll(day / Arrangements, ArrangementSlot, music.Seed, Arrangements) == 0;
            return day % Arrangements == 0 == isEvenFull;
        }
    }
}
