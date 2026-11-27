using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 빌더가 만든 SO_SeasonSettings_Main 이 제품 결정(한 계절 28일, 계절별 비·눈 확률)과 날씨의 표(명세 6.4절)와 맞는지 확인한다.
    /// 값의 원본은 빌더의 상수다. 여기가 깨지면 에셋이 아니라 빌더를 고치고 다시 돌린다.
    /// </summary>
    public sealed class SeasonAssetTests
    {
        private const string SettingsAssetPath = "Assets/_Project/Data/SO_SeasonSettings_Main.asset";

        private const int DaysPerSeason = 28;
        private const int DaysPerYear = 112;
        private const int WeatherSeed = 289633;

        private const int FirstDay = 1;
        private const int FirstSummerDay = 29;
        private const int FirstDayOfSecondYear = 113;
        private const int MaxDay = 999999;

        // 기존 PlayMode 테스트가 날을 넘겨 닿는 날의 범위와, 그 날들의 주사위가 넘어야 하는 값.
        private const int FirstOlderTestDay = 2;
        private const int LastOlderTestDay = 10;
        private const int MinOlderTestRoll = 50;

        // 처음으로 비가 오는 "계절의 첫날" (다섯째 해 봄 1일).
        private const int RainySeasonStartDay = 449;
        private const int RainySeasonStartYear = 5;

        // 비율을 보는 기간(열 해)과 확률에서 벗어나도 되는 폭 (퍼센트 포인트).
        private const int TenYearsOfDays = 1120;
        private const float ChanceTolerancePercent = 8f;
        private const float PercentScale = 100f;

        // 날씨의 조명이 어두워져도 되는 가장 낮은 값.
        private const float MinWetLight = 0.5f;

        [Test]
        public void SeasonSettings_Calendar_MatchesProductDecision()
        {
            SeasonSettings settings = LoadSettings();

            Assert.AreEqual(DaysPerSeason, settings.DaysPerSeason, "한 계절의 날 수");
            AssertDate(settings, FirstDay, Season.Spring, 1, 1);
            AssertDate(settings, FirstSummerDay, Season.Summer, 1, 1);
            AssertDate(settings, FirstDayOfSecondYear, Season.Spring, 1, 2);
        }

        [Test]
        public void SeasonSettings_WeatherChances_MatchProductDecision()
        {
            SeasonSettings settings = LoadSettings();

            AssertChances(settings, Season.Spring, 25, 0);
            AssertChances(settings, Season.Summer, 20, 0);
            AssertChances(settings, Season.Autumn, 25, 0);
            AssertChances(settings, Season.Winter, 0, 30);
        }

        [Test]
        public void Weather_FirstYear_MatchesDesignTable()
        {
            SeasonSettings settings = LoadSettings();
            var rainyDays = new HashSet<int>(
                new[] { 12, 21, 23, 24, 25, 28, 33, 36, 39, 47, 51, 55, 61, 72, 78, 79, 82, 83, 84 });
            var snowyDays = new HashSet<int>(new[] { 87, 88, 94, 96, 109, 111 });

            for (int day = FirstDay; day <= DaysPerYear; day++)
            {
                Weather expected = Weather.Clear;
                if (rainyDays.Contains(day))
                {
                    expected = Weather.Rain;
                }
                else if (snowyDays.Contains(day))
                {
                    expected = Weather.Snow;
                }

                Assert.AreEqual(expected, settings.GetWeather(day), "날씨의 표(명세 6.4절)와 다르다. 날 " + Text(day));
            }
        }

        [Test]
        public void Weather_DaysReachedByOlderTests_AreClear()
        {
            SeasonSettings settings = LoadSettings();
            const string Reason = "기존 PlayMode 테스트가 이 날들을 지나간다 (명세 6.4절). 날 ";

            for (int day = FirstDay; day <= LastOlderTestDay; day++)
            {
                Assert.AreEqual(Weather.Clear, settings.GetWeather(day), Reason + Text(day));
            }

            Assert.AreEqual(Weather.Clear, settings.GetWeather(MaxDay), Reason + Text(MaxDay));

            // 주사위가 넉넉히 커서 봄의 비 확률을 조금 올려도 이 날들이 맑다.
            for (int day = FirstOlderTestDay; day <= LastOlderTestDay; day++)
            {
                Assert.GreaterOrEqual(
                    GameCalendar.RollWeather(day, WeatherSeed), MinOlderTestRoll, Reason + Text(day) + " 의 주사위");
            }
        }

        [Test]
        public void Weather_SeasonStartsOfFirstTwoYears_AreClear()
        {
            SeasonSettings settings = LoadSettings();
            int[] seasonStarts = { 29, 57, 85, 113, 141, 169, 197 };

            for (int i = 0; i < seasonStarts.Length; i++)
            {
                int day = seasonStarts[i];
                Assert.AreEqual(1, settings.GetDayOfSeason(day), "전제: 계절의 첫날이 아니다. 날 " + Text(day));
                Assert.AreEqual(Weather.Clear, settings.GetWeather(day), "계절의 첫날에 비나 눈이 온다. 날 " + Text(day));
            }
        }

        [Test]
        public void Weather_DaysUsedByNewTests_MatchHelpers()
        {
            SeasonSettings settings = LoadSettings();

            AssertWeather(settings, 11, Weather.Clear);
            AssertWeather(settings, 12, Weather.Rain);
            AssertWeather(settings, 13, Weather.Clear);
            AssertWeather(settings, 28, Weather.Rain);
            AssertWeather(settings, 86, Weather.Clear);
            AssertWeather(settings, 87, Weather.Snow);
            AssertWeather(settings, 200, Weather.Clear);
            AssertWeather(settings, 448, Weather.Clear);
            AssertWeather(settings, RainySeasonStartDay, Weather.Rain);
            AssertDate(settings, RainySeasonStartDay, Season.Spring, 1, RainySeasonStartYear);
        }

        [Test]
        public void Weather_TenYears_FitsSeasonAndChance()
        {
            SeasonSettings settings = LoadSettings();
            var wetDays = new int[GameCalendar.SeasonCount];
            var allDays = new int[GameCalendar.SeasonCount];

            for (int day = FirstDay; day <= TenYearsOfDays; day++)
            {
                Season season = settings.GetSeason(day);
                Weather weather = settings.GetWeather(day);
                allDays[(int)season]++;
                if (season == Season.Winter)
                {
                    Assert.AreNotEqual(Weather.Rain, weather, "겨울에 비가 온다. 날 " + Text(day));
                }
                else
                {
                    Assert.AreNotEqual(Weather.Snow, weather, "겨울이 아닌데 눈이 온다. 날 " + Text(day));
                }

                if (weather != Weather.Clear)
                {
                    wetDays[(int)season]++;
                }
            }

            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                var season = (Season)i;
                float chance = settings.GetRainPercent(season) + settings.GetSnowPercent(season);
                float ratio = wetDays[i] * PercentScale / allDays[i];
                Assert.AreEqual(chance, ratio, ChanceTolerancePercent, season + " 의 비·눈 비율이 확률에서 멀다");
            }
        }

        [Test]
        public void SeasonSettings_WeatherLights_DimWetDaysOnly()
        {
            SeasonSettings settings = LoadSettings();
            Color rain = settings.GetWeatherLight(Weather.Rain);
            Color snow = settings.GetWeatherLight(Weather.Snow);

            Assert.AreEqual(Color.white, settings.GetWeatherLight(Weather.Clear), "맑은 날의 조명에 색이 곱해진다");
            AssertDimmed(rain, "비");
            AssertDimmed(snow, "눈");
            Assert.LessOrEqual(rain.r, snow.r, "비 오는 날이 눈 오는 날보다 밝다 (r)");
            Assert.LessOrEqual(rain.g, snow.g, "비 오는 날이 눈 오는 날보다 밝다 (g)");
            Assert.LessOrEqual(rain.b, snow.b, "비 오는 날이 눈 오는 날보다 밝다 (b)");
        }

        [Test]
        public void SeasonSettings_Overlay_FallsFasterInRainThanSnow()
        {
            SeasonSettings settings = LoadSettings();

            Assert.AreEqual(Vector2.zero, settings.GetOverlayScroll(Weather.Clear), "맑은 날에 무늬가 밀린다");
            Assert.Greater(
                settings.GetOverlayScroll(Weather.Rain).y, settings.GetOverlayScroll(Weather.Snow).y, "비가 눈보다 느리게 떨어진다");
            Assert.Greater(settings.GetOverlayScroll(Weather.Snow).y, 0f, "눈이 아래로 떨어지지 않는다");
            Assert.Greater(settings.OverlayTileUnits, 0f, "무늬 한 번의 크기");
        }

        private static SeasonSettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SeasonSettings>(SettingsAssetPath);
            Assert.IsNotNull(
                settings, "에셋이 없다: " + SettingsAssetPath + ". 빌더를 다시 돌렸는가 (PlaceholderWorldBuilder.Build)");
            return settings;
        }

        private static void AssertDate(SeasonSettings settings, int day, Season season, int dayOfSeason, int year)
        {
            string label = "날 " + Text(day);
            Assert.AreEqual(season, settings.GetSeason(day), label + " 의 계절");
            Assert.AreEqual(dayOfSeason, settings.GetDayOfSeason(day), label + " 의 계절 안의 날");
            Assert.AreEqual(year, settings.GetYear(day), label + " 의 해");
        }

        private static void AssertChances(SeasonSettings settings, Season season, int rainPercent, int snowPercent)
        {
            Assert.AreEqual(rainPercent, settings.GetRainPercent(season), season + " 의 비 확률");
            Assert.AreEqual(snowPercent, settings.GetSnowPercent(season), season + " 의 눈 확률");
        }

        private static void AssertWeather(SeasonSettings settings, int day, Weather expected)
        {
            Assert.AreEqual(expected, settings.GetWeather(day), "새 테스트가 기대는 날씨가 다르다 (명세 6.4절). 날 " + Text(day));
        }

        // 세 성분이 어두워지되 절반보다는 밝고, 알파는 그대로다.
        private static void AssertDimmed(Color light, string weatherName)
        {
            Assert.That(light.r, Is.GreaterThan(MinWetLight).And.LessThan(1f), weatherName + " 의 조명 (r)");
            Assert.That(light.g, Is.GreaterThan(MinWetLight).And.LessThan(1f), weatherName + " 의 조명 (g)");
            Assert.That(light.b, Is.GreaterThan(MinWetLight).And.LessThan(1f), weatherName + " 의 조명 (b)");
            Assert.AreEqual(1f, light.a, weatherName + " 의 조명 (알파)");
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
