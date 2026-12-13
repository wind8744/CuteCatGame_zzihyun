using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>"fur" 섹션의 형식과 복원 검증. 에셋 없이 후보를 델리게이트로 준다.</summary>
    public sealed class PlayerFurSaveCodecTests
    {
        private const string GoldenV1 = "{\"_furId\":\"Tuxedo\"}";
        private const string DefaultFur = "CheeseTabby";

        [Test]
        public void Capture_ToJson_MatchesGoldenV1()
        {
            Assert.AreEqual(GoldenV1, JsonUtility.ToJson(PlayerFurSaveCodec.Capture("Tuxedo")));
        }

        [Test]
        public void Restore_GoldenV1_ReadsKnownFur()
        {
            var data = JsonUtility.FromJson<PlayerFurSaveData>(GoldenV1);

            string furId = PlayerFurSaveCodec.Restore(data, IsKnown, DefaultFur, out bool adjusted);

            Assert.AreEqual("Tuxedo", furId);
            Assert.IsFalse(adjusted);
        }

        [Test]
        public void Restore_UnknownFur_FallsBackToDefaultAndReportsAdjusted()
        {
            var data = JsonUtility.FromJson<PlayerFurSaveData>("{\"_furId\":\"Cream\"}");

            string furId = PlayerFurSaveCodec.Restore(data, IsKnown, DefaultFur, out bool adjusted);

            Assert.AreEqual(DefaultFur, furId);
            Assert.IsTrue(adjusted);
        }

        [TestCase("{}")]
        [TestCase("{\"_furId\":\"\"}")]
        public void Restore_MissingFurId_Throws(string json)
        {
            var data = JsonUtility.FromJson<PlayerFurSaveData>(json);

            Assert.Throws<InvalidDataException>(() => PlayerFurSaveCodec.Restore(data, IsKnown, DefaultFur, out _));
        }

        [Test]
        public void Restore_NullData_Throws()
        {
            Assert.Throws<InvalidDataException>(() => PlayerFurSaveCodec.Restore(null, IsKnown, DefaultFur, out _));
        }

        [Test]
        public void SaveData_Fields_ArePrivateSerializedStrings()
        {
            System.Reflection.FieldInfo[] fields = typeof(PlayerFurSaveData).GetFields(
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            Assert.AreEqual(1, fields.Length);
            Assert.IsTrue(fields[0].IsPrivate);
            Assert.IsTrue(fields[0].IsDefined(typeof(SerializeField), false));
            Assert.AreEqual(typeof(string), fields[0].FieldType);
        }

        private static bool IsKnown(string furId)
        {
            return furId == DefaultFur || furId == "Tuxedo" || furId == "GreyTabby";
        }
    }
}
