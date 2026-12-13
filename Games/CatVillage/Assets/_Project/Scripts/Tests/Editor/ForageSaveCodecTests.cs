using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 채집 장부와 "forage" 섹션 DTO 사이의 변환과 복원 검증을 Unity 오브젝트 없이 확인한다.
    /// 지금 지도의 자리인지는 테스트가 넘기는 가짜 규칙으로 정한다.
    /// </summary>
    public sealed class ForageSaveCodecTests
    {
        // 한 번 통과한 뒤에는 고치지 않는다. 바꾸려면 섹션 버전을 올린다.
        private const string GoldenForageText =
            "{\"_spots\":["
            + "{\"_regionId\":\"Village\",\"_cellX\":1,\"_cellY\":11,\"_pickedDay\":1},"
            + "{\"_regionId\":\"Farm\",\"_cellX\":10,\"_cellY\":4,\"_pickedDay\":3}"
            + "]}";

        // 새 게임의 forage 섹션.
        private const string EmptyForageGolden = "{\"_spots\":[]}";

        // 키가 하나도 없는 섹션.
        private const string NoKeysJson = "{}";

        private const string VillageId = "Village";
        private const string FarmId = "Farm";

        private const int VillageCellX = 1;
        private const int VillageCellY = 11;
        private const int FarmCellX = 10;
        private const int FarmCellY = 4;
        private const int FirstDay = 1;
        private const int ThirdDay = 3;

        // 지도를 넓힌 뒤 Village 의 옛 자리 (1, 11) 가 옮겨 간 칸 (가짜 규칙).
        private readonly Vector2Int _movedVillageCell = new Vector2Int(2, 19);

        [Test]
        public void Capture_EmptyLedger_WritesGoldenText()
        {
            string json = JsonUtility.ToJson(ForageSaveCodec.Capture(new ForageLedger()));

            Assert.AreEqual(EmptyForageGolden, json);
        }

        [Test]
        public void Capture_TwoSpots_WritesGoldenText()
        {
            var ledger = new ForageLedger();
            ledger.MarkPicked(VillageId, new Vector2Int(VillageCellX, VillageCellY), FirstDay);
            ledger.MarkPicked(FarmId, new Vector2Int(FarmCellX, FarmCellY), ThirdDay);

            string json = JsonUtility.ToJson(ForageSaveCodec.Capture(ledger));

            Assert.AreEqual(GoldenForageText, json);
        }

        [Test]
        public void Restore_GoldenText_RestoresBothSpots()
        {
            ForageSaveData data = JsonUtility.FromJson<ForageSaveData>(GoldenForageText);
            var ledger = new ForageLedger();

            int skipped = ForageSaveCodec.Restore(data, ledger, AnySpot);

            Assert.AreEqual(0, skipped);
            Assert.AreEqual(2, ledger.Count);
            Assert.IsTrue(ledger.IsPicked(VillageId, new Vector2Int(VillageCellX, VillageCellY), FirstDay));
            Assert.IsTrue(ledger.IsPicked(FarmId, new Vector2Int(FarmCellX, FarmCellY), ThirdDay));

            // 다시 쓰면 같은 글자다 (순서가 그대로다).
            Assert.AreEqual(GoldenForageText, JsonUtility.ToJson(ForageSaveCodec.Capture(ledger)));
        }

        [Test]
        public void Restore_UnknownSpot_SkipsItAndCountsOne()
        {
            ForageSaveData data = JsonUtility.FromJson<ForageSaveData>(GoldenForageText);
            var ledger = new ForageLedger();

            // 지도가 바뀌어 Farm 의 자리가 없어졌다.
            int skipped = ForageSaveCodec.Restore(data, ledger, (regionId, cell) => regionId != FarmId);

            Assert.AreEqual(1, skipped);
            Assert.AreEqual(1, ledger.Count);
            Assert.IsTrue(ledger.IsPicked(VillageId, new Vector2Int(VillageCellX, VillageCellY), FirstDay));
            Assert.IsFalse(ledger.IsPicked(FarmId, new Vector2Int(FarmCellX, FarmCellY), ThirdDay));
        }

        [Test]
        public void Restore_PreviousSpotCell_MovesToCurrentSpot()
        {
            ForageSaveData data = JsonUtility.FromJson<ForageSaveData>(GoldenForageText);
            var ledger = new ForageLedger();

            // 지도가 넓어져 Village 의 자리가 옮겨 갔다. 옛 칸은 지금 자리가 아니다.
            int adjusted = ForageSaveCodec.Restore(data, ledger, IsNotOldVillageSpot, MoveOldVillageSpot);

            Assert.AreEqual(1, adjusted, "옮긴 기록도 고친 기록으로 센다");
            Assert.AreEqual(2, ledger.Count);
            Assert.IsTrue(ledger.IsPicked(VillageId, _movedVillageCell, FirstDay), "옮긴 자리에 주운 날이 그대로다");
            Assert.IsFalse(ledger.Contains(VillageId, new Vector2Int(VillageCellX, VillageCellY)));
            Assert.IsTrue(ledger.IsPicked(FarmId, new Vector2Int(FarmCellX, FarmCellY), ThirdDay));
        }

        [Test]
        public void Restore_PreviousSpotCellOntoTakenSpot_SkipsIt()
        {
            // 지금 자리의 기록이 먼저 있고, 같은 자리로 옮겨질 옛 기록이 뒤에 있다. 지금 것을 남긴다.
            var spots = new List<ForageSpotSaveData>
            {
                new ForageSpotSaveData(VillageId, _movedVillageCell.x, _movedVillageCell.y, ThirdDay),
                new ForageSpotSaveData(VillageId, VillageCellX, VillageCellY, FirstDay),
            };
            var ledger = new ForageLedger();

            int adjusted = ForageSaveCodec.Restore(new ForageSaveData(spots), ledger, IsNotOldVillageSpot, MoveOldVillageSpot);

            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(1, ledger.Count);
            Assert.IsTrue(ledger.IsPicked(VillageId, _movedVillageCell, ThirdDay));
        }

        [Test]
        public void Restore_NullData_Throws()
        {
            var ledger = new ForageLedger();

            Assert.Throws<InvalidDataException>(() => ForageSaveCodec.Restore(null, ledger, AnySpot));

            Assert.AreEqual(0, ledger.Count);
        }

        [TestCase("ZeroDay")]
        [TestCase("NegativeDay")]
        [TestCase("EmptyRegionId")]
        [TestCase("DuplicateSpot")]
        public void Restore_InvalidEntry_ThrowsAndLeavesTargetUntouched(string caseName)
        {
            // 앞의 항목은 정상이다. 뒤의 항목 하나가 틀렸다.
            var spots = new List<ForageSpotSaveData>
            {
                new ForageSpotSaveData(VillageId, VillageCellX, VillageCellY, FirstDay),
                CreateInvalidEntry(caseName),
            };
            var ledger = new ForageLedger();

            Assert.Throws<InvalidDataException>(() => ForageSaveCodec.Restore(new ForageSaveData(spots), ledger, AnySpot));

            // 넣기 전에 전부 검증한다. 앞의 정상 항목도 들어가지 않았다.
            Assert.AreEqual(0, ledger.Count);
        }

        [Test]
        public void Restore_MissingSpotsKey_ReadsEmptyLedger()
        {
            // 목록이 null 로 읽히든 빈 목록으로 읽히든 빈 장부다.
            ForageSaveData data = JsonUtility.FromJson<ForageSaveData>(NoKeysJson);
            var ledger = new ForageLedger();
            int skipped = -1;

            Assert.DoesNotThrow(() => skipped = ForageSaveCodec.Restore(data, ledger, AnySpot));

            Assert.AreEqual(0, skipped);
            Assert.AreEqual(0, ledger.Count);

            // 목록이 아예 없는 DTO 도 같다.
            Assert.AreEqual(0, ForageSaveCodec.Restore(new ForageSaveData(null), ledger, AnySpot));
            Assert.AreEqual(0, ledger.Count);
        }

        [Test]
        public void Restore_NullArguments_Throws()
        {
            ForageSaveData data = JsonUtility.FromJson<ForageSaveData>(GoldenForageText);
            var ledger = new ForageLedger();

            Assert.Throws<ArgumentNullException>(() => ForageSaveCodec.Restore(data, null, AnySpot));
            Assert.Throws<ArgumentNullException>(() => ForageSaveCodec.Restore(data, ledger, null));

            Assert.AreEqual(0, ledger.Count);
        }

        private static bool AnySpot(string regionId, Vector2Int cell)
        {
            return true;
        }

        // Village 의 옛 자리 칸만 지금 자리가 아니다.
        private static bool IsNotOldVillageSpot(string regionId, Vector2Int cell)
        {
            return !(regionId == VillageId && cell == new Vector2Int(VillageCellX, VillageCellY));
        }

        // Village 의 옛 자리 칸을 _movedVillageCell 로 옮긴다.
        private bool MoveOldVillageSpot(string regionId, Vector2Int previousCell, out Vector2Int cell)
        {
            cell = _movedVillageCell;
            return regionId == VillageId && previousCell == new Vector2Int(VillageCellX, VillageCellY);
        }

        private static ForageSpotSaveData CreateInvalidEntry(string caseName)
        {
            switch (caseName)
            {
                case "ZeroDay":
                    return new ForageSpotSaveData(FarmId, FarmCellX, FarmCellY, 0);
                case "NegativeDay":
                    return new ForageSpotSaveData(FarmId, FarmCellX, FarmCellY, -2);
                case "EmptyRegionId":
                    return new ForageSpotSaveData(string.Empty, FarmCellX, FarmCellY, ThirdDay);
                case "DuplicateSpot":
                    return new ForageSpotSaveData(VillageId, VillageCellX, VillageCellY, ThirdDay);
                default:
                    throw new ArgumentOutOfRangeException(nameof(caseName), caseName, "모르는 경우");
            }
        }
    }
}
