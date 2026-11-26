using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 세이브 섹션 "residents" 버전 1 의 파일 형식을 고정한다.
    /// 골든 문자열은 한 번 통과한 뒤에는 고치지 않는다. 여기가 깨지면 필드를 되돌리거나 섹션 버전을 올린다.
    /// </summary>
    public sealed class ResidentSaveDataTests
    {
        // 세 마리를 로스터 순서로. 0점인 Nabi 도 적힌다.
        private const string ResidentsGoldenV1 =
            "{\"_residents\":[{\"_id\":\"Mochi\",\"_points\":130,\"_lastTalkDay\":4,\"_lastGiftDay\":3},"
            + "{\"_id\":\"Nabi\",\"_points\":0,\"_lastTalkDay\":0,\"_lastGiftDay\":0},"
            + "{\"_id\":\"Kkami\",\"_points\":500,\"_lastTalkDay\":4,\"_lastGiftDay\":4}]}";

        private const string EmptyObjectJson = "{}";
        private const string MochiId = "Mochi";
        private const string NabiId = "Nabi";
        private const string KkamiId = "Kkami";
        private const int GoldenResidentCount = 3;
        private const int GoldenMochiPoints = 130;
        private const int GoldenMochiTalkDay = 4;
        private const int GoldenMochiGiftDay = 3;
        private const int GoldenKkamiPoints = 500;
        private const int GoldenKkamiTalkDay = 4;
        private const int GoldenKkamiGiftDay = 4;

        [Test]
        public void ResidentsSaveData_ToJson_MatchesGoldenV1()
        {
            var residents = new List<ResidentSaveData>
            {
                new ResidentSaveData(MochiId, GoldenMochiPoints, GoldenMochiTalkDay, GoldenMochiGiftDay),
                new ResidentSaveData(NabiId, 0, 0, 0),
                new ResidentSaveData(KkamiId, GoldenKkamiPoints, GoldenKkamiTalkDay, GoldenKkamiGiftDay),
            };

            string json = JsonUtility.ToJson(new ResidentsSaveData(residents));

            Assert.AreEqual(ResidentsGoldenV1, json);
        }

        [Test]
        public void ResidentsSaveData_FromGoldenV1_ReadsValues()
        {
            ResidentsSaveData data = JsonUtility.FromJson<ResidentsSaveData>(ResidentsGoldenV1);

            Assert.IsNotNull(data);
            Assert.IsNotNull(data.Residents);
            Assert.AreEqual(GoldenResidentCount, data.Residents.Count);
            AssertResident(data.Residents[0], MochiId, GoldenMochiPoints, GoldenMochiTalkDay, GoldenMochiGiftDay);
            AssertResident(data.Residents[1], NabiId, 0, 0, 0);
            AssertResident(data.Residents[2], KkamiId, GoldenKkamiPoints, GoldenKkamiTalkDay, GoldenKkamiGiftDay);
        }

        [Test]
        public void ResidentsSaveData_FromEmptyObject_HasEmptyList()
        {
            ResidentsSaveData data = JsonUtility.FromJson<ResidentsSaveData>(EmptyObjectJson);

            // 키가 없으면 필드 이니셜라이저의 값이 남는다: 빈 목록.
            Assert.IsNotNull(data);
            Assert.IsNotNull(data.Residents);
            Assert.AreEqual(0, data.Residents.Count);
        }

        [Test]
        public void ResidentSaveDtos_AllFields_AreIntStringOrDtoList()
        {
            Type[] dtoTypes =
            {
                typeof(ResidentsSaveData),
                typeof(ResidentSaveData),
            };

            foreach (Type type in dtoTypes)
            {
                // 빈 섹션과 목록의 원소를 읽을 때 JsonUtility 가 쓴다.
                Assert.IsNotNull(
                    type.GetConstructor(Type.EmptyTypes), type.Name + " 에 매개변수 없는 public 생성자가 없다");

                FieldInfo[] fields = type.GetFields(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Assert.IsNotEmpty(fields, type.Name + " 에 필드가 없다");

                foreach (FieldInfo field in fields)
                {
                    string fieldName = type.Name + "." + field.Name;

                    Assert.IsTrue(field.IsPrivate, fieldName + " 이 private 가 아니다");
                    Assert.IsTrue(
                        field.IsDefined(typeof(SerializeField), false), fieldName + " 에 [SerializeField] 가 없다");
                    Assert.IsTrue(
                        IsAllowedFieldType(field.FieldType),
                        fieldName + " 의 타입이 int, string, 주민 항목의 List 가운데 하나가 아니다: " + field.FieldType);
                }
            }
        }

        // 잎은 int 와 string 뿐이고, 묶음은 주민 항목 DTO 의 List 하나만 허용한다.
        private static bool IsAllowedFieldType(Type fieldType)
        {
            return fieldType == typeof(int)
                || fieldType == typeof(string)
                || fieldType == typeof(List<ResidentSaveData>);
        }

        private static void AssertResident(ResidentSaveData resident, string id, int points, int lastTalkDay, int lastGiftDay)
        {
            Assert.IsNotNull(resident);
            Assert.AreEqual(id, resident.Id);
            Assert.AreEqual(points, resident.Points, id + " 의 점수");
            Assert.AreEqual(lastTalkDay, resident.LastTalkDay, id + " 의 대화 날");
            Assert.AreEqual(lastGiftDay, resident.LastGiftDay, id + " 의 선물 날");
        }
    }
}
