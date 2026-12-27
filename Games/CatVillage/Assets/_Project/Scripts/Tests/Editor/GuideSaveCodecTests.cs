using System.IO;
using System.Reflection;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>"guide" 섹션의 형식과 복원 검증 (M10f S3).</summary>
    public sealed class GuideSaveCodecTests
    {
        private const string GoldenV1 = "{\"_isOn\":true,\"_goalIds\":[\"harvest\",\"plant\"],\"_lineIds\":[\"bed\"]}";

        [Test]
        public void Capture_ToJson_MatchesGoldenV1()
        {
            var ledger = new GuideLedger();
            ledger.SetOn(true);
            ledger.MarkGoal("harvest");
            ledger.MarkGoal("plant");
            ledger.MarkGoal("harvest");
            ledger.MarkLine("bed");
            Assert.AreEqual(GoldenV1, JsonUtility.ToJson(GuideSaveCodec.Capture(ledger)));
        }

        [Test]
        public void Capture_NeverTurnedOn_IsNull()
        {
            var ledger = new GuideLedger();
            ledger.SetOn(false);
            Assert.IsNull(GuideSaveCodec.Capture(ledger));
        }

        [TestCase(GoldenV1)]
        [TestCase("{\"_isOn\":false,\"_goalIds\":[],\"_lineIds\":[]}")]
        [TestCase("{\"_isOn\":true,\"_goalIds\":[\"dance\",\"harvest\",\"sing\"],\"_lineIds\":[\"moon\"]}")]
        public void Restore_ThenCapture_KeepsEveryIdEvenUnknown(string json)
        {
            GuideLedger ledger = GuideSaveCodec.Restore(JsonUtility.FromJson<GuideSaveData>(json));
            Assert.IsTrue(ledger.HasStarted);
            Assert.AreEqual(json, JsonUtility.ToJson(GuideSaveCodec.Capture(ledger)));
        }

        [TestCase("{\"_isOn\":true,\"_goalIds\":[\"\"],\"_lineIds\":[]}")]
        [TestCase("{\"_isOn\":true,\"_goalIds\":[\"plant\",\"plant\"],\"_lineIds\":[]}")]
        [TestCase("{\"_isOn\":true,\"_goalIds\":[],\"_lineIds\":[\"\"]}")]
        [TestCase("{\"_isOn\":true,\"_goalIds\":[],\"_lineIds\":[\"bed\",\"bed\"]}")]
        public void Restore_ImpossibleIds_Throws(string json)
        {
            var data = JsonUtility.FromJson<GuideSaveData>(json);
            Assert.Throws<InvalidDataException>(() => GuideSaveCodec.Restore(data));
        }

        [Test]
        public void Restore_NullDataOrMissingLists_Throws()
        {
            Assert.Throws<InvalidDataException>(() => GuideSaveCodec.Restore(null));
            Assert.Throws<InvalidDataException>(() => GuideSaveCodec.Restore(new GuideSaveData(true, null, new string[0])));
            Assert.Throws<InvalidDataException>(() => GuideSaveCodec.Restore(new GuideSaveData(true, new string[0], null)));
        }

        [Test]
        public void ForgetLines_KeepsGoals()
        {
            GuideLedger ledger = GuideSaveCodec.Restore(JsonUtility.FromJson<GuideSaveData>(GoldenV1));
            ledger.ForgetLines();
            Assert.IsFalse(ledger.HasLine("bed"));
            Assert.IsTrue(ledger.HasGoal("plant"));
        }

        [Test]
        public void SaveData_Fields_ArePrivateAndSerialized()
        {
            foreach (FieldInfo field in typeof(GuideSaveData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                Assert.IsTrue(field.IsPrivate, field.Name);
                Assert.IsNotNull(field.GetCustomAttribute<SerializeField>(), field.Name);
            }
        }
    }
}
