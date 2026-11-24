using UnityEditor;
using UnityEngine;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>빌더가 만든 하루 설정 에셋의 값과 낮밤 조명 계산을 확인한다.</summary>
    public sealed class DaySettingsTests
    {
        private const string SettingsAssetPath = "Assets/_Project/Data/SO_DaySettings_Main.asset";
        private const int WakeMinute = 360;
        private const int BedtimeMinute = 1440;
        private const float SecondsPerGameMinute = 0.5f;
        private const int ClockStepMinutes = 10;
        private const float SecondsTolerance = 0.0001f;
        private const int NoonMinute = 720;
        private const int LateNightMinute = 1380;
        private const int MinuteBeforeWake = 0;
        private const int MinuteAfterBedtime = 5000;

        // 기획 결정 1 의 가정(06:00 에 일어나 24:00 에 잠들고, 게임 1분은 0.5초, 시계는 10분 단위)을 고정한다.
        // 사용자가 하루 길이를 바꾸면 기획서(Docs/CatVillage.md)와 이 테스트를 함께 고친다.
        [Test]
        public void Asset_MatchesProductDecisions()
        {
            DaySettings settings = LoadSettings();

            Assert.AreEqual(WakeMinute, settings.WakeMinute);
            Assert.AreEqual(BedtimeMinute, settings.BedtimeMinute);
            Assert.AreEqual(SecondsPerGameMinute, settings.SecondsPerGameMinute, SecondsTolerance);
            Assert.AreEqual(ClockStepMinutes, settings.ClockStepMinutes);
        }

        [Test]
        public void EvaluateOutdoorLight_NoonIsBrighterThanLateNight()
        {
            DaySettings settings = LoadSettings();

            // 색의 숫자는 화면을 보고 고치는 값이라 고정하지 않는다. 낮이 밤보다 밝다는 것만 본다.
            float noon = settings.EvaluateOutdoorLight(NoonMinute).grayscale;
            float lateNight = settings.EvaluateOutdoorLight(LateNightMinute).grayscale;

            Assert.Greater(noon, lateNight);
        }

        [Test]
        public void EvaluateOutdoorLight_OutsideRange_UsesEndColours()
        {
            DaySettings settings = LoadSettings();

            Color wake = settings.EvaluateOutdoorLight(WakeMinute);
            Color bedtime = settings.EvaluateOutdoorLight(BedtimeMinute);

            Assert.AreEqual(wake, settings.EvaluateOutdoorLight(MinuteBeforeWake));
            Assert.AreEqual(bedtime, settings.EvaluateOutdoorLight(MinuteAfterBedtime));
        }

        private static DaySettings LoadSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<DaySettings>(SettingsAssetPath);
            Assert.IsNotNull(settings, "에셋이 없다: " + SettingsAssetPath);
            return settings;
        }
    }
}
