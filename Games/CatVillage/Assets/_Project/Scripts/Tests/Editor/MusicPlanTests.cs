using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using CatGames.CatVillage.Audio;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>곡과 환경음의 시간표 (M10e §3.1, §3.2, §3.4). 수치는 실제 에셋의 것이다.</summary>
    public sealed class MusicPlanTests
    {
        private const int Dawn = 360;
        private const int Noon = 720;
        private const int Dusk = 1020;
        private const int Night = 1260;
        private const int LastMinute = 1439;
        private const int DaysPerSeason = 28;

        // 쉬는 아침도 쉬는 저녁도 아닌 날
        private const int PlainDay = 2;
        private const int YearDays = DaysPerSeason * GameCalendar.SeasonCount;

        private AudioSetAsset _audio;
        private MusicSettings _music;

        [SetUp]
        public void SetUp()
        {
            _audio = Object.Instantiate(AssetDatabase.LoadAssetAtPath<AudioSetAsset>(VillageAudioBuilder.AudioSetPath));
            _music = _audio.Music;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_audio);
        }

        [TestCase(360, SongTurn.Day)]
        [TestCase(480, SongTurn.Day)]
        [TestCase(659, SongTurn.Day)]
        [TestCase(660, SongTurn.None)]
        [TestCase(780, SongTurn.None)]
        [TestCase(1019, SongTurn.None)]
        [TestCase(1020, SongTurn.Evening)]
        [TestCase(1199, SongTurn.Evening)]
        [TestCase(1200, SongTurn.None)]
        [TestCase(1439, SongTurn.None)]
        public void Turn_FollowsTheHour(int minute, SongTurn expected)
        {
            MusicRequest request = Decide(minute);
            Assert.AreEqual(expected, request.Turn);
            Assert.AreEqual(expected == SongTurn.None, request.Song == SongId.None, "차례와 곡이 어긋난다");
        }

        [TestCase(Season.Spring, SongId.DaySpringFull, SongId.DaySpringLight)]
        [TestCase(Season.Summer, SongId.DaySummerFull, SongId.DaySummerLight)]
        [TestCase(Season.Autumn, SongId.DayAutumnFull, SongId.DayAutumnLight)]
        [TestCase(Season.Winter, SongId.DayWinterFull, SongId.DayWinterLight)]
        public void DaySong_OfSeason_UsesBothArrangements(Season season, SongId full, SongId light)
        {
            var heard = new List<SongId>();
            foreach (int day in DaysIn(season))
            {
                SongId song = Decide(Dawn, season, day: day).Song;
                if (song != SongId.None)
                {
                    heard.Add(song);
                }
            }

            CollectionAssert.AreEquivalent(new[] { full, light }, heard.Distinct());

            // 쉬는 날을 빼도 한쪽으로 쏠리지 않는다
            Assert.GreaterOrEqual(heard.Count(song => song == full), 8, "모두 나오는 편곡");
            Assert.GreaterOrEqual(heard.Count(song => song == light), 8, "가벼운 편곡");
        }

        [Test]
        public void DaySong_RepeatsTheSameArrangementAtMostTwice()
        {
            for (int day = 3; day <= DaysPerSeason; day++)
            {
                SongId[] three = Enumerable.Range(day - 2, 3).Select(each => Decide(Dawn, day: each).Song).ToArray();
                Assert.IsFalse(three[0] != SongId.None && three[0] == three[1] && three[1] == three[2], day + " 일까지 사흘이 같은 편곡이다");
            }
        }

        [Test]
        public void Preview_PicksTheHoursSong_EvenWhenItRests()
        {
            for (int day = 1; day <= YearDays; day++)
            {
                SongId atNoon = Preview(day, Noon);
                Assert.AreNotEqual(SongId.None, atNoon);
                SongId morning = Decide(Dawn, day: day).Song;
                Assert.IsTrue(morning == SongId.None || morning == atNoon, day + " 일의 낮 곡이 아니다");
                Assert.AreEqual(SongId.Evening, Preview(day, Night));
            }
        }

        [TestCase(Season.Spring)]
        [TestCase(Season.Summer)]
        [TestCase(Season.Autumn)]
        public void Rain_HasItsOwnSongAndBed(Season season)
        {
            MusicRequest morning = Decide(Dawn, season, Weather.Rain);
            Assert.AreEqual(SongId.DayRain, morning.Song);
            Assert.AreEqual(AmbienceId.Rain, morning.Bed);
            Assert.AreEqual(AmbienceId.Rain, Decide(LastMinute, season, Weather.Rain).Bed, "밤에도 비가 온다");
            Assert.AreEqual(AmbienceId.HomeRain, Decide(Dawn, season, Weather.Rain, isIndoor: true).Bed);
            Assert.AreEqual(SongId.Evening, Decide(Dusk, season, Weather.Rain).Song);
        }

        [Test]
        public void Snow_KeepsTheWinterSongAndChangesTheBed()
        {
            MusicRequest morning = Decide(Dawn, Season.Winter, Weather.Snow);
            Assert.That(morning.Song, Is.EqualTo(SongId.DayWinterFull).Or.EqualTo(SongId.DayWinterLight));
            Assert.AreEqual(AmbienceId.Snow, morning.Bed);
            Assert.AreEqual(AmbienceId.Snow, Decide(LastMinute, Season.Winter, Weather.Snow).Bed);
            Assert.AreEqual(AmbienceId.Home, Decide(Dawn, Season.Winter, Weather.Snow, isIndoor: true).Bed);
        }

        [TestCase(Season.Spring, AmbienceId.DaySpring, AmbienceId.NightWarm)]
        [TestCase(Season.Summer, AmbienceId.DaySummer, AmbienceId.NightWarm)]
        [TestCase(Season.Autumn, AmbienceId.DayAutumn, AmbienceId.NightWarm)]
        [TestCase(Season.Winter, AmbienceId.DayWinter, AmbienceId.NightWinter)]
        public void Bed_OfClearDay_ChangesAtNight(Season season, AmbienceId day, AmbienceId night)
        {
            Assert.AreEqual(day, Decide(Dawn, season).Bed);
            Assert.AreEqual(day, Decide(Night - 1, season).Bed);
            Assert.AreEqual(night, Decide(Night, season).Bed);
            Assert.AreEqual(AmbienceId.Home, Decide(Night, season, isIndoor: true).Bed, "집 안은 밤에도 같다");
        }

        [TestCase(600)]
        [TestCase(1020)]
        [TestCase(1199)]
        public void Festival_WinsOverTheHour_AndKeepsTheBed(int minute)
        {
            MusicRequest there = Decide(minute, isAtFestival: true);
            Assert.AreEqual(SongTurn.Festival, there.Turn);
            Assert.AreEqual(SongId.Festival, there.Song);
            Assert.AreEqual(AmbienceId.Festival, there.Place);
            Assert.AreEqual(AmbienceId.DaySpring, there.Bed);
            Assert.AreEqual(AmbienceId.None, Decide(minute).Place, "마을 밖에서 웅성거린다");
        }

        [Test]
        public void RestMornings_AreFew_NeverInARowNorOnASeasonsFirstDay()
        {
            int rests = 0;
            for (int day = 1; day <= YearDays; day++)
            {
                if (!IsRest(day))
                {
                    continue;
                }

                rests++;
                Assert.AreNotEqual(1, DayOfSeason(day), day + " 일은 계절의 첫날이다");
                Assert.IsFalse(IsRest(day + 1), day + " 일부터 이틀을 이어 쉰다");
                Assert.AreEqual(SongTurn.None, Decide(Dawn, day: day).Turn);
                Assert.AreEqual(SongTurn.Evening, Decide(Dusk, day: day).Turn, "아침을 쉰 날에는 저녁 곡이 난다");
            }

            Assert.That(rests, Is.InRange(YearDays / 12, YearDays / 6), "한 해의 쉬는 아침");
        }

        [Test]
        public void RestEvenings_AreAboutAThird_NeverThreeInARowNorOnAQuietDay()
        {
            const int Years = 10;
            int rests = 0;
            for (int day = 1; day <= YearDays * Years; day++)
            {
                if (Decide(Dusk, day: day).Turn != SongTurn.None)
                {
                    continue;
                }

                rests++;
                Assert.AreNotEqual(1, DayOfSeason(day), day + " 일은 계절의 첫날이다");
                Assert.AreEqual(SongTurn.Day, Decide(Dawn, day: day).Turn, day + " 일은 하루 내내 곡이 없다");
                Assert.IsFalse(
                    Decide(Dusk, day: day + 1).Turn == SongTurn.None && Decide(Dusk, day: day + 2).Turn == SongTurn.None, day + " 일부터 사흘 저녁을 이어 쉰다");
            }

            Assert.That(rests, Is.InRange(YearDays * Years / 5, YearDays * Years / 3), "열 해의 쉬는 저녁");
        }

        [Test]
        public void RecentDaySong_QuietsTheMorning_ButNotTheEveningNorASeasonsFirstDay()
        {
            Assert.AreEqual(SongTurn.Day, Decide(Dawn, day: PlainDay).Turn, "전제: 평범한 날이다");
            Assert.AreEqual(SongTurn.None, Decide(Dawn, day: PlainDay, isDaySongRecent: true).Turn, "방금 들은 곡이 또 난다");
            Assert.AreEqual(SongTurn.Festival, Decide(Dawn, day: PlainDay, isAtFestival: true, isDaySongRecent: true).Turn, "축제는 쉬지 않는다");
            for (int day = 1; day <= YearDays; day++)
            {
                Assert.AreEqual(SongTurn.Evening, Decide(Dusk, day: day, isDaySongRecent: true).Turn, day + " 일: 아침을 쉰 날에는 저녁 곡이 난다");
                if (DayOfSeason(day) == 1)
                {
                    Assert.AreEqual(SongTurn.Day, Decide(Dawn, day: day, isDaySongRecent: true).Turn, day + " 일: 새 계절의 곡이 먼저다");
                }
            }
        }

        [Test]
        public void Afternoon_IsOffUntilTurnedOn_ThenPlaysTheOtherArrangement()
        {
            Assert.IsFalse(_music.HasAfternoon);
            Assert.AreEqual(SongTurn.None, Decide(_music.AfternoonMinute).Turn);

            var serialized = new SerializedObject(_audio);
            serialized.FindProperty("_music._hasAfternoon").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            MusicRequest afternoon = Decide(_music.AfternoonMinute);
            Assert.AreEqual(SongTurn.Afternoon, afternoon.Turn);
            Assert.AreNotEqual(Decide(Dawn).Song, afternoon.Song);
            Assert.AreEqual(SongTurn.None, Decide(Noon).Turn);
            Assert.AreEqual(SongTurn.None, Decide(_music.AfternoonLastMinute).Turn);
        }

        [Test]
        public void Water_FadesWithDistance()
        {
            Assert.AreEqual(1f, _music.GetWaterLevel(0f));
            Assert.AreEqual(1f, _music.GetWaterLevel(_music.WaterNear));
            Assert.AreEqual(0f, _music.GetWaterLevel(_music.WaterFar));
            Assert.AreEqual(0f, _music.GetWaterLevel(_music.WaterFar + 10f));
            Assert.Greater(_music.GetWaterLevel(3f), _music.GetWaterLevel(5f));
        }

        private SongId Preview(int day, int minute)
        {
            var moment = new MusicMoment(day, DayOfSeason(day), minute, Season.Spring, Weather.Clear, false, false, false);
            return MusicPlan.PickPreview(moment, _music);
        }

        private bool IsRest(int day)
        {
            return MusicPlan.IsRestMorning(day, DayOfSeason(day), _music);
        }

        private MusicRequest Decide(
            int minute,
            Season season = Season.Spring,
            Weather weather = Weather.Clear,
            bool isIndoor = false,
            bool isAtFestival = false,
            int day = 1,
            bool isDaySongRecent = false)
        {
            return MusicPlan.Decide(new MusicMoment(day, DayOfSeason(day), minute, season, weather, isIndoor, isAtFestival, isDaySongRecent), _music);
        }

        private static IEnumerable<int> DaysIn(Season season)
        {
            return Enumerable.Range((int)season * DaysPerSeason + 1, DaysPerSeason);
        }

        private static int DayOfSeason(int day)
        {
            return GameCalendar.GetDayOfSeason(day, DaysPerSeason);
        }
    }
}
