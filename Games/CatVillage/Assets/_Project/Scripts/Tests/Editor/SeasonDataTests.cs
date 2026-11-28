using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 작물의 계절, 가게가 파는 계절, 계절과 날씨의 수치가 답하는 규칙을 확인한다.
    /// 에셋을 읽지 않는다. 그 자리에서 만든 인스턴스에 값을 넣어 보고 끝나면 지운다.
    /// </summary>
    public sealed class SeasonDataTests
    {
        private const string GrowsInSeasonField = "_growsInSeason";
        private const string BuyPriceField = "_buyPrice";
        private const string CropField = "_crop";
        private const string DaysPerSeasonField = "_daysPerSeason";
        private const string WeatherSeedField = "_weatherSeed";
        private const string RainPercentField = "_rainPercent";
        private const string SnowPercentField = "_snowPercent";

        private const int DaysPerSeason = 28;
        private const int WeatherSeed = 289633;
        private const int SeedPrice = 10;
        private const int LastQuietDay = 200;

        // 네 해. 할당을 재는 호출이 이만큼의 날을 묻는다.
        private const int MeasuredDays = 448;

        [TestCase(Season.Spring, true)]
        [TestCase(Season.Summer, false)]
        [TestCase(Season.Autumn, true)]
        [TestCase(Season.Winter, false)]
        public void CanGrowIn_SerializedSeasons_ReturnsFlagOfSeason(Season season, bool expected)
        {
            CropDefinition crop = CreateSpringAutumnCrop();
            try
            {
                Assert.AreEqual(expected, crop.CanGrowIn(season));
            }
            finally
            {
                Object.DestroyImmediate(crop);
            }
        }

        [Test]
        public void CanGrowIn_NewCrop_GrowsInEverySeason()
        {
            CropDefinition crop = ScriptableObject.CreateInstance<CropDefinition>();
            try
            {
                Assert.IsTrue(crop.CanGrowIn(Season.Spring));
                Assert.IsTrue(crop.CanGrowIn(Season.Summer));
                Assert.IsTrue(crop.CanGrowIn(Season.Autumn));
                Assert.IsTrue(crop.CanGrowIn(Season.Winter));
            }
            finally
            {
                Object.DestroyImmediate(crop);
            }
        }

        [TestCase(Season.Winter)]
        [TestCase((Season)7)]
        public void CanGrowIn_ShortArrayOrUnknownSeason_ReturnsFalse(Season season)
        {
            CropDefinition crop = ScriptableObject.CreateInstance<CropDefinition>();
            try
            {
                SetBoolArray(crop, GrowsInSeasonField, true, true);

                Assert.IsTrue(crop.CanGrowIn(Season.Summer), "준비: 배열에 있는 자리는 그 값이다");
                Assert.IsFalse(crop.CanGrowIn(season));
            }
            finally
            {
                Object.DestroyImmediate(crop);
            }
        }

        [TestCase(Season.Spring, true)]
        [TestCase(Season.Summer, false)]
        public void IsSoldIn_SeedInAndOutOfSeason_FollowsItsCrop(Season season, bool expected)
        {
            CropDefinition crop = CreateSpringAutumnCrop();
            ItemDefinition seed = CreateItem(SeedPrice, crop);
            try
            {
                Assert.AreEqual(expected, seed.IsSoldIn(season));
            }
            finally
            {
                Object.DestroyImmediate(seed);
                Object.DestroyImmediate(crop);
            }
        }

        [Test]
        public void IsSoldIn_SeedWithoutBuyPrice_IsNeverSold()
        {
            CropDefinition crop = CreateSpringAutumnCrop();
            ItemDefinition seed = CreateItem(0, crop);
            try
            {
                Assert.IsTrue(crop.CanGrowIn(Season.Spring), "준비: 작물은 제철이다");
                Assert.IsFalse(seed.IsSoldIn(Season.Spring));
            }
            finally
            {
                Object.DestroyImmediate(seed);
                Object.DestroyImmediate(crop);
            }
        }

        [Test]
        public void IsSoldIn_BuyableItemWithoutCrop_IsSoldInEverySeason()
        {
            ItemDefinition item = CreateItem(SeedPrice, null);
            try
            {
                Assert.IsTrue(item.IsSoldIn(Season.Spring));
                Assert.IsTrue(item.IsSoldIn(Season.Summer));
                Assert.IsTrue(item.IsSoldIn(Season.Autumn));
                Assert.IsTrue(item.IsSoldIn(Season.Winter));
            }
            finally
            {
                Object.DestroyImmediate(item);
            }
        }

        [Test]
        public void SeasonSettings_NewInstance_IsAlwaysClearWithWhiteLight()
        {
            SeasonSettings settings = ScriptableObject.CreateInstance<SeasonSettings>();
            try
            {
                Assert.AreEqual(DaysPerSeason, settings.DaysPerSeason);
                for (int day = 2; day <= LastQuietDay; day++)
                {
                    Assert.AreEqual(Weather.Clear, settings.GetWeather(day), "날 " + day);
                }

                Assert.AreEqual(Color.white, settings.GetWeatherLight(Weather.Rain));
                Assert.AreEqual(Vector2.zero, settings.GetOverlayScroll(Weather.Clear));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void SeasonSettings_ShortPercentArrays_CountAsZero()
        {
            SeasonSettings settings = ScriptableObject.CreateInstance<SeasonSettings>();
            try
            {
                SetIntArray(settings, RainPercentField, GameCalendar.PercentScale);

                Assert.AreEqual(GameCalendar.PercentScale, settings.GetRainPercent(Season.Spring));
                Assert.AreEqual(0, settings.GetRainPercent(Season.Summer));
                Assert.AreEqual(Weather.Rain, settings.GetWeather(2));

                // 날 30 은 여름이다. 배열에 여름의 자리가 없으면 확률이 0 이다.
                Assert.AreEqual(Weather.Clear, settings.GetWeather(30));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void SeasonSettings_GetWeather_DoesNotAllocate()
        {
            SeasonSettings settings = ScriptableObject.CreateInstance<SeasonSettings>();
            try
            {
                SetInt(settings, DaysPerSeasonField, DaysPerSeason);
                SetInt(settings, WeatherSeedField, WeatherSeed);
                SetIntArray(settings, RainPercentField, 25, 20, 25, 0);
                SetIntArray(settings, SnowPercentField, 0, 0, 0, 30);

                int wetDays = 0;
                int checksum = 0;
                TestDelegate measured = () =>
                {
                    wetDays = 0;
                    for (int day = GameCalendar.FirstDay; day <= MeasuredDays; day++)
                    {
                        if (settings.GetWeather(day) != Weather.Clear)
                        {
                            wetDays++;
                        }

                        checksum += (int)settings.GetSeason(day);
                        checksum += settings.GetDayOfSeason(day);
                        checksum += settings.GetYear(day);
                    }
                };

                // 재는 델리게이트를 미리 한 번 부른다. 처음 불릴 때 한 번만 생기는 할당을 재는 구간 밖으로 뺀다.
                measured();
                Assert.Greater(wetDays, 0, "준비: 네 해 가운데 비나 눈이 오는 날이 있다");

                Assert.That(measured, Is.Not.AllocatingGCMemory());

                Assert.Greater(wetDays, 0, "재는 호출이 날씨를 묻지 않았다");
                Assert.Greater(checksum, 0);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        // 봄과 가을에만 심을 수 있는 작물.
        private static CropDefinition CreateSpringAutumnCrop()
        {
            CropDefinition crop = ScriptableObject.CreateInstance<CropDefinition>();
            SetBoolArray(crop, GrowsInSeasonField, true, false, true, false);
            return crop;
        }

        private static ItemDefinition CreateItem(int buyPrice, CropDefinition crop)
        {
            ItemDefinition item = ScriptableObject.CreateInstance<ItemDefinition>();
            var serialized = new SerializedObject(item);
            FindProperty(serialized, BuyPriceField).intValue = buyPrice;
            FindProperty(serialized, CropField).objectReferenceValue = crop;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }

        private static void SetInt(Object target, string fieldName, int value)
        {
            var serialized = new SerializedObject(target);
            FindProperty(serialized, fieldName).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetIntArray(Object target, string fieldName, params int[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, fieldName);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).intValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBoolArray(Object target, string fieldName, params bool[] values)
        {
            // 먼저 비우고 적용한다. 앞부분의 값이 같은 채로 길이만 줄이면 적용이 되지 않는다 (Unity 6.6 에서 실측).
            var serialized = new SerializedObject(target);
            SerializedProperty property = FindProperty(serialized, fieldName);
            property.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).boolValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty FindProperty(SerializedObject serialized, string fieldName)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            Assert.IsNotNull(property, "직렬화 필드를 찾지 못했다: " + fieldName);
            return property;
        }
    }
}
