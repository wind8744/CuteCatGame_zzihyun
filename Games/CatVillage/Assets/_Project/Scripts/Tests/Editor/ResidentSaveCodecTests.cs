using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>호감도 모델과 "residents" 섹션 DTO 사이의 변환과 복원 검증을 Unity 오브젝트 없이 확인한다.</summary>
    public sealed class ResidentSaveCodecTests
    {
        // 세 마리를 로스터 순서로. ResidentSaveDataTests 의 골든과 같은 글자다.
        private const string ResidentsGoldenV1 =
            "{\"_residents\":[{\"_id\":\"Mochi\",\"_points\":130,\"_lastTalkDay\":4,\"_lastGiftDay\":3},"
            + "{\"_id\":\"Nabi\",\"_points\":0,\"_lastTalkDay\":0,\"_lastGiftDay\":0},"
            + "{\"_id\":\"Kkami\",\"_points\":500,\"_lastTalkDay\":4,\"_lastGiftDay\":4}]}";

        // 새 게임의 residents 섹션.
        private const string NewGameResidentsGolden =
            "{\"_residents\":[{\"_id\":\"Mochi\",\"_points\":0,\"_lastTalkDay\":0,\"_lastGiftDay\":0},"
            + "{\"_id\":\"Nabi\",\"_points\":0,\"_lastTalkDay\":0,\"_lastGiftDay\":0},"
            + "{\"_id\":\"Kkami\",\"_points\":0,\"_lastTalkDay\":0,\"_lastGiftDay\":0}]}";

        private const string EmptyObjectJson = "{}";

        // 목록의 타입이 어긋난 섹션. JsonUtility 는 던지지 않고 빈 목록으로 읽는다.
        private const string WrongTypedListJson = "{\"_residents\":3}";

        private const string MochiId = "Mochi";
        private const string NabiId = "Nabi";
        private const string KkamiId = "Kkami";
        private const string UnknownId = "Ghost";
        private const int MochiIndex = 0;
        private const int NabiIndex = 1;
        private const int KkamiIndex = 2;
        private const int PointsPerLevel = 100;
        private const int MaxLevel = 5;
        private const int MaxPoints = 500;
        private const int PointsAboveMax = 9999;

        private const int GoldenMochiPoints = 130;
        private const int GoldenMochiTalkDay = 4;
        private const int GoldenMochiGiftDay = 3;
        private const int GoldenKkamiPoints = 500;
        private const int GoldenKkamiTalkDay = 4;
        private const int GoldenKkamiGiftDay = 4;

        // 어긋난 항목 앞에 두는 정상 항목. 검사가 넣기보다 먼저면 던진 뒤의 Mochi 는 0점이다.
        private const int ValidPoints = 70;
        private const int ValidTalkDay = 2;
        private const int ValidGiftDay = 1;

        [Test]
        public void Capture_ThreeResidents_MatchesGoldenV1()
        {
            Friendship friendship = CreateTarget();
            friendship.Set(MochiIndex, GoldenMochiPoints, GoldenMochiTalkDay, GoldenMochiGiftDay);
            friendship.Set(KkamiIndex, GoldenKkamiPoints, GoldenKkamiTalkDay, GoldenKkamiGiftDay);

            string json = JsonUtility.ToJson(ResidentSaveCodec.Capture(friendship));

            Assert.AreEqual(ResidentsGoldenV1, json);
        }

        [Test]
        public void Capture_NewFriendship_MatchesNewGameGolden()
        {
            Friendship friendship = CreateTarget();

            string json = JsonUtility.ToJson(ResidentSaveCodec.Capture(friendship));

            Assert.AreEqual(NewGameResidentsGolden, json);
        }

        [Test]
        public void Restore_GoldenV1_RebuildsPointsAndDays()
        {
            Friendship target = CreateTarget();
            ResidentsSaveData data = JsonUtility.FromJson<ResidentsSaveData>(ResidentsGoldenV1);

            int adjusted = ResidentSaveCodec.Restore(data, target);

            Assert.AreEqual(0, adjusted);
            AssertState(target, MochiIndex, GoldenMochiPoints, GoldenMochiTalkDay, GoldenMochiGiftDay);
            AssertState(target, NabiIndex, 0, 0, 0);
            AssertState(target, KkamiIndex, GoldenKkamiPoints, GoldenKkamiTalkDay, GoldenKkamiGiftDay);
        }

        [Test]
        public void Restore_ThenCapture_RoundTripsGoldenV1()
        {
            Friendship target = CreateTarget();
            ResidentSaveCodec.Restore(JsonUtility.FromJson<ResidentsSaveData>(ResidentsGoldenV1), target);

            string json = JsonUtility.ToJson(ResidentSaveCodec.Capture(target));

            Assert.AreEqual(ResidentsGoldenV1, json);
        }

        [Test]
        public void Restore_NullData_Throws()
        {
            Friendship target = CreateTarget();

            // 빈 글자를 읽으면 FromJson 이 null 을 준다.
            Assert.Throws<InvalidDataException>(() => ResidentSaveCodec.Restore(null, target));
        }

        [TestCase("NullList")]
        [TestCase("NullElement")]
        [TestCase("EmptyId")]
        [TestCase("NegativePoints")]
        [TestCase("NegativeTalkDay")]
        [TestCase("NegativeGiftDay")]
        [TestCase("DuplicateId")]
        public void Restore_InvalidValue_ThrowsAndLeavesTargetUntouched(string kind)
        {
            Friendship target = CreateTarget();
            ResidentsSaveData data = CreateInvalidData(kind);

            Assert.Throws<InvalidDataException>(() => ResidentSaveCodec.Restore(data, target));

            // 던지는 검사가 넣기보다 먼저다. 앞의 정상 항목도 들어가지 않았다.
            AssertState(target, MochiIndex, 0, 0, 0);
        }

        [TestCase("UnknownId")]
        [TestCase("PointsAboveMax")]
        public void Restore_StaleContent_SkipsOrClamps(string kind)
        {
            Friendship target = CreateTarget();

            switch (kind)
            {
                case "UnknownId":
                {
                    // 사라진 주민의 항목. 건너뛰고 나머지는 그대로 읽는다.
                    var data = new ResidentsSaveData(new List<ResidentSaveData>
                    {
                        new ResidentSaveData(UnknownId, 50, 1, 1),
                        new ResidentSaveData(NabiId, 30, 2, 0),
                    });

                    Assert.AreEqual(1, ResidentSaveCodec.Restore(data, target));

                    AssertState(target, MochiIndex, 0, 0, 0);
                    AssertState(target, NabiIndex, 30, 2, 0);
                    AssertState(target, KkamiIndex, 0, 0, 0);
                    break;
                }

                case "PointsAboveMax":
                {
                    // 상한이 줄어든 뒤의 옛 저장. 상한으로 자르고 날은 그대로 읽는다.
                    var data = new ResidentsSaveData(new List<ResidentSaveData>
                    {
                        new ResidentSaveData(MochiId, PointsAboveMax, 1, 1),
                    });

                    Assert.AreEqual(1, ResidentSaveCodec.Restore(data, target));

                    AssertState(target, MochiIndex, MaxPoints, 1, 1);
                    break;
                }

                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "모르는 케이스");
            }
        }

        [TestCase(EmptyObjectJson)]
        [TestCase(WrongTypedListJson)]
        public void Restore_EmptyList_Throws(string json)
        {
            Friendship target = CreateTarget();
            ResidentsSaveData data = JsonUtility.FromJson<ResidentsSaveData>(json);
            Assert.IsNotNull(data, "준비: 빈 목록으로 읽혀야 한다");

            // 주민이 있는 빌드는 빈 목록을 쓰지 않는다. 받으면 다음 저장이 호감도 전부를 0 으로 덮어쓴다.
            Assert.Throws<InvalidDataException>(() => ResidentSaveCodec.Restore(data, target));

            AssertState(target, MochiIndex, 0, 0, 0);
            AssertState(target, NabiIndex, 0, 0, 0);
            AssertState(target, KkamiIndex, 0, 0, 0);
        }

        [Test]
        public void Restore_ResidentMissingFromSave_StaysAtZero()
        {
            // 주민이 늘어난 빌드가 옛 저장을 읽는다.
            Friendship target = CreateTarget();
            var data = new ResidentsSaveData(new List<ResidentSaveData>
            {
                new ResidentSaveData(MochiId, 40, 1, 0),
            });

            Assert.AreEqual(0, ResidentSaveCodec.Restore(data, target));

            AssertState(target, MochiIndex, 40, 1, 0);
            AssertState(target, NabiIndex, 0, 0, 0);
            AssertState(target, KkamiIndex, 0, 0, 0);
        }

        [Test]
        public void Restore_EmptyListIntoEmptyTarget_ReturnsZero()
        {
            // 주민이 없는 빌드가 쓴 그대로다.
            var target = new Friendship(PointsPerLevel, MaxLevel);

            Assert.AreEqual(0, ResidentSaveCodec.Restore(new ResidentsSaveData(), target));

            Assert.AreEqual(0, target.Count);
        }

        // 번호 0 이 Mochi, 1 이 Nabi, 2 가 Kkami 다. 전부 0점이다.
        private static Friendship CreateTarget()
        {
            var friendship = new Friendship(PointsPerLevel, MaxLevel);
            friendship.Register(MochiId);
            friendship.Register(NabiId);
            friendship.Register(KkamiId);
            return friendship;
        }

        private static ResidentSaveData CreateGoodResident()
        {
            return new ResidentSaveData(MochiId, ValidPoints, ValidTalkDay, ValidGiftDay);
        }

        // 목록이 있는 케이스는 잘못된 항목 앞에 정상 항목을 둔다.
        private static ResidentsSaveData CreateInvalidData(string kind)
        {
            switch (kind)
            {
                case "NullList":
                    return new ResidentsSaveData(null);
                case "NullElement":
                    return new ResidentsSaveData(new List<ResidentSaveData> { CreateGoodResident(), null });
                case "EmptyId":
                    return CreateWithBadResident(new ResidentSaveData(string.Empty, 10, 1, 1));
                case "NegativePoints":
                    return CreateWithBadResident(new ResidentSaveData(NabiId, -1, 1, 1));
                case "NegativeTalkDay":
                    return CreateWithBadResident(new ResidentSaveData(NabiId, 10, -1, 1));
                case "NegativeGiftDay":
                    return CreateWithBadResident(new ResidentSaveData(NabiId, 10, 1, -1));
                case "DuplicateId":
                    return new ResidentsSaveData(new List<ResidentSaveData>
                    {
                        CreateGoodResident(),
                        new ResidentSaveData(NabiId, 10, 1, 1),
                        new ResidentSaveData(NabiId, 20, 2, 2),
                    });
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "모르는 케이스");
            }
        }

        private static ResidentsSaveData CreateWithBadResident(ResidentSaveData bad)
        {
            return new ResidentsSaveData(new List<ResidentSaveData> { CreateGoodResident(), bad });
        }

        private static void AssertState(Friendship friendship, int index, int points, int lastTalkDay, int lastGiftDay)
        {
            string id = friendship.GetId(index);
            Assert.AreEqual(points, friendship.GetPoints(index), id + " 의 점수");
            Assert.AreEqual(lastTalkDay, friendship.GetLastTalkDay(index), id + " 의 대화 날");
            Assert.AreEqual(lastGiftDay, friendship.GetLastGiftDay(index), id + " 의 선물 날");
        }
    }
}
