using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 동작 버튼의 대상 고르기 (M10d S2) 표 시험: 칸의 자리(앞, 앞의 앞, 발밑, 이웃)마다 고를 수 있는 일, 칸 안의 우선순위, 이웃의 거리·우선순위·바라보는 쪽, 고정, 낚시와 먹기, 갈래 잇기.
    /// 대상(Interactable)은 MonoBehaviour 라 만들지 않고 종류(TargetKind)만 준다.
    /// </summary>
    public sealed class ActionPickerTests
    {
        private static readonly Vector2Int Stand = new Vector2Int(5, 5);
        private static readonly Vector2Int Right = Vector2Int.right;
        private const float Stick = 0.3f;

        [Test]
        public void KindOf_FrontCell_FollowsInCellPriority()
        {
            // 대상 > 애완동물 > 채집물 > 밭일 > 드리우기 > 가구.
            ActionFacts all = ActionFacts.Interactable | ActionFacts.Pet | ActionFacts.Forage | ActionFacts.Farm | ActionFacts.Cast | ActionFacts.Decor;
            Assert.AreEqual(ActionKind.Talk, ActionPicker.KindOf(Cell(ActionSlot.Front, all, FarmAction.Till, ActionKind.Talk)));
            Assert.AreEqual(
                ActionKind.Pet, ActionPicker.KindOf(Cell(ActionSlot.Front, all & ~ActionFacts.Interactable & ~ActionFacts.Decor, FarmAction.Till)));
            Assert.AreEqual(ActionKind.Pet, ActionPicker.KindOf(Cell(ActionSlot.Front, all & ~ActionFacts.Interactable, FarmAction.Till, decorTakes: true)));
            Assert.AreEqual(
                ActionKind.Forage, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.Forage | ActionFacts.Farm | ActionFacts.Decor, FarmAction.Till)));
            Assert.AreEqual(ActionKind.Water, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.Farm | ActionFacts.Cast, FarmAction.Water)));
            Assert.AreEqual(ActionKind.Cast, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.Cast | ActionFacts.Decor)));
            Assert.AreEqual(ActionKind.Place, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.Decor)));
            Assert.AreEqual(ActionKind.Take, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.Decor, decorTakes: true)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.None)));
        }

        [Test]
        public void KindOf_FrontPetWithFurnitureHeld_PlacesFirst()
        {
            // G3: 가구를 든 채 애완동물이 선 앞 칸이면 놓기다 (집의 친구는 비키지 않아 그 칸에 가구를 놓을 길이 이것뿐이다). 놓인 조각(깔개) 위의 애완동물은 애완동물이다.
            Assert.AreEqual(ActionKind.Place, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.Pet | ActionFacts.Decor)));
            Assert.AreEqual(ActionKind.Pet, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.Pet | ActionFacts.Decor, decorTakes: true)));
            Assert.AreEqual(ActionKind.Pet, ActionPicker.KindOf(Cell(ActionSlot.Own, ActionFacts.Pet | ActionFacts.Decor)));
            Assert.AreEqual(ActionKind.Pet, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, ActionFacts.Pet | ActionFacts.Decor)));
            Assert.AreEqual(
                ActionKind.Open, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.Interactable | ActionFacts.Pet | ActionFacts.Decor, targetKind: ActionKind.Open)));
        }

        [Test]
        public void KindOf_EachSlot_OnlyPicksItsAllowedWork()
        {
            // 밭일은 앞 칸과 발밑만, 가구와 드리우기는 앞 칸만 (앞의 앞은 드리우기만), 이웃은 대상·애완동물·채집물만.
            Assert.AreEqual(ActionKind.Till, ActionPicker.KindOf(Cell(ActionSlot.Own, ActionFacts.Farm, FarmAction.Till)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, ActionFacts.Farm, FarmAction.Till)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Own, ActionFacts.Decor)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, ActionFacts.Decor)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, ActionFacts.Cast)));
            Assert.AreEqual(ActionKind.Cast, ActionPicker.KindOf(Cell(ActionSlot.Ahead, ActionFacts.Cast)));
            Assert.AreEqual(
                ActionKind.None,
                ActionPicker.KindOf(Cell(ActionSlot.Ahead, ActionFacts.Interactable | ActionFacts.Forage | ActionFacts.Farm, FarmAction.Till, ActionKind.Open)));
            Assert.AreEqual(ActionKind.Open, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Open)));
            Assert.AreEqual(ActionKind.Pet, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, ActionFacts.Pet)));
            Assert.AreEqual(ActionKind.Forage, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, ActionFacts.Forage)));
            Assert.AreEqual(ActionKind.Talk, ActionPicker.KindOf(Cell(ActionSlot.Own, ActionFacts.Interactable, targetKind: ActionKind.Talk)));
        }

        [Test]
        public void KindOf_Companion_OnlyFrontOrOwnNotNeighbor()
        {
            // M10d R1: 함께 다니는 것은 늘 곁에 있어 이웃 물러서기로 고르면 이웃을 독차지한다. 마주 보거나 발밑일 때만 애완동물이다.
            ActionFacts companion = ActionFacts.Pet | ActionFacts.Companion;
            Assert.AreEqual(ActionKind.Pet, ActionPicker.KindOf(Cell(ActionSlot.Front, companion)));
            Assert.AreEqual(ActionKind.Pet, ActionPicker.KindOf(Cell(ActionSlot.Own, companion)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, companion)));
            Assert.AreEqual(ActionKind.Forage, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, companion | ActionFacts.Forage)), "동반이 선 이웃의 채집물은 그대로 고른다");

            // 야생·집의 친구(동반 아님)는 이웃에서도 고른다.
            Assert.AreEqual(ActionKind.Pet, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, ActionFacts.Pet)));
        }

        [Test]
        public void Pick_CompanionBesideWithDishOrNothing_EatsOrNothing()
        {
            // 동반이 이웃에 있어도 요리를 들면 먹기, 빈손이면 할 일 없음 (전에는 이웃의 동반이 늘 이겼다).
            ActionCell[] cells =
            {
                Empty(ActionSlot.Front), Empty(ActionSlot.Own),
                Cell(ActionSlot.Neighbor, ActionFacts.Pet | ActionFacts.Companion, cell: Stand + Vector2Int.down, distanceSqr: 1f),
            };
            Assert.AreEqual(ActionKind.Eat, ActionPicker.Pick(cells, cells.Length, false, false, true, ActionOffer.None, Stick).Kind);
            Assert.IsFalse(ActionPicker.Pick(cells, cells.Length, false, false, false, ActionOffer.None, Stick).HasAction);

            // 마주 보면 애완동물이다.
            cells[0] = Cell(ActionSlot.Front, ActionFacts.Pet | ActionFacts.Companion);
            Assert.AreEqual(ActionKind.Pet, ActionPicker.Pick(cells, cells.Length, false, false, true, ActionOffer.None, Stick).Kind);
        }

        [Test]
        public void Pick_CompanionOfferedAfterWait_IsLastOfAll()
        {
            // M11b S15 "멈추면 대상": 멈춰 서서 기다린 뒤에도(offersCompanion) 이웃의 동반은 맨 마지막이다. 어느 자리든 다른 할 일이 하나라도 있으면 그것이다.
            Vector2Int back = Stand + Vector2Int.left;
            ActionCell companion = Cell(ActionSlot.Neighbor, ActionFacts.Pet | ActionFacts.Companion, cell: back, distanceSqr: 0.5f);
            Vector2Int side = Stand + Vector2Int.up;
            var others = new (ActionKind Kind, ActionCell Cell)[]
            {
                (ActionKind.Till, Cell(ActionSlot.Front, ActionFacts.Farm, FarmAction.Till)),
                (ActionKind.Water, Cell(ActionSlot.Own, ActionFacts.Farm, FarmAction.Water, cell: Stand)),
                (ActionKind.Place, Cell(ActionSlot.Front, ActionFacts.Decor)),
                (ActionKind.Take, Cell(ActionSlot.Front, ActionFacts.Decor, decorTakes: true)),
                (ActionKind.Cast, Cell(ActionSlot.Ahead, ActionFacts.Cast, cell: Stand + Right * 2)),
                (ActionKind.Load, Cell(ActionSlot.Front, ActionFacts.Interactable, targetKind: ActionKind.Load)),
                (ActionKind.Talk, Cell(ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Talk, cell: side, distanceSqr: 2f)),
                (ActionKind.Open, Cell(ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Open, cell: side, distanceSqr: 2f)),
                (ActionKind.Collect, Cell(ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Collect, cell: side, distanceSqr: 2f)),
                (ActionKind.Forage, Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: side, distanceSqr: 2f)),
                (ActionKind.Pet, Cell(ActionSlot.Neighbor, ActionFacts.Pet, cell: side, distanceSqr: 2f)),
            };
            foreach ((ActionKind kind, ActionCell other) in others)
            {
                AssertOffer(kind, other.Cell, PickStanding(false, companion, other));
                AssertOffer(kind, other.Cell, PickStanding(true, other, companion));
            }

            // 든 요리(먹기)와 낚시도 먼저다.
            ActionOffer eat = PickStanding(true, companion);
            Assert.AreEqual(ActionKind.Eat, eat.Kind, "요리를 들었으면 먹기다");
            Assert.AreEqual(ActionSlot.Self, eat.Slot);
            ActionCell[] only = { companion };
            Assert.AreEqual(ActionKind.Reel, ActionPicker.Pick(only, 1, true, false, false, ActionOffer.None, Stick, true).Kind, "낚시 중이면 당기기다");

            // 아무것도 없으면 동반이다. 기다리지 않았으면(끄면) 할 일이 없다.
            ActionOffer last = PickStanding(false, Empty(ActionSlot.Front), Empty(ActionSlot.Own), companion);
            AssertOffer(ActionKind.Pet, back, last);
            Assert.AreEqual(ActionSlot.Companion, last.Slot);
            Assert.IsFalse(Pick(companion).HasAction, "기다리지 않았는데 이웃의 동반을 골랐다");

            // 올라온 다음 프레임에 걷거나 다른 일이 생기면 붙들지 않는다.
            Assert.IsFalse(ActionPicker.Pick(only, 1, false, false, false, last, Stick).HasAction, "걷기 시작했는데 동반을 붙들었다");
            ActionCell forage = Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: side, distanceSqr: 2f);
            ActionCell[] both = { companion, forage };
            AssertOffer(ActionKind.Forage, side, ActionPicker.Pick(both, both.Length, false, false, false, last, Stick, true));
        }

        [Test]
        public void KindOf_CompanionSlot_OnlyTheCompanion()
        {
            // 누른 프레임의 다시 묻기가 보는 규칙: 그 칸에 동반이 그대로 있을 때만 같은 일이다.
            Vector2Int back = Stand + Vector2Int.left;
            ActionFacts companion = ActionFacts.Pet | ActionFacts.Companion;
            var offer = new ActionOffer(ActionKind.Pet, back, ActionSlot.Companion, null);
            Assert.IsTrue(ActionPicker.IsStillOffered(offer, Cell(ActionSlot.Companion, companion, cell: back)));
            Assert.IsFalse(ActionPicker.IsStillOffered(offer, Cell(ActionSlot.Companion, ActionFacts.None, cell: back)), "동반이 떠났다");
            Assert.IsFalse(ActionPicker.IsStillOffered(offer, Cell(ActionSlot.Companion, ActionFacts.Pet, cell: back)), "동반이 아닌 애완동물이다");
            Assert.AreEqual(
                ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Companion, ActionFacts.Farm | ActionFacts.Forage | ActionFacts.Decor, FarmAction.Till)));
        }

        [Test]
        public void KindOf_ShippingBin_OnlyWhenFacingIt()
        {
            // M10d R1: 출하는 가방의 수확물을 확인 없이 내보낸다. 상자를 마주 볼 때(앞 칸)만이다.
            ActionFacts bin = ActionFacts.Interactable;
            Assert.AreEqual(ActionKind.Ship, ActionPicker.KindOf(Cell(ActionSlot.Front, bin, targetKind: ActionKind.Ship)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, bin, targetKind: ActionKind.Ship)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Own, bin, targetKind: ActionKind.Ship)));

            // 대각선에서만 닿는 자리여도 앞 칸이 아니면 출하가 아니다.
            ActionCell cornered = Cell(
                ActionSlot.Neighbor, bin, targetKind: ActionKind.Ship, cell: Stand + new Vector2Int(1, 1), facingDot: 1, onlyDiagonal: true);
            Assert.IsFalse(Pick(Empty(ActionSlot.Front), cornered).HasAction);
        }

        [Test]
        public void KindOf_StationLoad_OnlyWhenFacingIt()
        {
            // M11b S11: 넣기는 가방의 재료를 확인 없이 쓴다. 출하와 같이 설비를 마주 볼 때(앞 칸)만이다.
            ActionFacts station = ActionFacts.Interactable;
            Assert.AreEqual(ActionKind.Load, ActionPicker.KindOf(Cell(ActionSlot.Front, station, targetKind: ActionKind.Load)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, station, targetKind: ActionKind.Load)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Own, station, targetKind: ActionKind.Load)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Ahead, station, targetKind: ActionKind.Load)));

            // 대각선으로 스치는 것만으로는 (이웃 칸의 설비) 아무것도 뜨지 않는다. 마주 보면 넣기가 뜬다.
            ActionCell diagonal = Cell(
                ActionSlot.Neighbor, station, targetKind: ActionKind.Load, cell: Stand + Vector2Int.up + Vector2Int.left, distanceSqr: 2f);
            Assert.IsFalse(Pick(Empty(ActionSlot.Front), diagonal).HasAction);
            ActionCell faced = Cell(ActionSlot.Front, station, targetKind: ActionKind.Load, cell: Stand + Right);
            AssertOffer(ActionKind.Load, Stand + Right, Pick(faced));
        }

        [Test]
        public void KindOf_StationLoadBeside_IsTurnNotLoad()
        {
            // S18 (ux1): 가로·세로로 맞닿은 이웃의 설비에 넣을 칸이 있으면 돌아서기다. 넣기가 아니라서 재료를 쓰지 않는다.
            ActionFacts station = ActionFacts.Interactable | ActionFacts.Station;
            ActionCell beside = Cell(
                ActionSlot.Neighbor, station, targetKind: ActionKind.Load, cell: Stand + Vector2Int.up, distanceSqr: 1f, isBeside: true);
            Assert.AreEqual(ActionKind.Turn, ActionPicker.KindOf(beside));

            // 대각선의 이웃, 발밑, 앞의 앞은 돌아서도 앞 칸이 되지 않는다.
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, station, targetKind: ActionKind.Load)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Own, station, targetKind: ActionKind.Load, isBeside: true)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Ahead, station, targetKind: ActionKind.Load, isBeside: true)));

            // 다 된 것이 있는 설비의 꺼내기는 곁에서도 제 일 그대로다. 칸이 전부 익는 중인 설비 (들여다보기) 는 곁에서 아무것도 뜨지 않는다:
            // 돌아서도 넣을 수 없으니 돌아서기도 아니다.
            Assert.AreEqual(
                ActionKind.Collect,
                ActionPicker.KindOf(Cell(ActionSlot.Neighbor, station, targetKind: ActionKind.Collect, isBeside: true)));
            Assert.AreEqual(
                ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, station, targetKind: ActionKind.Open, isBeside: true)));

            // 출하 상자는 곁에 있어도 돌아서기가 없다 (넣기만의 길이다).
            Assert.AreEqual(
                ActionKind.None,
                ActionPicker.KindOf(Cell(ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Ship, isBeside: true)));
        }

        [Test]
        public void Pick_Turn_OnlyWhenThereIsNothingElse()
        {
            ActionFacts station = ActionFacts.Interactable | ActionFacts.Station;
            Vector2Int up = Stand + Vector2Int.up;
            ActionCell beside = Cell(ActionSlot.Neighbor, station, targetKind: ActionKind.Load, cell: up, distanceSqr: 1f, isBeside: true);

            // 다른 할 일이 없으면 돌아서기고, 옅은 제안이다.
            ActionOffer turn = Pick(Empty(ActionSlot.Front), Empty(ActionSlot.Own, Stand), beside);
            AssertOffer(ActionKind.Turn, up, turn);
            Assert.AreEqual(ActionSlot.Neighbor, turn.Slot);
            Assert.IsTrue(turn.IsSoft, "돌아서기가 보통 제안의 진하기다");

            // 어느 자리든 다른 할 일이 하나라도 있으면 그것이다. 더 먼 이웃이어도, 든 요리의 먹기여도.
            Vector2Int far = Stand + Vector2Int.down + Vector2Int.left;
            ActionCell forage = Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: far, distanceSqr: 2f);
            AssertOffer(ActionKind.Forage, far, Pick(beside, forage));
            ActionCell soil = Cell(ActionSlot.Front, ActionFacts.Farm, FarmAction.Till);
            AssertOffer(ActionKind.Till, Stand + Right, Pick(soil, beside));
            ActionCell[] cells = { Empty(ActionSlot.Front), beside };
            Assert.AreEqual(ActionKind.Eat, ActionPicker.Pick(cells, cells.Length, false, false, true, ActionOffer.None, Stick).Kind);

            // 지난번에 보인 돌아서기를 붙들지 않는다 (다른 일이 생기면 바로 그 일이다).
            ActionCell[] both = { beside, forage };
            AssertOffer(ActionKind.Forage, far, ActionPicker.Pick(both, both.Length, false, false, false, turn, Stick));

            // 설비 둘 사이에 서면 가까운 쪽이다.
            ActionCell nearer = Cell(
                ActionSlot.Neighbor, station, targetKind: ActionKind.Load, cell: Stand + Vector2Int.left, distanceSqr: 0.6f, isBeside: true);
            AssertOffer(ActionKind.Turn, Stand + Vector2Int.left, Pick(beside, nearer));

            // 보통 제안은 옅지 않다.
            Assert.IsFalse(Pick(soil).IsSoft);
            Assert.IsFalse(ActionOffer.None.IsSoft);
        }

        [Test]
        public void Pick_TurnWhileWalking_IsNotOffered()
        {
            // S18 재리뷰: 돌아서기는 먹기처럼 멈춰 선 자리의 일이다. 걷는 동안 (isStanding 이 꺼진다) 에는 곁의 설비가 있어도 뜨지 않는다.
            ActionFacts station = ActionFacts.Interactable | ActionFacts.Station;
            Vector2Int up = Stand + Vector2Int.up;
            ActionCell[] cells =
            {
                Empty(ActionSlot.Front),
                Cell(ActionSlot.Neighbor, station, targetKind: ActionKind.Load, cell: up, distanceSqr: 1f, isBeside: true),
            };
            AssertOffer(ActionKind.Turn, up, ActionPicker.Pick(cells, cells.Length, false, false, false, ActionOffer.None, Stick));
            Assert.IsFalse(
                ActionPicker.Pick(cells, cells.Length, false, false, false, ActionOffer.None, Stick, false, false).HasAction,
                "걷는 동안 돌아서기가 떴다");

            // 걷는 동안에도 다른 일은 그대로다 (마주 본 설비의 넣기, 곁의 설비의 꺼내기).
            ActionCell[] facing = { Cell(ActionSlot.Front, station, targetKind: ActionKind.Load) };
            Assert.AreEqual(
                ActionKind.Load, ActionPicker.Pick(facing, facing.Length, false, false, false, ActionOffer.None, Stick, false, false).Kind);
            ActionCell[] ready =
            {
                Empty(ActionSlot.Front),
                Cell(ActionSlot.Neighbor, station, targetKind: ActionKind.Collect, cell: up, distanceSqr: 1f, isBeside: true),
            };
            Assert.AreEqual(
                ActionKind.Collect, ActionPicker.Pick(ready, ready.Length, false, false, false, ActionOffer.None, Stick, false, false).Kind);
        }

        [Test]
        public void KindOf_SeedSpot_OnlyInFrontOrUnderfootWithoutOtherWork()
        {
            Assert.AreEqual(ActionKind.PickSeed, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.SeedSpot)));
            Assert.AreEqual(ActionKind.PickSeed, ActionPicker.KindOf(Cell(ActionSlot.Own, ActionFacts.SeedSpot)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, ActionFacts.SeedSpot)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Ahead, ActionFacts.SeedSpot)));

            // 같은 칸에 다른 일이 있으면 그 일이다.
            Assert.AreEqual(ActionKind.Pet, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.SeedSpot | ActionFacts.Pet)));
            Assert.AreEqual(ActionKind.Forage, ActionPicker.KindOf(Cell(ActionSlot.Own, ActionFacts.SeedSpot | ActionFacts.Forage)));
            Assert.AreEqual(ActionKind.Place, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.SeedSpot | ActionFacts.Decor)));
        }

        [Test]
        public void Pick_SeedSpot_OnlyWhenThereIsNothingElse()
        {
            // M10f S1: 있는 제안의 순서를 바꾸지 않는다. 씨앗 고르기는 먹기와 돌아서기보다도 뒤다.
            ActionCell front = Cell(ActionSlot.Front, ActionFacts.SeedSpot);
            ActionCell own = Cell(ActionSlot.Own, ActionFacts.SeedSpot, cell: Stand);
            ActionOffer pick = Pick(front, own);
            AssertOffer(ActionKind.PickSeed, Stand + Right, pick);
            Assert.IsFalse(pick.IsSoft, "씨앗 고르기가 꺼진 버튼처럼 옅다");
            Assert.IsTrue(ActionPicker.IsStillOffered(pick, front), "보인 씨앗 고르기를 누르지 못한다");
            Assert.IsFalse(
                ActionPicker.IsStillOffered(pick, Cell(ActionSlot.Front, ActionFacts.Farm, FarmAction.Plant)), "씨앗 고르기로 보인 누름이 심기를 한다");
            AssertOffer(ActionKind.PickSeed, Stand, Pick(Empty(ActionSlot.Front), own));

            Vector2Int far = Stand + Vector2Int.down + Vector2Int.left;
            AssertOffer(
                ActionKind.Forage, far, Pick(front, own, Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: far, distanceSqr: 2f)));
            AssertOffer(
                ActionKind.Water, Stand, Pick(front, Cell(ActionSlot.Own, ActionFacts.Farm, FarmAction.Water, cell: Stand)));
            Vector2Int ahead = Stand + Right + Right;
            AssertOffer(ActionKind.Cast, ahead, Pick(front, Cell(ActionSlot.Ahead, ActionFacts.Cast, cell: ahead)));
            Assert.AreEqual(ActionKind.Eat, PickStanding(true, front, own).Kind, "든 요리의 먹기를 가렸다");
            Vector2Int up = Stand + Vector2Int.up;
            ActionCell station = Cell(
                ActionSlot.Neighbor, ActionFacts.Interactable | ActionFacts.Station, targetKind: ActionKind.Load, cell: up, isBeside: true);
            AssertOffer(ActionKind.Turn, up, Pick(front, own, station));
        }

        [Test]
        public void Pick_SeedSpot_ComesBeforeCompanionAndNotWhileWalking()
        {
            // 동반은 늘 맨 마지막이다: 씨앗을 고르려는 손 밑에서 버튼이 하트로 바뀌지 않는다.
            ActionCell front = Cell(ActionSlot.Front, ActionFacts.SeedSpot);
            ActionCell companion = Cell(
                ActionSlot.Neighbor, ActionFacts.Pet | ActionFacts.Companion, cell: Stand + Vector2Int.left);
            AssertOffer(ActionKind.PickSeed, Stand + Right, PickStanding(false, front, companion));

            // 먹기가 빠지는 걷는 동안에는 뜨지 않는다. 뜨면 멈추는 순간 먹기로 바뀐다.
            ActionCell[] cells = { front };
            Assert.IsFalse(
                ActionPicker.Pick(cells, cells.Length, false, false, false, ActionOffer.None, Stick, false, false).HasAction,
                "걷는 동안 씨앗 고르기가 떴다");
        }

        [Test]
        public void KindOf_RodSpot_OnlyAheadOfTheFace()
        {
            Assert.AreEqual(ActionKind.HoldRod, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.RodSpot)));
            Assert.AreEqual(ActionKind.HoldRod, ActionPicker.KindOf(Cell(ActionSlot.Ahead, ActionFacts.RodSpot)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Own, ActionFacts.RodSpot)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, ActionFacts.RodSpot)));
            Assert.AreEqual(ActionKind.Cast, ActionPicker.KindOf(Cell(ActionSlot.Ahead, ActionFacts.RodSpot | ActionFacts.Cast)));
        }

        [Test]
        public void Pick_RodSpot_IsSoftAndOnlyWhenStandingWithNothingElse()
        {
            ActionCell water = Cell(ActionSlot.Front, ActionFacts.RodSpot);
            ActionOffer pick = PickStanding(false, water);
            AssertOffer(ActionKind.HoldRod, Stand + Right, pick);
            Assert.IsTrue(pick.IsSoft, "물가를 볼 때마다 할 일처럼 또렷하다");
            ActionCell[] cells = { water };
            Assert.IsFalse(
                ActionPicker.Pick(cells, cells.Length, false, false, false, ActionOffer.None, Stick, false, false).HasAction, "걷는 동안 떴다");

            Vector2Int far = Stand + Vector2Int.down + Vector2Int.left;
            AssertOffer(ActionKind.Forage, far, Pick(water, Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: far, distanceSqr: 2f)));
            Assert.AreEqual(ActionKind.Eat, PickStanding(true, water).Kind, "든 요리의 먹기를 가렸다");
            Vector2Int ahead = Stand + Right + Right;
            AssertOffer(
                ActionKind.PickSeed, Stand + Right,
                PickStanding(false, Cell(ActionSlot.Front, ActionFacts.SeedSpot), Cell(ActionSlot.Ahead, ActionFacts.RodSpot, cell: ahead)));
        }

        [Test]
        public void KindOf_StationOpen_OnlyWhenFacingIt()
        {
            // S18 재리뷰: 칸이 전부 익는 중인 설비의 들여다보기 (Open) 는 넣기처럼 마주 볼 때(앞 칸)만이다.
            ActionFacts station = ActionFacts.Interactable | ActionFacts.Station;
            Assert.AreEqual(ActionKind.Open, ActionPicker.KindOf(Cell(ActionSlot.Front, station, targetKind: ActionKind.Open)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, station, targetKind: ActionKind.Open)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Own, station, targetKind: ActionKind.Open)));
            Assert.AreEqual(ActionKind.None, ActionPicker.KindOf(Cell(ActionSlot.Ahead, station, targetKind: ActionKind.Open)));

            // 대각선에서만 닿는 자리여도 앞 칸이 아니면 뜨지 않는다.
            ActionCell cornered = Cell(
                ActionSlot.Neighbor, station, targetKind: ActionKind.Open, cell: Stand + new Vector2Int(1, 1), facingDot: 1, onlyDiagonal: true);
            Assert.IsFalse(Pick(Empty(ActionSlot.Front), cornered).HasAction);

            // 설비가 아닌 대상의 열기 (게시판, 책장, 가게) 는 그대로 곁에서도 고른다.
            Assert.AreEqual(
                ActionKind.Open, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Open)));
        }

        [Test]
        public void Pick_BetweenARipeningStationAndAReadyOne_CollectWins()
        {
            // 두 설비 사이 칸에 서서 어느 쪽도 마주 보지 않는다: 왼쪽은 칸이 전부 익는 중 (들여다보기), 오른쪽은 다 된 것이 있다 (꺼내기).
            // 거리도 순위 (시설) 도 바라보는 쪽도 같아 먼저 본 칸이 이기던 자리다. 들여다보기가 먼저 보여도, 바라보는 쪽이어도 꺼내기다.
            ActionFacts station = ActionFacts.Interactable | ActionFacts.Station;
            Vector2Int left = Stand + Vector2Int.left;
            Vector2Int right = Stand + Vector2Int.right;
            ActionCell ripening = Cell(
                ActionSlot.Neighbor, station, targetKind: ActionKind.Open, cell: left, distanceSqr: 1f, isBeside: true);
            ActionCell ready = Cell(
                ActionSlot.Neighbor, station, targetKind: ActionKind.Collect, cell: right, distanceSqr: 1f, isBeside: true);
            ActionCell front = Empty(ActionSlot.Front, Stand + Vector2Int.up);
            AssertOffer(ActionKind.Collect, right, Pick(front, ripening, ready));
            AssertOffer(ActionKind.Collect, right, Pick(front, ready, ripening));

            ActionCell ripeningFaced = Cell(
                ActionSlot.Neighbor, station, targetKind: ActionKind.Open, cell: left, distanceSqr: 0.5f, facingDot: 1, isBeside: true);
            AssertOffer(ActionKind.Collect, right, Pick(front, ripeningFaced, ready));

            // 익는 설비를 마주 보면 그 들여다보기다 (앞 칸이 이웃보다 먼저다).
            ActionCell ripeningFront = Cell(ActionSlot.Front, station, targetKind: ActionKind.Open, cell: left);
            AssertOffer(ActionKind.Open, left, Pick(ripeningFront, ready));
        }

        [Test]
        public void Pick_StationBeside_NeverOffersTheCompanion()
        {
            // S18 (ux1): 설비 곁에서 멈춘 손이 든 수확물을 동반에게 먹이지 않게, 설비가 앞이나 가로·세로 곁에 있는 동안 "멈추면 대상"을 올리지 않는다.
            // 그 설비에 지금 할 일이 없어도 (방금 꺼내 넣기가 잠깐 막힌 사이처럼) 마찬가지다.
            ActionCell companion = Cell(
                ActionSlot.Neighbor, ActionFacts.Pet | ActionFacts.Companion, cell: Stand + Vector2Int.left, distanceSqr: 0.5f, isBeside: true);
            ActionCell idleBeside = Cell(ActionSlot.Neighbor, ActionFacts.Station, cell: Stand + Vector2Int.up, distanceSqr: 1f, isBeside: true);
            ActionCell idleFront = Cell(ActionSlot.Front, ActionFacts.Station);
            Assert.IsFalse(PickStanding(false, Empty(ActionSlot.Front), companion, idleBeside).HasAction, "곁의 설비 옆에서 동반이 올라왔다");
            Assert.IsFalse(PickStanding(false, idleFront, companion).HasAction, "마주 본 설비 앞에서 동반이 올라왔다");

            // 대각선의 설비는 곁이 아니다: 동반이 올라온다.
            ActionCell idleDiagonal = Cell(
                ActionSlot.Neighbor, ActionFacts.Station, cell: Stand + Vector2Int.up + Vector2Int.right, distanceSqr: 2f);
            ActionOffer offered = PickStanding(false, Empty(ActionSlot.Front), companion, idleDiagonal);
            Assert.AreEqual(ActionSlot.Companion, offered.Slot, "대각선의 설비가 동반을 막았다");
            Assert.IsTrue(offered.IsSoft, "멈춰서 뜬 동반이 보통 제안의 진하기다");
        }

        [Test]
        public void KindOf_StationCollect_FromAnyTouchingSlot()
        {
            // 다 된 것을 꺼내는 것은 얻기만 한다 (산출물 줍기와 같은 종류). 마주 보지 않아도 곁에서 된다.
            ActionFacts station = ActionFacts.Interactable;
            Assert.AreEqual(ActionKind.Collect, ActionPicker.KindOf(Cell(ActionSlot.Front, station, targetKind: ActionKind.Collect)));
            Assert.AreEqual(ActionKind.Collect, ActionPicker.KindOf(Cell(ActionSlot.Neighbor, station, targetKind: ActionKind.Collect)));

            ActionCell beside = Cell(ActionSlot.Neighbor, station, targetKind: ActionKind.Collect, cell: Stand + Vector2Int.up, distanceSqr: 1f);
            AssertOffer(ActionKind.Collect, Stand + Vector2Int.up, Pick(Empty(ActionSlot.Front), beside));
        }

        [Test]
        public void KindOf_FarmFactWithoutAction_FallsThrough()
        {
            Assert.AreEqual(ActionKind.Cast, ActionPicker.KindOf(Cell(ActionSlot.Front, ActionFacts.Farm | ActionFacts.Cast, FarmAction.None)));
        }

        [Test]
        public void Pick_SlotOrder_FrontThenAheadThenOwnThenNeighbor()
        {
            ActionCell front = Cell(ActionSlot.Front, ActionFacts.Farm, FarmAction.Till, cell: Stand + Right);
            ActionCell ahead = Cell(ActionSlot.Ahead, ActionFacts.Cast, cell: Stand + Right * 2);
            ActionCell own = Cell(ActionSlot.Own, ActionFacts.Forage, cell: Stand);
            ActionCell neighbor = Cell(ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Talk, cell: Stand + Vector2Int.up);

            AssertOffer(ActionKind.Till, Stand + Right, Pick(front, ahead, own, neighbor));
            AssertOffer(ActionKind.Cast, Stand + Right * 2, Pick(Empty(ActionSlot.Front), ahead, own, neighbor));
            AssertOffer(ActionKind.Forage, Stand, Pick(Empty(ActionSlot.Front), Empty(ActionSlot.Ahead), own, neighbor));
            AssertOffer(
                ActionKind.Talk, Stand + Vector2Int.up, Pick(Empty(ActionSlot.Front), Empty(ActionSlot.Ahead), Empty(ActionSlot.Own), neighbor));
        }

        [Test]
        public void Pick_Fishing_ReelsWhateverIsAround()
        {
            ActionCell front = Cell(ActionSlot.Front, ActionFacts.Interactable, targetKind: ActionKind.Talk);
            ActionCell[] cells = { front };
            Assert.AreEqual(ActionKind.Reel, ActionPicker.Pick(cells, 1, true, false, true, ActionOffer.None, Stick).Kind);
            ActionOffer biting = ActionPicker.Pick(cells, 1, true, true, false, ActionOffer.None, Stick);
            Assert.AreEqual(ActionKind.ReelBite, biting.Kind);
            Assert.AreEqual(ActionSlot.Self, biting.Slot);
        }

        [Test]
        public void Pick_NothingAroundButDish_Eats()
        {
            ActionCell[] cells = { Empty(ActionSlot.Front), Empty(ActionSlot.Own), Cell(ActionSlot.Neighbor, ActionFacts.Farm, FarmAction.Water) };
            ActionOffer offer = ActionPicker.Pick(cells, cells.Length, false, false, true, ActionOffer.None, Stick);
            Assert.AreEqual(ActionKind.Eat, offer.Kind);
            Assert.AreEqual(ActionSlot.Self, offer.Slot);
            Assert.IsFalse(ActionPicker.Pick(cells, cells.Length, false, false, false, ActionOffer.None, Stick).HasAction, "요리가 없으면 할 일이 없다");
        }

        [Test]
        public void Pick_ResidentNearbyWithDish_TalksBeforeEating()
        {
            // 들고 있는 요리를 주고 싶을 수 있다: 선물은 대사 창의 주기 버튼이라 말걸기가 먼저다.
            ActionCell[] cells = { Empty(ActionSlot.Front), Cell(ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Talk) };
            Assert.AreEqual(ActionKind.Talk, ActionPicker.Pick(cells, cells.Length, false, false, true, ActionOffer.None, Stick).Kind);
        }

        [Test]
        public void Pick_SettledTarget_YieldsToEveryCellWithWork_AndIsSoft()
        {
            // M11c S22: 오늘 손길을 받은 목장 동물은 앞에 있어도 이웃의 안 돌본 동물·산출물·발밑의 밭일에 자리를 내준다.
            ActionFacts settled = ActionFacts.Interactable | ActionFacts.Settled;
            Vector2Int side = Stand + Vector2Int.down;
            ActionCell front = Cell(ActionSlot.Front, settled, targetKind: ActionKind.Animal);
            AssertOffer(
                ActionKind.Animal, side,
                Pick(front, Cell(ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Animal, cell: side, distanceSqr: 2f)));
            AssertOffer(
                ActionKind.Collect, side,
                Pick(front, Cell(ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Collect, cell: side, distanceSqr: 2f)));
            AssertOffer(ActionKind.Till, Stand, Pick(front, Cell(ActionSlot.Own, ActionFacts.Farm, FarmAction.Till, cell: Stand)));

            // 할 일이 있는 것은 옅지 않고, 이것만 남으면 옅게 잡힌다. 앞 칸이 이웃보다 먼저다.
            Assert.IsFalse(Pick(Cell(ActionSlot.Front, ActionFacts.Interactable, targetKind: ActionKind.Animal)).IsSoft);
            ActionOffer alone = Pick(Cell(ActionSlot.Neighbor, settled, targetKind: ActionKind.Animal, cell: side), front);
            AssertOffer(ActionKind.Animal, Stand + Right, alone);
            Assert.IsTrue(alone.IsSoft, "할 일이 남지 않은 대상의 제안이 옅지 않다");
            Assert.IsTrue(Pick(Cell(ActionSlot.Neighbor, settled, targetKind: ActionKind.Animal, cell: side)).IsSoft);
        }

        [Test]
        public void Pick_SettledTarget_ComesBeforeEatingTurningAndTheCompanion()
        {
            // 동물을 쓰다듬은 손이 한 번 더 눌러도 든 요리를 먹지 않고, 멈춰 서 있어도 동반이 가로채지 않는다.
            ActionCell front = Cell(ActionSlot.Front, ActionFacts.Interactable | ActionFacts.Settled, targetKind: ActionKind.Animal);
            ActionCell companion = Cell(ActionSlot.Neighbor, ActionFacts.Pet | ActionFacts.Companion, cell: Stand + Vector2Int.down);
            AssertOffer(ActionKind.Animal, Stand + Right, PickStanding(true, front, companion));
            AssertOffer(ActionKind.Animal, Stand + Right, PickStanding(false, front, companion));
        }

        [Test]
        public void Pick_SettledCornerTarget_DoesNotBeatTheFrontDecor()
        {
            // 대각선에서만 닿는 대상이 앞 칸의 가구를 이기는 것은 할 일이 있을 때뿐이다.
            ActionCell decor = Cell(ActionSlot.Front, ActionFacts.Decor);
            Vector2Int corner = Stand + Vector2Int.one;
            Assert.AreEqual(
                ActionKind.Animal,
                Pick(decor, Cell(ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Animal, cell: corner, facingDot: 1, onlyDiagonal: true)).Kind);
            Assert.AreEqual(
                ActionKind.Place,
                Pick(decor, Cell(
                    ActionSlot.Neighbor, ActionFacts.Interactable | ActionFacts.Settled, targetKind: ActionKind.Animal, cell: corner, facingDot: 1,
                    onlyDiagonal: true)).Kind);
        }

        [Test]
        public void Pick_Neighbors_NearestThenRankThenFacing()
        {
            ActionCell farForage = Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: new Vector2Int(4, 4), distanceSqr: 2f);
            ActionCell nearPet = Cell(ActionSlot.Neighbor, ActionFacts.Pet, cell: new Vector2Int(5, 4), distanceSqr: 1f);
            ActionCell nearFacility = Cell(
                ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Open, cell: new Vector2Int(4, 5), distanceSqr: 1f);
            ActionCell nearResident = Cell(
                ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Talk, cell: new Vector2Int(5, 6), distanceSqr: 1f);

            AssertOffer(ActionKind.Pet, nearPet.Cell, Pick(farForage, nearPet));
            AssertOffer(ActionKind.Open, nearFacility.Cell, Pick(farForage, nearPet, nearFacility));
            AssertOffer(ActionKind.Talk, nearResident.Cell, Pick(nearFacility, nearPet, nearResident, farForage));

            // 거리와 종류가 같으면 바라보는 쪽.
            ActionCell behind = Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: new Vector2Int(4, 5), distanceSqr: 1f, facingDot: -1);
            ActionCell side = Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: new Vector2Int(5, 6), distanceSqr: 1f, facingDot: 0);
            AssertOffer(ActionKind.Forage, side.Cell, Pick(behind, side));
            AssertOffer(ActionKind.Forage, side.Cell, Pick(side, behind));
        }

        [Test]
        public void Pick_PreviousNeighborStillThere_StaysUntilAnotherIsClearlyCloser()
        {
            ActionCell first = Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: new Vector2Int(4, 4), distanceSqr: 1f);
            ActionCell second = Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: new Vector2Int(6, 4), distanceSqr: 1.2f);
            ActionOffer chosen = Pick(first, second);
            AssertOffer(ActionKind.Forage, first.Cell, chosen);

            // 고양이가 걸어 둘째가 조금 더 가까워졌다 (여유 안). 첫째가 그대로면 바꾸지 않는다 (깜빡임 없음).
            ActionCell firstNow = Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: first.Cell, distanceSqr: 1.2f);
            ActionCell secondNow = Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: second.Cell, distanceSqr: 0.9f);
            ActionCell[] now = { firstNow, secondNow };
            AssertOffer(ActionKind.Forage, first.Cell, ActionPicker.Pick(now, now.Length, false, false, false, chosen, Stick));

            // 여유보다 더 가까워지면 (대각 1.41 과 바로 옆 1) 가까운 쪽이다.
            ActionCell firstFar = Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: first.Cell, distanceSqr: 2f);
            ActionCell secondNear = Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: second.Cell, distanceSqr: 1f);
            ActionCell[] moved = { firstFar, secondNear };
            AssertOffer(ActionKind.Forage, second.Cell, ActionPicker.Pick(moved, moved.Length, false, false, false, chosen, Stick));

            // 첫째가 사라지면 둘째로.
            ActionCell[] gone = { Empty(ActionSlot.Neighbor, first.Cell), secondNow };
            AssertOffer(ActionKind.Forage, second.Cell, ActionPicker.Pick(gone, gone.Length, false, false, false, chosen, Stick));

            // 앞 칸에 할 일이 생기면 고정보다 앞 칸이다.
            ActionCell[] withFront = { Cell(ActionSlot.Front, ActionFacts.Farm, FarmAction.Harvest, cell: Stand + Right), firstNow, secondNow };
            AssertOffer(ActionKind.Harvest, Stand + Right, ActionPicker.Pick(withFront, withFront.Length, false, false, false, chosen, Stick));
        }

        [Test]
        public void Pick_CorneredTargetOnFacingDiagonal_BeatsFrontDecorAndCloserNeighbors()
        {
            // G5: 책장(4,6)의 앞 칸(4,5)에 가구를 놓았다. 대각선 (5,5) 에서 왼쪽을 보면 앞 칸은 놓인 가구, 바로 위는 게시판(더 가깝다), 왼쪽 위가 책장이다.
            // 책장은 대각선에서만 닿으므로 바라보는 쪽에 있으면 앞 칸처럼 친다: 가구 거두기와 더 가까운 게시판보다 먼저다.
            ActionCell chairFront = Cell(ActionSlot.Front, ActionFacts.Decor, decorTakes: true, cell: new Vector2Int(4, 5));
            ActionCell boardAbove = Cell(
                ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Open, cell: new Vector2Int(5, 6), distanceSqr: 1f, facingDot: 0);
            ActionCell shelfFacing = Cell(
                ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Open, cell: new Vector2Int(4, 6), distanceSqr: 2f, facingDot: 1,
                onlyDiagonal: true);
            AssertOffer(ActionKind.Open, shelfFacing.Cell, Pick(chairFront, boardAbove, shelfFacing));
            AssertOffer(ActionKind.Open, shelfFacing.Cell, Pick(Empty(ActionSlot.Front), boardAbove, shelfFacing));

            // 놓기도 같다 (그 칸은 막혀 있지 않을 것이라 실제로는 대각선에서만 닿는 대상이 아니다. 순서만 본다).
            AssertOffer(ActionKind.Open, shelfFacing.Cell, Pick(Cell(ActionSlot.Front, ActionFacts.Decor, cell: new Vector2Int(4, 5)), shelfFacing));

            // 등 뒤나 옆(내적 0 이하)에 있으면 여느 이웃이다: 가까운 게시판, 앞 칸의 가구가 먼저다.
            ActionCell shelfBehind = Cell(
                ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Open, cell: new Vector2Int(4, 6), distanceSqr: 2f, facingDot: -1,
                onlyDiagonal: true);
            AssertOffer(ActionKind.Open, boardAbove.Cell, Pick(Empty(ActionSlot.Front), boardAbove, shelfBehind));
            AssertOffer(ActionKind.Take, chairFront.Cell, Pick(chairFront, boardAbove, shelfBehind));

            // 앞 칸에 가구 아닌 일(대상, 밭일)이 있으면 앞 칸이다.
            ActionCell boardFront = Cell(ActionSlot.Front, ActionFacts.Interactable, targetKind: ActionKind.Open, cell: new Vector2Int(5, 6));
            AssertOffer(ActionKind.Open, boardFront.Cell, Pick(boardFront, shelfFacing));
            ActionCell soilFront = Cell(ActionSlot.Front, ActionFacts.Farm, FarmAction.Water, cell: new Vector2Int(4, 5));
            AssertOffer(ActionKind.Water, soilFront.Cell, Pick(soilFront, shelfFacing));

            // 마주 서는 자리가 있는 대상(대각선에서만 닿는 것이 아님)은 바라보는 쪽이어도 여느 이웃이다 (S2 의 좁은 곳 ①② 그대로: 가까운 쪽).
            ActionCell shelfOpen = Cell(
                ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Open, cell: new Vector2Int(4, 6), distanceSqr: 2f, facingDot: 1);
            AssertOffer(ActionKind.Open, boardAbove.Cell, Pick(Empty(ActionSlot.Front), boardAbove, shelfOpen));
            AssertOffer(ActionKind.Take, chairFront.Cell, Pick(chairFront, boardAbove, shelfOpen));
        }

        [Test]
        public void Pick_TwoCorneredTargetsOnFacingSide_NearestThenRank()
        {
            ActionCell near = Cell(
                ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Open, cell: new Vector2Int(4, 6), distanceSqr: 1.5f, facingDot: 1,
                onlyDiagonal: true);
            ActionCell far = Cell(
                ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Talk, cell: new Vector2Int(4, 4), distanceSqr: 2.5f, facingDot: 1,
                onlyDiagonal: true);
            AssertOffer(ActionKind.Open, near.Cell, Pick(far, near));
            ActionCell farSame = Cell(
                ActionSlot.Neighbor, ActionFacts.Interactable, targetKind: ActionKind.Talk, cell: new Vector2Int(4, 4), distanceSqr: 1.5f, facingDot: 1,
                onlyDiagonal: true);
            AssertOffer(ActionKind.Talk, farSame.Cell, Pick(near, farSame));
        }

        [Test]
        public void Pick_OnlyLooksAtFirstCount()
        {
            ActionCell[] cells = { Empty(ActionSlot.Front), Cell(ActionSlot.Neighbor, ActionFacts.Forage) };
            Assert.IsFalse(ActionPicker.Pick(cells, 1, false, false, false, ActionOffer.None, Stick).HasAction);
        }

        [Test]
        public void IsStillOffered_SameCellSameKindSameTarget_True()
        {
            ActionCell cell = Cell(ActionSlot.Front, ActionFacts.Farm, FarmAction.Water, cell: Stand + Right);
            ActionOffer offer = Pick(cell);
            Assert.IsTrue(ActionPicker.IsStillOffered(offer, cell));
            Assert.IsFalse(ActionPicker.IsStillOffered(offer, Cell(ActionSlot.Front, ActionFacts.Farm, FarmAction.Harvest, cell: Stand + Right)), "다른 일");
            Assert.IsFalse(ActionPicker.IsStillOffered(offer, Cell(ActionSlot.Front, ActionFacts.Farm, FarmAction.Water, cell: Stand)), "다른 칸");
            Assert.IsFalse(ActionPicker.IsStillOffered(ActionOffer.None, cell), "제안이 없으면 할 일도 없다");
        }

        [Test]
        public void IsStillSelf_ReelAndEat_FollowCurrentState()
        {
            var reel = new ActionOffer(ActionKind.Reel, default, ActionSlot.Self, null);
            var eat = new ActionOffer(ActionKind.Eat, default, ActionSlot.Self, null);
            Assert.IsTrue(ActionPicker.IsStillSelf(reel, true, false));
            Assert.IsFalse(ActionPicker.IsStillSelf(reel, false, true));
            Assert.IsTrue(ActionPicker.IsStillSelf(eat, false, true));
            Assert.IsFalse(ActionPicker.IsStillSelf(eat, false, false));
            Assert.IsFalse(ActionPicker.IsStillSelf(eat, true, true), "낚시 중이면 당기기가 먼저다");
        }

        [Test]
        public void FromFarm_EveryAction_MapsToItsKind()
        {
            Assert.AreEqual(ActionKind.None, ActionPicker.FromFarm(FarmAction.None));
            Assert.AreEqual(ActionKind.Till, ActionPicker.FromFarm(FarmAction.Till));
            Assert.AreEqual(ActionKind.Plant, ActionPicker.FromFarm(FarmAction.Plant));
            Assert.AreEqual(ActionKind.Water, ActionPicker.FromFarm(FarmAction.Water));
            Assert.AreEqual(ActionKind.Harvest, ActionPicker.FromFarm(FarmAction.Harvest));
        }

        [Test]
        public void SameAs_IgnoresSlotOfSameCellButNotTargetOrKind()
        {
            var a = new ActionOffer(ActionKind.Forage, Stand, ActionSlot.Own, null);
            var b = new ActionOffer(ActionKind.Forage, Stand, ActionSlot.Neighbor, null);
            Assert.IsTrue(a.SameAs(b));
            Assert.IsFalse(a.SameAs(new ActionOffer(ActionKind.Till, Stand, ActionSlot.Own, null)));
            Assert.IsTrue(ActionOffer.None.SameAs(default));
            Assert.IsFalse(a.SameAs(new ActionOffer(ActionKind.Forage, Stand, ActionSlot.Self, null)));
        }

        [Test]
        public void Pick_ManyTimes_DoesNotAllocate()
        {
            ActionCell[] cells =
            {
                Empty(ActionSlot.Front), Empty(ActionSlot.Ahead), Empty(ActionSlot.Own),
                Cell(ActionSlot.Neighbor, ActionFacts.Forage, cell: new Vector2Int(4, 4), distanceSqr: 2f),
                Cell(ActionSlot.Neighbor, ActionFacts.Pet, cell: new Vector2Int(4, 5), distanceSqr: 1f),
            };
            ActionOffer previous = ActionOffer.None;
            TestDelegate pick = () => previous = ActionPicker.Pick(cells, cells.Length, false, false, false, previous, Stick);
            pick();
            Assert.That(pick, Is.Not.AllocatingGCMemory());
        }

        private static ActionOffer Pick(params ActionCell[] cells)
        {
            return ActionPicker.Pick(cells, cells.Length, false, false, false, ActionOffer.None, Stick);
        }

        // 멈춰 서서 다 기다린 뒤의 고르기.
        private static ActionOffer PickStanding(bool holdsDish, params ActionCell[] cells)
        {
            return ActionPicker.Pick(cells, cells.Length, false, false, holdsDish, ActionOffer.None, Stick, true);
        }

        private static void AssertOffer(ActionKind kind, Vector2Int cell, ActionOffer offer)
        {
            Assert.AreEqual(kind, offer.Kind, "종류");
            Assert.AreEqual(cell, offer.Cell, "칸");
        }

        private static ActionCell Empty(ActionSlot slot)
        {
            return Cell(slot, ActionFacts.None);
        }

        private static ActionCell Empty(ActionSlot slot, Vector2Int cell)
        {
            return Cell(slot, ActionFacts.None, cell: cell);
        }

        private static ActionCell Cell(
            ActionSlot slot, ActionFacts facts, FarmAction farm = FarmAction.None, ActionKind targetKind = ActionKind.None,
            bool decorTakes = false, Vector2Int? cell = null, float distanceSqr = 1f, int facingDot = 0, bool onlyDiagonal = false,
            bool isBeside = false)
        {
            return new ActionCell(
                cell ?? Stand + Right, slot, facts, farm, null, targetKind, decorTakes, distanceSqr, facingDot, onlyDiagonal, isBeside);
        }
    }
}
