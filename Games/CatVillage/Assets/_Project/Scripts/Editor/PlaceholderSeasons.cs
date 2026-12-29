using System;
using System.Collections.Generic;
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
        internal const string WeatherSpritesFolder = PlaceholderWorldBuilder.ProjectRoot + "/Art/Sprites/Weather";

        internal const int DaysPerSeason = 28;

        // 날씨의 씨앗. 이 값에서 날 2~10 의 주사위가 전부 52 이상이라 봄의 비 확률이 52 이하인 한 그 날들이 맑다 (기존 테스트가 거치는 날).
        // 바꾸면 모든 날의 날씨가 바뀐다: 명세 6.4절의 표와 SeasonAssetTests 를 함께 고친다.
        internal const int WeatherSeed = 289633;

        // 날씨 그림의 이름에서 날씨 앞에 붙는 말 (SPR_Icon_WeatherRain).
        private const string WeatherIconPrefix = "Weather";
        private const float OverlayTileUnits = 384f;

        // 무늬 텍스처의 한 변 (픽셀).
        private const int OverlaySize = 64;

        private const string GrassName = "Grass";
        private const string TreeName = "Tree";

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
            ValidateArt();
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

        /// <summary>
        /// 여름·가을·겨울의 풀과 나무 타일 여섯, 날씨의 그림 셋, 떨어지는 무늬 둘을 만든다. 봄의 풀과 나무는 기존 타일이고 여기서 건드리지 않는다.
        /// Validate 를 통과한 뒤에만 부른다.
        /// </summary>
        internal static void BuildArt()
        {
            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                var season = (Season)i;
                if (season == Season.Spring)
                {
                    continue;
                }

                PlaceholderArt.CreateTile(GrassName + GetSeasonName(season), PaintSeasonGrass(season));
                PlaceholderArt.CreateTile(TreeName + GetSeasonName(season), PaintSeasonTree(season));
            }

            PlaceholderArt.CreateSprite(GetWeatherIconPath(Weather.Clear), PaintWeatherIcon(Weather.Clear));
            PlaceholderArt.CreateSprite(GetWeatherIconPath(Weather.Rain), PaintWeatherIcon(Weather.Rain));
            PlaceholderArt.CreateSprite(GetWeatherIconPath(Weather.Snow), PaintWeatherIcon(Weather.Snow));
            PlaceholderArt.CreateRepeatingSprite(GetOverlayPath(Weather.Rain), OverlaySize, PaintOverlay(Weather.Rain));
            PlaceholderArt.CreateRepeatingSprite(GetOverlayPath(Weather.Snow), OverlaySize, PaintOverlay(Weather.Snow));
        }

        /// <summary>그 계절의 풀 타일 에셋. 봄은 기존 TILE_Grass 다.</summary>
        internal static string GetGrassTilePath(Season season)
        {
            return GetSeasonTilePath(GrassName, season);
        }

        /// <summary>그 계절의 나무 타일 에셋. 봄은 기존 TILE_Tree 다.</summary>
        internal static string GetTreeTilePath(Season season)
        {
            return GetSeasonTilePath(TreeName, season);
        }

        /// <summary>HUD 에 쓰는 날씨 그림: 같은 이름의 새 아이콘 (M10g S2). 임시 그림은 남아 있고 여기서 새 그림으로 바뀐다.</summary>
        internal static Sprite LoadWeatherIcon(Weather weather)
        {
            return PaintedIcons.Resolve(WeatherIconPrefix + GetWeatherName(weather), LoadRequiredAsset<Sprite>(GetWeatherIconPath(weather)));
        }

        /// <summary>날씨의 임시 그림 (SPR_Icon_Weather&lt;Weather&gt;).</summary>
        internal static string GetWeatherIconPath(Weather weather)
        {
            return WeatherSpritesFolder + "/SPR_Icon_" + WeatherIconPrefix + GetWeatherName(weather) + ".png";
        }

        /// <summary>떨어지는 무늬 (SPR_Weather_&lt;Weather&gt;). 비와 눈에만 있다.</summary>
        internal static string GetOverlayPath(Weather weather)
        {
            if (weather == Weather.Clear)
            {
                throw new ArgumentOutOfRangeException(nameof(weather), weather, "맑은 날에는 떨어지는 무늬가 없다");
            }

            return WeatherSpritesFolder + "/SPR_Weather_" + GetWeatherName(weather) + ".png";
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

        // ------------------------------------------------------------------ 그림

        private static string GetSeasonTilePath(string baseName, Season season)
        {
            // 봄의 타일은 이름에 계절이 없다 (지역 프리팹이 쓰는 기존 타일이다).
            string name = season == Season.Spring ? baseName : baseName + GetSeasonName(season);
            return PlaceholderArt.TilesFolder + "/TILE_" + name + ".asset";
        }

        private static string GetSeasonName(Season season)
        {
            if (!Enum.IsDefined(typeof(Season), season))
            {
                throw new ArgumentOutOfRangeException(nameof(season), season, "모르는 계절이다");
            }

            return season.ToString();
        }

        private static string GetWeatherName(Weather weather)
        {
            if (!Enum.IsDefined(typeof(Weather), weather))
            {
                throw new ArgumentOutOfRangeException(nameof(weather), weather, "모르는 날씨다");
            }

            return weather.ToString();
        }

        // 봄의 그림은 PlaceholderArt 의 것 그대로다 (기존 타일의 픽셀이 바뀌지 않는다).
        private static Color32[] PaintSeasonGrass(Season season)
        {
            switch (season)
            {
                case Season.Spring:
                    return PlaceholderArt.PaintSpringGrass();
                case Season.Summer:
                    return PlaceholderArt.PaintGrass(new Color32(86, 170, 96, 255), new Color32(66, 148, 84, 255));
                case Season.Autumn:
                    return PlaceholderArt.PaintGrass(new Color32(216, 170, 96, 255), new Color32(196, 140, 76, 255));
                case Season.Winter:
                    return PlaceholderArt.PaintGrass(new Color32(238, 242, 246, 255), new Color32(214, 224, 234, 255));
                default:
                    throw new ArgumentOutOfRangeException(nameof(season), season, "모르는 계절이다");
            }
        }

        private static Color32[] PaintSeasonTree(Season season)
        {
            switch (season)
            {
                case Season.Spring:
                    return PlaceholderArt.PaintSpringTree();
                case Season.Summer:
                    return PlaceholderArt.PaintTree(new Color32(40, 112, 66, 255), new Color32(70, 146, 86, 255));
                case Season.Autumn:
                    return PlaceholderArt.PaintTree(new Color32(206, 112, 52, 255), new Color32(236, 160, 72, 255));
                case Season.Winter:
                    return PlaceholderArt.PaintTree(new Color32(226, 234, 242, 255), new Color32(250, 252, 255, 255));
                default:
                    throw new ArgumentOutOfRangeException(nameof(season), season, "모르는 계절이다");
            }
        }

        private static Color32[] PaintWeatherIcon(Weather weather)
        {
            switch (weather)
            {
                case Weather.Clear:
                    return PaintClearIcon();
                case Weather.Rain:
                    return PaintRainIcon();
                case Weather.Snow:
                    return PaintSnowIcon();
                default:
                    throw new ArgumentOutOfRangeException(nameof(weather), weather, "모르는 날씨다");
            }
        }

        // 해: 가운데의 원과 위·아래·왼쪽·오른쪽의 빛살 두 점씩.
        private static Color32[] PaintClearIcon()
        {
            var sun = new Color32(250, 214, 70, 255);
            Color32[] pixels = PlaceholderFarming.NewClearCanvas();
            PlaceholderFarming.FillCircle(pixels, 7.5f, 7.5f, 4f, sun);
            PlaceholderArt.SetPixel(pixels, 7, 13, sun);
            PlaceholderArt.SetPixel(pixels, 8, 13, sun);
            PlaceholderArt.SetPixel(pixels, 7, 2, sun);
            PlaceholderArt.SetPixel(pixels, 8, 2, sun);
            PlaceholderArt.SetPixel(pixels, 2, 7, sun);
            PlaceholderArt.SetPixel(pixels, 2, 8, sun);
            PlaceholderArt.SetPixel(pixels, 13, 7, sun);
            PlaceholderArt.SetPixel(pixels, 13, 8, sun);
            return pixels;
        }

        // 구름 아래로 두 픽셀짜리 빗방울 다섯.
        private static Color32[] PaintRainIcon()
        {
            var drop = new Color32(110, 170, 235, 255);
            Color32[] pixels = PaintCloud();
            PlaceholderArt.SetPixel(pixels, 4, 5, drop);
            PlaceholderArt.SetPixel(pixels, 4, 4, drop);
            PlaceholderArt.SetPixel(pixels, 8, 5, drop);
            PlaceholderArt.SetPixel(pixels, 8, 4, drop);
            PlaceholderArt.SetPixel(pixels, 12, 5, drop);
            PlaceholderArt.SetPixel(pixels, 12, 4, drop);
            PlaceholderArt.SetPixel(pixels, 6, 2, drop);
            PlaceholderArt.SetPixel(pixels, 6, 1, drop);
            PlaceholderArt.SetPixel(pixels, 10, 2, drop);
            PlaceholderArt.SetPixel(pixels, 10, 1, drop);
            return pixels;
        }

        // 같은 구름 아래로 한 픽셀짜리 눈송이 다섯.
        private static Color32[] PaintSnowIcon()
        {
            var flake = new Color32(255, 255, 255, 255);
            Color32[] pixels = PaintCloud();
            PlaceholderArt.SetPixel(pixels, 4, 5, flake);
            PlaceholderArt.SetPixel(pixels, 8, 4, flake);
            PlaceholderArt.SetPixel(pixels, 12, 5, flake);
            PlaceholderArt.SetPixel(pixels, 6, 2, flake);
            PlaceholderArt.SetPixel(pixels, 10, 1, flake);
            return pixels;
        }

        // 그림의 위쪽 절반을 차지하는 구름: 원 둘과 그 아래의 띠.
        private static Color32[] PaintCloud()
        {
            var cloud = new Color32(214, 222, 234, 255);
            Color32[] pixels = PlaceholderFarming.NewClearCanvas();
            PlaceholderFarming.FillCircle(pixels, 5.5f, 10.5f, 3f, cloud);
            PlaceholderFarming.FillCircle(pixels, 9.5f, 11f, 3.5f, cloud);
            for (int y = 8; y <= 10; y++)
            {
                for (int x = 3; x <= 12; x++)
                {
                    PlaceholderArt.SetPixel(pixels, x, y, cloud);
                }
            }

            return pixels;
        }

        // 떨어지는 무늬. 투명한 바탕에 점을 고르게 흩고, 가장자리를 넘는 점은 반대쪽으로 이어져 이어 붙여도 틈이 없다.
        // 64 × 64 라 PlaceholderArt.SetPixel(16 × 16 에서 자른다)을 쓰지 않는다.
        private static Color32[] PaintOverlay(Weather weather)
        {
            var pixels = new Color32[OverlaySize * OverlaySize];
            if (weather == Weather.Rain)
            {
                // 빗줄기 열둘. 위로 여섯 픽셀이고 세 픽셀마다 오른쪽으로 한 칸 기운다.
                var streak = new Color32(190, 215, 245, 170);
                for (int i = 0; i < 12; i++)
                {
                    int x0 = (i * 23 + 7) % OverlaySize;
                    int y0 = (i * 37 + 11) % OverlaySize;
                    for (int k = 0; k < 6; k++)
                    {
                        SetOverlayPixel(pixels, x0 + k / 3, y0 + k, streak);
                    }
                }

                return pixels;
            }

            if (weather == Weather.Snow)
            {
                // 눈송이 열넷. 2 × 2 픽셀이다.
                var flake = new Color32(255, 255, 255, 220);
                for (int i = 0; i < 14; i++)
                {
                    int x0 = (i * 29 + 5) % OverlaySize;
                    int y0 = (i * 17 + 3) % OverlaySize;
                    SetOverlayPixel(pixels, x0, y0, flake);
                    SetOverlayPixel(pixels, x0 + 1, y0, flake);
                    SetOverlayPixel(pixels, x0, y0 + 1, flake);
                    SetOverlayPixel(pixels, x0 + 1, y0 + 1, flake);
                }

                return pixels;
            }

            throw new ArgumentOutOfRangeException(nameof(weather), weather, "떨어지는 무늬는 비와 눈에만 있다");
        }

        private static void SetOverlayPixel(Color32[] pixels, int x, int y, Color32 color)
        {
            pixels[(y % OverlaySize) * OverlaySize + (x % OverlaySize)] = color;
        }

        // 계절의 풀 넷과 나무 넷, 날씨의 그림 셋, 무늬 둘이 서로 달라야 한다 (같으면 계절이나 날씨가 바뀌어도 화면이 그대로다).
        private static void ValidateArt()
        {
            var paintings = new List<Color32[]>();
            var names = new List<string>();
            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                var season = (Season)i;
                paintings.Add(PaintSeasonGrass(season));
                names.Add(GrassName + " " + season);
                paintings.Add(PaintSeasonTree(season));
                names.Add(TreeName + " " + season);
            }

            paintings.Add(PaintWeatherIcon(Weather.Clear));
            names.Add("Icon " + Weather.Clear);
            paintings.Add(PaintWeatherIcon(Weather.Rain));
            names.Add("Icon " + Weather.Rain);
            paintings.Add(PaintWeatherIcon(Weather.Snow));
            names.Add("Icon " + Weather.Snow);
            paintings.Add(PaintOverlay(Weather.Rain));
            names.Add("Overlay " + Weather.Rain);
            paintings.Add(PaintOverlay(Weather.Snow));
            names.Add("Overlay " + Weather.Snow);

            for (int i = 0; i < paintings.Count; i++)
            {
                for (int j = i + 1; j < paintings.Count; j++)
                {
                    if (PlaceholderFarming.AreSamePixels(paintings[i], paintings[j]))
                    {
                        throw new InvalidOperationException(
                            "계절과 날씨의 그림 두 장이 픽셀까지 같다: " + names[i] + ", " + names[j]);
                    }
                }
            }
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
