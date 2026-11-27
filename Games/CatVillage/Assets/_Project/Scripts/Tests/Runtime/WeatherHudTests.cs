using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// HUD 의 날씨 그림, 비·눈 오는 날 바깥에서 떨어지는 무늬, 날씨의 조명을 Game 씬에서 확인한다: 그림은 날짜를 따르고,
    /// 무늬는 바깥에서만 보이고 시간으로 밀리고, 조명은 비·눈 오는 날의 바깥에서만 어두워진다. 표시가 없는 테스트는 [정지] 다.
    /// </summary>
    public sealed class WeatherHudTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string HomeRegionId = "Home";
        private const string FromFarmSpawnId = "FromFarm";
        private const string FromHomeSpawnId = "FromHome";

        // 날씨 판과 무늬 아래의 이름.
        private const string IconName = "Icon";
        private const string PatternName = "Pattern";

        // 그림과 무늬 에셋의 이름. 빌더가 만든 파일의 이름과 같다.
        private const string ClearIconName = "SPR_Icon_WeatherClear";
        private const string RainIconName = "SPR_Icon_WeatherRain";
        private const string SnowIconName = "SPR_Icon_WeatherSnow";
        private const string RainOverlayName = "SPR_Weather_Rain";
        private const string SnowOverlayName = "SPR_Weather_Snow";

        private const int MidMorningMinute = 600;
        private const int Noon = 720;

        // 바깥 조명이 흰색이 아닌 밤의 시각 (22:00). 하루의 끝(24:00)보다 앞이라 강제 취침이 끼지 않는다.
        private const int LateEvening = 1320;

        // 첫 비(날 12)의 앞뒤.
        private const int DayBeforeFirstRain = 11;
        private const int DayAfterFirstRain = 13;

        // 무늬를 밀어 보는 게임 시간 (초): 한 프레임쯤, 반복 한 번에 못 미치게, 반복을 한 번 넘게.
        private const float FrameSeconds = 0.016f;
        private const float QuarterSecond = 0.25f;
        private const float OneSecond = 1f;

        // 무늬의 위치는 0 이상 1 미만에서 돈다.
        private const float UvWrap = 1f;

        private const float SizeTolerance = 0.001f;
        private const float OffsetTolerance = 0.0001f;
        private const float ColorTolerance = 0.0001f;

        // "서 있다"를 볼 때 기다리는 실제 시간 (초).
        private const float StandsStillSeconds = 0.3f;

        // Village 의 스폰 Start 와 Home 의 침대 옆. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _start = new Vector2Int(5, 3);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);

        [UnityTest]
        public IEnumerator NewGame_ClearDay_ShowsClearIconAndNoOverlay()
        {
            yield return LoadGameFrozen();

            Assert.AreEqual(Weather.Clear, WeatherDisplay.ShownWeather);
            Assert.AreEqual(ClearIconName, ShownIconName());
            Assert.IsFalse(WeatherDisplay.IsOverlayVisible, "맑은 날에 무늬가 보인다");
        }

        [UnityTest]
        public IEnumerator SetTime_RainyDayOutdoors_ShowsRainIconAndOverlay()
        {
            yield return LoadGameFrozen();
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            AssertWeather(DayAfterFirstRain, Weather.Clear);

            Cycle.SetTime(PlayModeTestHelpers.FirstRainyDay, MidMorningMinute);

            Assert.AreEqual(Weather.Rain, WeatherDisplay.ShownWeather);
            Assert.AreEqual(RainIconName, ShownIconName());
            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "비 오는 날의 바깥에 무늬가 보이지 않는다");
            Assert.AreEqual(RainOverlayName, ShownPatternName());

            // 무늬는 늘어나지 않고 이어 붙어 화면을 덮는다: 반복 수가 사각형의 크기를 무늬 한 번의 크기로 나눈 값이다.
            SettleWeatherOverlay();
            Rect patternRect = FindPattern().rectTransform.rect;
            Rect uv = WeatherDisplay.OverlayUvRect;
            Assert.AreEqual(patternRect.width / Seasons.OverlayTileUnits, uv.width, SizeTolerance, "가로 반복 수");
            Assert.AreEqual(patternRect.height / Seasons.OverlayTileUnits, uv.height, SizeTolerance, "세로 반복 수");
            Assert.Greater(uv.width, UvWrap, "무늬가 가로로 이어 붙지 않는다");
            Assert.Greater(uv.height, UvWrap, "무늬가 세로로 이어 붙지 않는다");

            Cycle.SetTime(DayAfterFirstRain, MidMorningMinute);

            Assert.AreEqual(Weather.Clear, WeatherDisplay.ShownWeather);
            Assert.AreEqual(ClearIconName, ShownIconName(), "비가 그쳤는데 그림이 맑음으로 돌아오지 않았다");
            Assert.IsFalse(WeatherDisplay.IsOverlayVisible, "비가 그쳤는데 무늬가 남았다");
        }

        [UnityTest]
        public IEnumerator SetTime_SnowyDayOutdoors_ShowsSnowIconAndOverlay()
        {
            yield return LoadGameFrozen();
            AssertWeather(PlayModeTestHelpers.FirstSnowyDay, Weather.Snow);

            Cycle.SetTime(PlayModeTestHelpers.FirstSnowyDay, MidMorningMinute);

            Assert.AreEqual(Weather.Snow, WeatherDisplay.ShownWeather);
            Assert.AreEqual(SnowIconName, ShownIconName());
            Assert.AreEqual(SnowOverlayName, ShownPatternName());
            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "눈 오는 날의 바깥에 무늬가 보이지 않는다");

            // 눈은 눈의 속도로 떨어진다. 기대는 에셋의 속도로 계산한다.
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            Vector2 scroll = Seasons.GetOverlayScroll(Weather.Snow);
            Assert.AreNotEqual(Seasons.GetOverlayScroll(Weather.Rain), scroll, "전제: 눈의 속도가 비의 속도와 다르다");
            SettleWeatherOverlay();
            Rect before = WeatherDisplay.OverlayUvRect;

            WeatherDisplay.Advance(QuarterSecond);

            Rect after = WeatherDisplay.OverlayUvRect;
            Assert.AreEqual(Mathf.Repeat(before.y + scroll.y * QuarterSecond, UvWrap), after.y, OffsetTolerance, "눈의 세로 위치");
            Assert.AreEqual(Mathf.Repeat(before.x + scroll.x * QuarterSecond, UvWrap), after.x, OffsetTolerance, "눈의 가로 위치");
            Assert.AreNotEqual(before.y, after.y, "눈의 무늬가 아래로 밀리지 않았다");

            // 눈을 본 뒤의 비 오는 날에는 비의 무늬와 그림이다.
            Cycle.SetTime(PlayModeTestHelpers.FirstRainyDay, MidMorningMinute);

            Assert.AreEqual(Weather.Rain, WeatherDisplay.ShownWeather);
            Assert.AreEqual(RainOverlayName, ShownPatternName(), "눈에서 비로 바뀌었는데 무늬가 비의 것이 아니다");
            Assert.AreEqual(RainIconName, ShownIconName(), "눈에서 비로 바뀌었는데 그림이 비의 것이 아니다");
            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "비 오는 날의 바깥에 무늬가 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator EnterHome_OnRainyDay_HidesOverlayButKeepsIcon()
        {
            yield return LoadRainyVillage();
            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "전제: 바깥에서 무늬가 보인다");

            // 지역을 바꾼 뒤 한 프레임을 넘겨 이전 지역이 파괴되게 한다.
            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId), "Home 으로 옮기지 못했다");
            yield return null;

            Assert.IsFalse(WeatherDisplay.IsOverlayVisible, "집 안에 무늬가 남았다");
            Assert.AreEqual(Weather.Rain, WeatherDisplay.ShownWeather, "집 안에서 날씨의 그림이 바뀌었다");

            Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId), "Farm 으로 옮기지 못했다");
            yield return null;

            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "밖으로 나왔는데 무늬가 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator Relaunch_OnRainyDay_ShowsOverlayOnlyOutdoors()
        {
            yield return LoadGameOnDay(
                true, PlayModeTestHelpers.FirstRainyDay, MidMorningMinute, HomeRegionId, _bedSide, null, null, null);
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);

            Assert.AreEqual(Weather.Rain, WeatherDisplay.ShownWeather);
            Assert.IsFalse(WeatherDisplay.IsOverlayVisible, "집 안에서 이어 했는데 무늬가 보인다");

            WriteDaySave(
                PlayModeTestHelpers.FirstRainyDay, MidMorningMinute, VillageRegionId, _start, null, null, null);
            yield return Relaunch(SceneNames.Game);

            // 불러온 직후다 (첫 지역과 첫 시계가 이미 왔다).
            Assert.AreEqual(Weather.Rain, WeatherDisplay.ShownWeather);
            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "바깥에서 이어 했는데 무늬가 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator Advance_WhileRaining_ScrollsPatternDown()
        {
            yield return LoadRainyVillage();
            SettleWeatherOverlay();
            Rect before = WeatherDisplay.OverlayUvRect;
            Vector2 scroll = Seasons.GetOverlayScroll(Weather.Rain);

            WeatherDisplay.Advance(QuarterSecond);

            // 기대는 에셋의 속도로 계산한다. uv 의 y 가 커지면 그림이 아래로 간다.
            Rect after = WeatherDisplay.OverlayUvRect;
            Assert.AreEqual(Mathf.Repeat(before.y + scroll.y * QuarterSecond, UvWrap), after.y, OffsetTolerance, "세로 위치");
            Assert.AreEqual(Mathf.Repeat(before.x + scroll.x * QuarterSecond, UvWrap), after.x, OffsetTolerance, "가로 위치");
            Assert.AreEqual(before.width, after.width, SizeTolerance, "가로 반복 수가 바뀌었다");
            Assert.AreEqual(before.height, after.height, SizeTolerance, "세로 반복 수가 바뀌었다");
            Assert.AreNotEqual(before.y, after.y, "무늬가 아래로 밀리지 않았다");

            WeatherDisplay.Advance(OneSecond);

            // 위치는 반복 한 번 안에서 돈다 (오래 켜 둬도 값이 커지지 않는다).
            Rect wrapped = WeatherDisplay.OverlayUvRect;
            Assert.GreaterOrEqual(wrapped.x, 0f);
            Assert.Less(wrapped.x, UvWrap);
            Assert.GreaterOrEqual(wrapped.y, 0f);
            Assert.Less(wrapped.y, UvWrap);
        }

        [UnityTest]
        public IEnumerator Advance_ClearDayOrNoTime_ChangesNothing()
        {
            yield return LoadGameFrozen();
            Rect clearBefore = WeatherDisplay.OverlayUvRect;

            WeatherDisplay.Advance(OneSecond);

            Assert.AreEqual(clearBefore, WeatherDisplay.OverlayUvRect, "맑은 날에 무늬가 밀렸다");
            Assert.IsFalse(WeatherDisplay.IsOverlayVisible, "맑은 날에 무늬가 켜졌다");

            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            Cycle.SetTime(PlayModeTestHelpers.FirstRainyDay, MidMorningMinute);
            SettleWeatherOverlay();
            Rect before = WeatherDisplay.OverlayUvRect;

            WeatherDisplay.Advance(0f);
            Assert.AreEqual(before, WeatherDisplay.OverlayUvRect, "0 초에 무늬가 밀렸다");

            WeatherDisplay.Advance(-OneSecond);
            Assert.AreEqual(before, WeatherDisplay.OverlayUvRect, "음수의 시간에 무늬가 밀렸다");

            WeatherDisplay.Advance(float.NaN);
            Rect after = WeatherDisplay.OverlayUvRect;
            Assert.IsFalse(float.IsNaN(after.x) || float.IsNaN(after.y), "NaN 이 위치에 들어갔다");
            Assert.AreEqual(before, after, "NaN 에 무늬가 밀렸다");
        }

        // [배속 1]
        [UnityTest]
        public IEnumerator Overlay_WhileTimeRuns_ScrollsByItself()
        {
            yield return LoadGame();
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            Cycle.SetTime(PlayModeTestHelpers.FirstRainyDay, MidMorningMinute);
            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "전제: 무늬가 보인다");
            float startY = WeatherDisplay.OverlayUvRect.y;

            yield return PlayModeTestHelpers.WaitUntil(
                () => WeatherDisplay.OverlayUvRect.y != startY, "게임 시간이 흘러 무늬가 밀림");

            // 정지에서는 선다. 무늬는 게임 시간(Time.deltaTime)으로 민다.
            Time.timeScale = 0f;
            yield return null;
            float frozenX = WeatherDisplay.OverlayUvRect.x;
            float frozenY = WeatherDisplay.OverlayUvRect.y;

            yield return PlayModeTestHelpers.WaitForRealSeconds(StandsStillSeconds);

            Assert.AreEqual(frozenX, WeatherDisplay.OverlayUvRect.x, "정지인데 무늬가 가로로 밀렸다");
            Assert.AreEqual(frozenY, WeatherDisplay.OverlayUvRect.y, "정지인데 무늬가 세로로 밀렸다");
        }

        [UnityTest]
        public IEnumerator Sleep_IntoRainyDay_ShowsRainIconAtHome()
        {
            yield return LoadGameOnDay(true, DayBeforeFirstRain, MidMorningMinute, VillageRegionId, _start, null, null, null);
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            Assert.AreEqual(Weather.Clear, WeatherDisplay.ShownWeather, "전제: 자기 전날은 맑다");

            yield return SleepToSummary();
            yield return DismissSummary();

            // 강제 취침 뒤에는 집에서 깬다.
            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id, "전제: 집에서 깼다");
            Assert.AreEqual(Weather.Rain, WeatherDisplay.ShownWeather);
            Assert.AreEqual(RainIconName, ShownIconName());
            Assert.IsFalse(WeatherDisplay.IsOverlayVisible, "집 안에 무늬가 보인다");

            Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId), "Farm 으로 옮기지 못했다");
            yield return null;

            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "밖으로 나왔는데 무늬가 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator RainyDay_OutdoorLight_IsDimmedByRainLight()
        {
            yield return LoadGameFrozen();
            AssertWeather(DayAfterFirstRain, Weather.Clear);
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            DaySettings settings = PlayModeTestHelpers.FindLoadedAsset<DaySettings>();
            Light2D light = PlayModeTestHelpers.FindGlobalLight();
            Camera camera = Camera.main;
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "전제: 바깥이다");

            // 맑은 날의 조명은 날씨가 생기기 전과 비트까지 같다 (곱하지 않는다).
            Cycle.SetTime(DayAfterFirstRain, Noon);
            Color clearLight = settings.EvaluateOutdoorLight(Noon);
            Assert.AreEqual(clearLight, light.color, "맑은 날의 조명이 설정의 값과 다르다");
            Color clearBackground = camera.backgroundColor;

            Cycle.SetTime(PlayModeTestHelpers.FirstRainyDay, Noon);

            AssertLight(clearLight * Seasons.GetWeatherLight(Weather.Rain), light.color, "비 오는 날");
            Color rainBackground = camera.backgroundColor;
            Assert.Less(rainBackground.r, clearBackground.r, "배경의 붉은 기가 어두워지지 않았다");
            Assert.Less(rainBackground.g, clearBackground.g, "배경의 초록 기가 어두워지지 않았다");
            Assert.Less(rainBackground.b, clearBackground.b, "배경의 푸른 기가 어두워지지 않았다");

            // 밤에도 낮밤의 색에 날씨의 색을 곱한다 (바꿔 넣지 않는다). 정오는 조명이 흰색이라 둘을 가르지 못한다.
            Color nightLight = settings.EvaluateOutdoorLight(LateEvening);
            AssertNotWhite(nightLight);

            Cycle.SetTime(PlayModeTestHelpers.FirstRainyDay, LateEvening);

            AssertLight(nightLight * Seasons.GetWeatherLight(Weather.Rain), light.color, "비 오는 날의 밤");
        }

        [UnityTest]
        public IEnumerator RainyDay_IndoorLight_IsNotDimmed()
        {
            yield return LoadGameFrozen();
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            DaySettings settings = PlayModeTestHelpers.FindLoadedAsset<DaySettings>();
            Light2D light = PlayModeTestHelpers.FindGlobalLight();
            Cycle.SetTime(PlayModeTestHelpers.FirstRainyDay, Noon);

            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId), "Home 으로 옮기지 못했다");
            yield return null;

            Assert.AreEqual(settings.IndoorLight, light.color, "비 오는 날의 실내 조명이 설정의 값과 다르다");
        }

        [UnityTest]
        public IEnumerator SnowyDay_OutdoorLight_IsDimmedLessThanRain()
        {
            yield return LoadGameFrozen();
            AssertWeather(PlayModeTestHelpers.FirstSnowyDay, Weather.Snow);
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            DaySettings settings = PlayModeTestHelpers.FindLoadedAsset<DaySettings>();
            Light2D light = PlayModeTestHelpers.FindGlobalLight();
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "전제: 바깥이다");

            Cycle.SetTime(PlayModeTestHelpers.FirstSnowyDay, Noon);

            AssertLight(settings.EvaluateOutdoorLight(Noon) * Seasons.GetWeatherLight(Weather.Snow), light.color, "눈 오는 날");
            Color snowLight = light.color;

            Cycle.SetTime(PlayModeTestHelpers.FirstRainyDay, Noon);

            // 눈 오는 날은 비 오는 날보다 덜 어둡다.
            Color rainLight = light.color;
            Assert.GreaterOrEqual(snowLight.r, rainLight.r, "붉은 기");
            Assert.GreaterOrEqual(snowLight.g, rainLight.g, "초록 기");
            Assert.GreaterOrEqual(snowLight.b, rainLight.b, "푸른 기");

            // 밤에도 낮밤의 색에 날씨의 색을 곱한다 (바꿔 넣지 않는다). 정오는 조명이 흰색이라 둘을 가르지 못한다.
            Color nightLight = settings.EvaluateOutdoorLight(LateEvening);
            AssertNotWhite(nightLight);

            Cycle.SetTime(PlayModeTestHelpers.FirstSnowyDay, LateEvening);

            AssertLight(nightLight * Seasons.GetWeatherLight(Weather.Snow), light.color, "눈 오는 날의 밤");
        }

        [UnityTest]
        public IEnumerator Advance_WhileRaining_DoesNotAllocate()
        {
            yield return LoadRainyVillage();
            SettleWeatherOverlay();

            // 처음 불릴 때 한 번만 생기는 할당을 빼려고, 같은 델리게이트를 한 번 미리 부른 뒤에 잰다.
            TestDelegate measured = () => WeatherDisplay.Advance(FrameSeconds);
            measured();
            float before = WeatherDisplay.OverlayUvRect.y;

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            // 재는 호출이 실제로 무늬를 밀었다 (Update 가 프레임마다 타는 경로다).
            Assert.AreNotEqual(before, WeatherDisplay.OverlayUvRect.y, "재는 호출이 무늬를 밀지 않았다");
        }

        // [정지] 로 새 게임을 불러와 비 오는 날 10:00 으로 옮긴다. 고양이는 Village (바깥) 에 있다.
        private IEnumerator LoadRainyVillage()
        {
            yield return LoadGameFrozen();
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            Cycle.SetTime(PlayModeTestHelpers.FirstRainyDay, MidMorningMinute);
            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "비 오는 날의 바깥에 무늬가 보이지 않는다");
        }

        // 날씨 판에 보이는 그림의 이름.
        private string ShownIconName()
        {
            Transform icon = WeatherDisplay.transform.Find(IconName);
            Assert.IsNotNull(icon, WeatherName + " 아래에 없다: " + IconName);
            Sprite sprite = icon.GetComponent<Image>().sprite;
            Assert.IsTrue(sprite != null, WeatherName + "/" + IconName + " 에 그림이 없다");
            return sprite.name;
        }

        // 무늬에 든 텍스처의 이름.
        private static string ShownPatternName()
        {
            Texture texture = FindPattern().texture;
            Assert.IsTrue(texture != null, PatternName + " 에 텍스처가 없다");
            return texture.name;
        }

        // UI_Hud/WeatherOverlay/Pattern 의 RawImage. 꺼져 있어도 찾는다.
        private static RawImage FindPattern()
        {
            GameObject hud = GameObject.Find(HudCanvasName);
            Assert.IsTrue(hud != null, "게임 씬에 캔버스가 없다: " + HudCanvasName);
            string path = WeatherOverlayName + "/" + PatternName;
            Transform pattern = hud.transform.Find(path);
            Assert.IsTrue(pattern != null, HudCanvasName + " 아래에 없다: " + path);
            Assert.IsTrue(pattern.TryGetComponent(out RawImage image), path + " 에 RawImage 가 없다");
            return image;
        }

        // 전제: 그 시각의 맑은 조명에 1 보다 작은 성분이 있다 (흰색이면 곱한 값과 바꿔 넣은 값이 같다).
        private static void AssertNotWhite(Color clearLight)
        {
            float darkest = Mathf.Min(clearLight.r, Mathf.Min(clearLight.g, clearLight.b));
            Assert.Less(darkest, 1f - ColorTolerance, "전제: 그 시각의 바깥 조명이 흰색이다");
        }

        // 조명의 세 성분을 견준다.
        private static void AssertLight(Color expected, Color actual, string step)
        {
            Assert.AreEqual(expected.r, actual.r, ColorTolerance, step + ": 조명의 붉은 기");
            Assert.AreEqual(expected.g, actual.g, ColorTolerance, step + ": 조명의 초록 기");
            Assert.AreEqual(expected.b, actual.b, ColorTolerance, step + ": 조명의 푸른 기");
        }
    }
}
