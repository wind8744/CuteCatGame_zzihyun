using System;
using System.Globalization;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using static CatGames.CatVillage.Editor.EditorAssetUtil;

namespace CatGames.CatVillage.Editor
{
    /// <summary>계절과 날씨의 임시 수치와 그림. 수치가 SO_SeasonSettings_Main 의 원본이고, 계절의 풀·나무 타일과 날씨의 그림·무늬를 만든다.</summary>
    internal static class PlaceholderSeasons
    {
        internal const string SettingsAssetPath = PlaceholderWorldBuilder.DataFolder + "/SO_SeasonSettings_Main.asset";

        private const int DaysPerSeason = 28;

        // 날씨의 씨앗. 이 값에서 날 2~10 의 주사위가 전부 52 이상이라 봄의 비 확률이 52 이하인 한 그 날들이 맑다 (기존 테스트가 거치는 날).
        // 바꾸면 모든 날의 날씨가 바뀐다: 명세 6.4절의 표와 SeasonAssetTests 를 함께 고친다.
        private const int WeatherSeed = 289633;
        private const float OverlayTileUnits = 384f;

        // 기존 테스트가 날을 넘겨 닿는 날의 범위. 이 날들과 날짜의 상한은 맑아야 한다.
        private const int FirstClearDay = 2;
        private const int LastClearDay = 10;

        /// <summary>수치가 서로 맞는지 본다. 에셋을 건드리지 않는다. 어긋나면 InvalidOperationException.</summary>
        internal static void Validate()
        {
            int[] rain = CreateRainPercent();
            int[] snow = CreateSnowPercent();
            ValidateChances(rain, snow);
            for (int day = FirstClearDay; day <= LastClearDay; day++)
            {
                ValidateClearDay(day, rain, snow);
            }

            ValidateClearDay(GameClock.MaxDay, rain, snow);
        }

        /// <summary>SO_SeasonSettings_Main 의 모든 필드를 이 파일의 수치로 다시 쓴다.</summary>
        internal static void BuildSettings()
        {
            var settings = LoadOrCreateAsset<SeasonSettings>(SettingsAssetPath);
            SetInt(settings, "_daysPerSeason", DaysPerSeason);
            SetInt(settings, "_weatherSeed", WeatherSeed);
            SetIntArray(settings, "_rainPercent", CreateRainPercent());
            SetIntArray(settings, "_snowPercent", CreateSnowPercent());

            // 조명의 수치는 선형 공간의 배수다 (0.72 는 화면에서 약 87 % 로 보인다). 화면을 보지 않고 정한 출발값이다.
            SetColor(settings, "_rainLight", new Color(0.72f, 0.78f, 0.88f, 1f));
            SetColor(settings, "_snowLight", new Color(0.88f, 0.90f, 0.96f, 1f));

            // 1초에 미는 무늬의 반복 수. x 가 커지면 그림이 왼쪽으로, y 가 커지면 아래로 간다.
            SetVector2(settings, "_rainScroll", new Vector2(0.15f, 1.6f));
            SetVector2(settings, "_snowScroll", new Vector2(0.05f, 0.25f));
            SetFloat(settings, "_overlayTileUnits", OverlayTileUnits);
        }

        // 하루에 비가 올 확률 (퍼센트). 봄, 여름, 가을, 겨울 순이다.
        private static int[] CreateRainPercent()
        {
            return new[] { 25, 20, 25, 0 };
        }

        // 하루에 눈이 올 확률 (퍼센트). 겨울에만 온다.
        private static int[] CreateSnowPercent()
        {
            return new[] { 0, 0, 0, 30 };
        }

        private static void ValidateChances(int[] rain, int[] snow)
        {
            if (rain.Length != GameCalendar.SeasonCount || snow.Length != GameCalendar.SeasonCount)
            {
                throw new InvalidOperationException(
                    "날씨의 확률은 계절마다 하나씩이어야 한다: 비 " + Text(rain.Length) + "개, 눈 " + Text(snow.Length) + "개");
            }

            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                var season = (Season)i;
                if (rain[i] < 0 || rain[i] > GameCalendar.PercentScale
                    || snow[i] < 0 || snow[i] > GameCalendar.PercentScale
                    || rain[i] + snow[i] > GameCalendar.PercentScale)
                {
                    throw new InvalidOperationException(
                        season + " 의 날씨 확률이 0 이상 100 이하가 아니거나 둘의 합이 100 을 넘는다: 비 "
                        + Text(rain[i]) + ", 눈 " + Text(snow[i]));
                }

                // 눈은 겨울에만 오고 겨울에는 비가 오지 않는다.
                if (season == Season.Winter ? rain[i] != 0 : snow[i] != 0)
                {
                    throw new InvalidOperationException(
                        season + " 에 올 수 없는 날씨의 확률이 0 이 아니다 (눈은 겨울에만, 겨울에는 비가 없다): 비 "
                        + Text(rain[i]) + ", 눈 " + Text(snow[i]));
                }
            }
        }

        private static void ValidateClearDay(int day, int[] rain, int[] snow)
        {
            int season = (int)GameCalendar.GetSeason(day, DaysPerSeason);
            int roll = GameCalendar.RollWeather(day, WeatherSeed);
            Weather weather = GameCalendar.PickWeather(day, roll, rain[season], snow[season]);
            if (weather != Weather.Clear)
            {
                throw new InvalidOperationException(
                    "기존 테스트가 날을 넘겨 닿는 날에 비가 온다. 씨앗이나 봄의 확률을 바꿨다면 명세 6.4절을 다시 계산한다: 날 "
                    + Text(day) + ", 주사위 " + Text(roll) + ", " + weather);
            }
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
