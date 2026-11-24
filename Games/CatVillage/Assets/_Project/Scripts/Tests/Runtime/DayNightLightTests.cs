using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Utils;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    public sealed class DayNightLightTests : SceneTestBase
    {
        private const float ColorTolerance = 0.002f;
        private const int Noon = 720;
        private const int LateNight = 1380;
        private const string FarmRegionId = "Farm";
        private const string HomeRegionId = "Home";
        private const string FromVillageSpawnId = "FromVillage";
        private const string FromFarmSpawnId = "FromFarm";
        private const string FromHomeSpawnId = "FromHome";

        [UnityTest]
        public IEnumerator Outdoor_LightAndBackground_FollowSettings()
        {
            yield return LoadGameFrozen();
            DaySettings settings = PlayModeTestHelpers.FindLoadedAsset<DaySettings>();
            Light2D light = PlayModeTestHelpers.FindGlobalLight();
            Camera camera = Camera.main;
            var comparer = new ColorEqualityComparer(ColorTolerance);

            foreach (int minute in new[] { Noon, LateNight })
            {
                Cycle.SetTime(1, minute);
                Color expectedLight = settings.EvaluateOutdoorLight(minute);
                Assert.That(light.color, Is.EqualTo(expectedLight).Using(comparer), "조명 색 " + minute);
                Assert.AreEqual(1f, light.intensity, "세기 " + minute);

                // 배경색은 선형 공간에서 조명과 같은 배수로 어두워져야 한다.
                Color expectedLinear = settings.OutdoorBackground.linear * light.color * light.intensity;
                expectedLinear.a = 1f;
                Assert.That(camera.backgroundColor.linear, Is.EqualTo(expectedLinear).Using(comparer), "배경색 " + minute);
            }

            Assert.Less(
                settings.EvaluateOutdoorLight(LateNight).grayscale, settings.EvaluateOutdoorLight(Noon).grayscale,
                "밤의 조명이 낮보다 어두워야 한다");
        }

        [UnityTest]
        public IEnumerator Indoor_IgnoresTimeOfDay()
        {
            yield return LoadGameFrozen();
            DaySettings settings = PlayModeTestHelpers.FindLoadedAsset<DaySettings>();
            Light2D light = PlayModeTestHelpers.FindGlobalLight();
            Camera camera = Camera.main;
            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId));

            foreach (int minute in new[] { Noon, LateNight })
            {
                Cycle.SetTime(1, minute);
                AssertIndoorLighting(settings, light, camera, "실내 " + minute);
            }
        }

        [UnityTest]
        public IEnumerator LeavingHome_RestoresOutdoorLightForCurrentTime()
        {
            yield return LoadGameFrozen();
            DaySettings settings = PlayModeTestHelpers.FindLoadedAsset<DaySettings>();
            Light2D light = PlayModeTestHelpers.FindGlobalLight();
            Camera camera = Camera.main;
            var comparer = new ColorEqualityComparer(ColorTolerance);

            Cycle.SetTime(1, LateNight);
            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId));
            AssertIndoorLighting(settings, light, camera, "집 안");

            // 실내에 있는 동안에도 시각은 기억되고, 밖으로 나오면 그 시각의 색으로 돌아온다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId));
            Assert.That(
                light.color, Is.EqualTo(settings.EvaluateOutdoorLight(LateNight)).Using(comparer),
                "집에서 나온 뒤의 조명 색");
        }

        [UnityTest]
        public IEnumerator Scene_AlwaysHasOneGlobalLight()
        {
            yield return LoadGameFrozen();

            // FindGlobalLight 는 켜진 Global Light 2D 가 정확히 하나가 아니면 실패한다.
            PlayModeTestHelpers.FindGlobalLight();

            // 이전 지역은 프레임 끝에 파괴된다. 한 프레임을 넘긴 뒤에 센다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId));
            yield return null;
            PlayModeTestHelpers.FindGlobalLight();

            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId));
            yield return null;
            PlayModeTestHelpers.FindGlobalLight();
        }

        // 실내는 시간과 무관한 고정 조명이고, 배경색은 선형 공간에서 그 조명만큼 어두워진다.
        private static void AssertIndoorLighting(DaySettings settings, Light2D light, Camera camera, string label)
        {
            var comparer = new ColorEqualityComparer(ColorTolerance);
            Assert.That(light.color, Is.EqualTo(settings.IndoorLight).Using(comparer), "조명 색 " + label);

            Color expectedLinear = settings.IndoorBackground.linear * settings.IndoorLight;
            expectedLinear.a = 1f;
            Assert.That(camera.backgroundColor.linear, Is.EqualTo(expectedLinear).Using(comparer), "배경색 " + label);
        }
    }
}
