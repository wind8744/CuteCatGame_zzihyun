using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 애완동물의 장부와 "pets" 섹션 DTO 사이의 변환, 복원 검증과 고침을 Unity 오브젝트 없이 확인한다.
    /// 종의 id 는 에셋에서 읽지 않고 여기에 글자로 적는다.
    /// </summary>
    public sealed class PetSaveCodecTests
    {
        // 한 번 통과한 뒤에는 고치지 않는다. 바꾸려면 섹션 버전을 올린다. 글자가 다르면 골든이 아니라 DTO 의 필드 선언 순서를 맞춘다.
        private const string EmptyGolden = "{\"_companionId\":\"\",\"_pets\":[]}";

        // 참새는 날 5 에 친구가 됐고 친밀도 6, 날 7 에 먹였고 함께 다닌다. 수달은 한 번 먹였다.
        private const string Golden =
            "{\"_companionId\":\"Sparrow\",\"_pets\":["
            + "{\"_petId\":\"Sparrow\",\"_tameCount\":3,\"_friendDay\":5,\"_bond\":6,\"_lastFedDay\":7},"
            + "{\"_petId\":\"Otter\",\"_tameCount\":1,\"_friendDay\":0,\"_bond\":0,\"_lastFedDay\":7}"
            + "]}";

        private const string SparrowId = "Sparrow";
        private const string SquirrelId = "Squirrel";
        private const string OtterId = "Otter";
        private const string UnknownId = "Hamster";
        private const int Sparrow = 0;
        private const int Squirrel = 1;
        private const int Otter = 2;
        private const int PetCount = 3;

        // 기본 수치.
        private const int TameFeeds = 3;
        private const int StartBond = 4;
        private const int MaxBond = 20;
        private const int BondPerHeart = 4;
        private const int MissCap = 2;

        [Test]
        public void Capture_EmptyRoster_HasNoPetsAndEmptyCompanion()
        {
            PetsSaveData data = PetSaveCodec.Capture(CreateRoster());

            Assert.AreEqual(0, data.Pets.Count);
            Assert.AreEqual(string.Empty, data.CompanionId);
            Assert.AreEqual(EmptyGolden, JsonUtility.ToJson(data));
        }

        [Test]
        public void Capture_OnlyTouchedPets_InRosterOrder()
        {
            PetRoster roster = CreateRoster();

            // 수달을 먼저 건드려도 적히는 순서는 장부의 순서다.
            roster.Feed(Otter, 2, 1);
            roster.Feed(Sparrow, 2, 1);
            roster.Feed(Sparrow, 3, 1);
            roster.Feed(Sparrow, 4, 1);

            PetsSaveData data = PetSaveCodec.Capture(roster);

            Assert.AreEqual(2, data.Pets.Count);
            AssertEntry(data.Pets[0], SparrowId, TameFeeds, 4, StartBond, 4);
            AssertEntry(data.Pets[1], OtterId, 1, PetRoster.NoDay, 0, 2);
            Assert.AreEqual(string.Empty, data.CompanionId, "친구가 돼도 함께 다니는 것은 따로 정한다");
        }

        [Test]
        public void Capture_Companion_WritesItsId()
        {
            PetRoster roster = CreateRoster();
            roster.Set(Sparrow, TameFeeds, 5, 6, 7);
            roster.SetCompanion(Sparrow);

            Assert.AreEqual(SparrowId, PetSaveCodec.Capture(roster).CompanionId);

            roster.SetCompanion(PetRoster.NoPet);

            Assert.AreEqual(string.Empty, PetSaveCodec.Capture(roster).CompanionId);
        }

        [Test]
        public void Capture_ToJson_MatchesGolden()
        {
            Assert.AreEqual(Golden, JsonUtility.ToJson(PetSaveCodec.Capture(CreateGoldenRoster())));
        }

        [Test]
        public void Restore_Golden_RoundTrips()
        {
            PetRoster target = CreateRoster();

            int adjusted = PetSaveCodec.Restore(JsonUtility.FromJson<PetsSaveData>(Golden), target);

            Assert.AreEqual(0, adjusted);
            AssertNumbers(target, Sparrow, TameFeeds, 5, 6, 7);
            AssertNumbers(target, Squirrel, 0, PetRoster.NoDay, 0, PetRoster.NoDay);
            AssertNumbers(target, Otter, 1, PetRoster.NoDay, 0, 7);
            Assert.AreEqual(Sparrow, target.CompanionIndex);
            Assert.AreEqual(Golden, JsonUtility.ToJson(PetSaveCodec.Capture(target)));
        }

        [Test]
        public void Restore_NullData_Throws()
        {
            PetRoster target = CreateRoster();

            Assert.Throws<InvalidDataException>(() => PetSaveCodec.Restore(null, target));

            AssertUntouched(target);
        }

        [Test]
        public void Restore_NullList_Throws()
        {
            PetRoster target = CreateRoster();

            Assert.Throws<InvalidDataException>(() => PetSaveCodec.Restore(new PetsSaveData(string.Empty, null), target));

            AssertUntouched(target);
        }

        [Test]
        public void Restore_NullEntry_Throws()
        {
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(string.Empty, new List<PetSaveData> { Friend(SparrowId), null });

            Assert.Throws<InvalidDataException>(() => PetSaveCodec.Restore(data, target));

            AssertUntouched(target);
        }

        [Test]
        public void Restore_EmptyPetId_Throws()
        {
            string[] ids = { string.Empty, null };

            foreach (string id in ids)
            {
                PetRoster target = CreateRoster();
                var data = new PetsSaveData(string.Empty, new List<PetSaveData> { new PetSaveData(id, 1, 0, 0, 2) });

                Assert.Throws<InvalidDataException>(() => PetSaveCodec.Restore(data, target), "id: " + (id == null ? "null" : "빈 글자"));

                AssertUntouched(target);
            }
        }

        [Test]
        public void Restore_DuplicatePetId_Throws()
        {
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(string.Empty, new List<PetSaveData> { Friend(SparrowId), Friend(SparrowId) });

            Assert.Throws<InvalidDataException>(() => PetSaveCodec.Restore(data, target));

            AssertUntouched(target);
        }

        [Test]
        public void Restore_NegativeNumbers_Throw()
        {
            PetSaveData[] entries =
            {
                new PetSaveData(SparrowId, -1, 5, 6, 7),
                new PetSaveData(SparrowId, TameFeeds, -1, 6, 7),
                new PetSaveData(SparrowId, TameFeeds, 5, -1, 7),
                new PetSaveData(SparrowId, TameFeeds, 5, 6, -1),
            };

            for (int i = 0; i < entries.Length; i++)
            {
                PetRoster target = CreateRoster();
                var data = new PetsSaveData(string.Empty, new List<PetSaveData> { entries[i] });

                Assert.Throws<InvalidDataException>(() => PetSaveCodec.Restore(data, target), "음수인 필드 " + i);

                AssertUntouched(target);
            }
        }

        [Test]
        public void Restore_WhenThrowing_LeavesTheTargetUntouched()
        {
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(
                SparrowId, new List<PetSaveData> { Friend(SparrowId), new PetSaveData(OtterId, 1, 0, 0, -3) });

            Assert.Throws<InvalidDataException>(() => PetSaveCodec.Restore(data, target));

            // 바른 첫 항목도 들어가지 않았다. 검증을 전부 지난 뒤에 넣는다.
            AssertUntouched(target);
        }

        [Test]
        public void Restore_UnknownPetId_IsSkippedAndCounted()
        {
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(
                string.Empty, new List<PetSaveData> { new PetSaveData(UnknownId, TameFeeds, 3, 8, 3), Friend(SparrowId) });

            Assert.AreEqual(1, PetSaveCodec.Restore(data, target));

            AssertNumbers(target, Sparrow, TameFeeds, 5, 6, 7);
            AssertNumbers(target, Squirrel, 0, PetRoster.NoDay, 0, PetRoster.NoDay);
            AssertNumbers(target, Otter, 0, PetRoster.NoDay, 0, PetRoster.NoDay);
            Assert.AreEqual(PetCount, target.Count);
            Assert.AreEqual(1, PetSaveCodec.Capture(target).Pets.Count);
        }

        [Test]
        public void Restore_BondAboveMax_IsClampedAndCounted()
        {
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(
                string.Empty, new List<PetSaveData> { new PetSaveData(SparrowId, TameFeeds, 5, 999, 7) });

            Assert.AreEqual(1, PetSaveCodec.Restore(data, target));

            AssertNumbers(target, Sparrow, TameFeeds, 5, MaxBond, 7);
        }

        [Test]
        public void Restore_TameCountAboveNeed_IsClampedAndCounted()
        {
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(string.Empty, new List<PetSaveData> { new PetSaveData(SparrowId, 9, 0, 0, 7) });

            Assert.AreEqual(1, PetSaveCodec.Restore(data, target));

            AssertNumbers(target, Sparrow, TameFeeds, PetRoster.NoDay, 0, 7);
            Assert.IsFalse(target.IsFriend(Sparrow), "진행이 가득해도 친해진 날이 없으면 친구가 아니다");
        }

        [Test]
        public void Restore_FriendWithLowTameCount_IsRaisedAndCounted()
        {
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(string.Empty, new List<PetSaveData> { new PetSaveData(SparrowId, 1, 4, 6, 7) });

            Assert.AreEqual(1, PetSaveCodec.Restore(data, target));

            AssertNumbers(target, Sparrow, TameFeeds, 4, 6, 7);
            Assert.IsTrue(target.IsFriend(Sparrow));
        }

        [Test]
        public void Restore_WildWithBond_IsZeroedAndCounted()
        {
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(string.Empty, new List<PetSaveData> { new PetSaveData(SparrowId, 2, 0, 5, 7) });

            Assert.AreEqual(1, PetSaveCodec.Restore(data, target));

            AssertNumbers(target, Sparrow, 2, PetRoster.NoDay, 0, 7);
        }

        [Test]
        public void Restore_UnknownCompanion_IsClearedAndCounted()
        {
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(UnknownId, new List<PetSaveData> { Friend(SparrowId) });

            Assert.AreEqual(1, PetSaveCodec.Restore(data, target));

            Assert.AreEqual(PetRoster.NoPet, target.CompanionIndex);
            AssertNumbers(target, Sparrow, TameFeeds, 5, 6, 7);
        }

        [Test]
        public void Restore_CompanionNotFriend_IsClearedAndCounted()
        {
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(OtterId, new List<PetSaveData> { new PetSaveData(OtterId, 1, 0, 0, 7) });

            Assert.AreEqual(1, PetSaveCodec.Restore(data, target));

            Assert.AreEqual(PetRoster.NoPet, target.CompanionIndex);
            AssertNumbers(target, Otter, 1, PetRoster.NoDay, 0, 7);
        }

        [Test]
        public void Restore_NullCompanionId_IsNobodyAndNotCounted()
        {
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(null, new List<PetSaveData> { Friend(SparrowId) });

            Assert.AreEqual(0, PetSaveCodec.Restore(data, target));

            Assert.AreEqual(PetRoster.NoPet, target.CompanionIndex);
            AssertNumbers(target, Sparrow, TameFeeds, 5, 6, 7);
        }

        [Test]
        public void Restore_FutureDays_AreKept()
        {
            // 코덱은 오늘을 모른다. 날짜의 위쪽은 보지 않는다.
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(
                SparrowId, new List<PetSaveData> { new PetSaveData(SparrowId, TameFeeds, 900, 6, 901) });

            Assert.AreEqual(0, PetSaveCodec.Restore(data, target));

            AssertNumbers(target, Sparrow, TameFeeds, 900, 6, 901);
            Assert.AreEqual(Sparrow, target.CompanionIndex);
        }

        [Test]
        public void Restore_TwoProblems_CountsBoth()
        {
            PetRoster target = CreateRoster();
            var data = new PetsSaveData(
                UnknownId,
                new List<PetSaveData>
                {
                    new PetSaveData(UnknownId, TameFeeds, 3, 8, 3),
                    new PetSaveData(SquirrelId, TameFeeds, 5, 999, 7),
                });

            // 모르는 종 하나, 친밀도 초과 하나, 모르는 동반 하나.
            Assert.AreEqual(3, PetSaveCodec.Restore(data, target));

            AssertNumbers(target, Squirrel, TameFeeds, 5, MaxBond, 7);
            AssertNumbers(target, Sparrow, 0, PetRoster.NoDay, 0, PetRoster.NoDay);
            Assert.AreEqual(PetRoster.NoPet, target.CompanionIndex);
        }

        // 기본 수치의 장부에 종 셋을 빌더의 순서로 등록한다.
        private static PetRoster CreateRoster()
        {
            var roster = new PetRoster(TameFeeds, StartBond, MaxBond, BondPerHeart, MissCap);
            roster.Register(SparrowId);
            roster.Register(SquirrelId);
            roster.Register(OtterId);
            return roster;
        }

        // 골든의 상태.
        private static PetRoster CreateGoldenRoster()
        {
            PetRoster roster = CreateRoster();
            roster.Set(Sparrow, TameFeeds, 5, 6, 7);
            roster.Set(Otter, 1, PetRoster.NoDay, 0, 7);
            Assert.IsTrue(roster.SetCompanion(Sparrow));
            return roster;
        }

        // 날 5 에 친구가 됐고 친밀도 6, 날 7 에 먹인 항목.
        private static PetSaveData Friend(string petId)
        {
            return new PetSaveData(petId, TameFeeds, 5, 6, 7);
        }

        private static void AssertEntry(PetSaveData entry, string petId, int tameCount, int friendDay, int bond, int lastFedDay)
        {
            Assert.AreEqual(petId, entry.PetId);
            Assert.AreEqual(tameCount, entry.TameCount, petId + " 의 진행");
            Assert.AreEqual(friendDay, entry.FriendDay, petId + " 의 친해진 날");
            Assert.AreEqual(bond, entry.Bond, petId + " 의 친밀도");
            Assert.AreEqual(lastFedDay, entry.LastFedDay, petId + " 의 마지막으로 먹인 날");
        }

        private static void AssertNumbers(PetRoster roster, int index, int tameCount, int friendDay, int bond, int lastFedDay)
        {
            Assert.AreEqual(tameCount, roster.GetTameCount(index), "종 " + index + " 의 진행");
            Assert.AreEqual(friendDay, roster.GetFriendDay(index), "종 " + index + " 의 친해진 날");
            Assert.AreEqual(bond, roster.GetBond(index), "종 " + index + " 의 친밀도");
            Assert.AreEqual(lastFedDay, roster.GetLastFedDay(index), "종 " + index + " 의 마지막으로 먹인 날");
        }

        // 방금 만든 장부 그대로다: 수가 전부 0 이고 함께 다니는 것이 없다.
        private static void AssertUntouched(PetRoster roster)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                AssertNumbers(roster, i, 0, PetRoster.NoDay, 0, PetRoster.NoDay);
            }

            Assert.AreEqual(PetRoster.NoPet, roster.CompanionIndex);
        }
    }
}
