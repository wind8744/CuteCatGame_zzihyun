using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>사건 장부 (M2 §3.5, 검토 4.2): 예측의 사건은 한 번만 나고, 틀렸으면 물리고, 확정 사건은 빠짐없이 한 번 난다.</summary>
    public sealed class EventLedgerTests
    {
        private const int Window = 8;

        private Recorder _sink;
        private SessionStats _stats;
        private EventLedger _ledger;

        [SetUp]
        public void SetUp()
        {
            _sink = new Recorder { ChecksOrder = false };
            _stats = new SessionStats();
            _ledger = new EventLedger(_sink, _stats);
            _ledger.Begin(Window);
            _ledger.BeginPass();
        }

        private static SimEvent Hit(int actor = 1, int target = 0)
        {
            return new SimEvent { Type = SimEventType.Hit, Actor = actor, Target = target };
        }

        [Test]
        public void PredictedEvent_IsFeltOnce_AcrossResimulations()
        {
            _ledger.Predicted(Hit(), 100, 110, 105);
            _ledger.BeginPass();
            _ledger.Predicted(Hit(), 100, 110, 106);
            _ledger.BeginPass();
            _ledger.Predicted(Hit(), 100, 110, 107);

            Assert.AreEqual(1, _sink.Felt.Count);
            Assert.AreEqual(2, _stats.EventsMatched);
        }

        [Test]
        public void EventThatMovesATick_IsTheSameEvent()
        {
            // 다시 돈 뒤에 같은 맞음이 한 틱 옮겨 갔다. 프레임이 열쇠였다면 소리가 두 번 난다.
            _ledger.Predicted(Hit(), 100, 110, 105);
            _ledger.BeginPass();
            _ledger.Predicted(Hit(), 101, 111, 106);

            Assert.AreEqual(1, _sink.Felt.Count);
            _ledger.Confirmed(Hit(), 101, 111, 115);
            _ledger.Retire(200, 220);
            Assert.AreEqual(0, _sink.Retracted.Count);
            Assert.AreEqual(1, _sink.Confirmed.Count);
        }

        [Test]
        public void EventShiftedByHitStop_MatchesOnTick_EvenWhenFramesAreFarApart()
        {
            // 예측에 없던 멈춤이 끼어 프레임이 창보다 멀어졌다. 틱이 가까우면 같은 사건이다.
            _ledger.Predicted(Hit(), 100, 110, 105);
            _ledger.BeginPass();
            _ledger.Predicted(Hit(), 101, 110 + Window + 4, 106);

            Assert.AreEqual(1, _sink.Felt.Count);
        }

        [Test]
        public void TwoSameKeyEventsInOnePass_AreTwoEvents()
        {
            _ledger.Predicted(Hit(), 100, 110, 105);
            _ledger.Predicted(Hit(), 103, 113, 105);
            Assert.AreEqual(2, _sink.Felt.Count, "같은 고양이를 두 번 쳤다");

            _ledger.BeginPass();
            _ledger.Predicted(Hit(), 100, 110, 106);
            _ledger.Predicted(Hit(), 103, 113, 106);
            Assert.AreEqual(2, _sink.Felt.Count, "다시 돌아도 둘은 각자 제 짝을 찾는다");
        }

        [Test]
        public void DifferentActorOrTarget_IsADifferentEvent()
        {
            _ledger.Predicted(Hit(1, 0), 100, 110, 105);
            _ledger.Predicted(Hit(2, 0), 100, 110, 105);
            _ledger.Predicted(Hit(1, 3), 100, 110, 105);

            Assert.AreEqual(3, _sink.Felt.Count);
        }

        [Test]
        public void MispredictedEvent_IsRetracted_OnceTheConfirmedWorldPassesIt()
        {
            _ledger.Predicted(Hit(), 100, 110, 105);
            _ledger.BeginPass();

            _ledger.Retire(100 + Window, 110 + Window);
            Assert.AreEqual(0, _sink.Retracted.Count, "아직 창 안이다: 옮겨 가서 일어날 수 있다");
            _ledger.Retire(100 + Window + 1, 110 + Window + 1);

            Assert.AreEqual(1, _sink.Retracted.Count);
            Assert.AreEqual(0, _ledger.Pending);
            Assert.AreEqual(1, _stats.EventsRetracted);
        }

        [Test]
        public void ConfirmedEventThatWasNotPredicted_IsFeltLate()
        {
            _ledger.Confirmed(Hit(), 100, 110, 115);

            Assert.AreEqual(1, _sink.Felt.Count);
            Assert.AreEqual(1, _sink.Confirmed.Count);
            Assert.AreEqual(1, _stats.EventsLate);
        }

        [Test]
        public void ConfirmedEventAheadOfThePrediction_IsNotCountedAsLate()
        {
            // 락스텝이나 입력이 일찍 온 프레임: 예측 세계가 아직 그 프레임을 지나지 않았다
            _ledger.Confirmed(Hit(), 100, 110, 110);

            Assert.AreEqual(1, _sink.Felt.Count);
            Assert.AreEqual(0, _stats.EventsLate);
        }

        [Test]
        public void ConfirmedEvent_ClosesThePrediction_WithoutFeelingItAgain()
        {
            _ledger.Predicted(Hit(), 100, 110, 105);

            _ledger.Confirmed(Hit(), 100, 110, 115);

            Assert.AreEqual(1, _sink.Felt.Count);
            Assert.AreEqual(1, _sink.Confirmed.Count);
            Assert.AreEqual(0, _ledger.Pending);
        }

        [Test]
        public void VerdictEvents_AreFeltOnlyWhenConfirmed()
        {
            _ledger.Predicted(new SimEvent { Type = SimEventType.Finish, Actor = 0, Target = -1 }, 100, 110, 105);
            _ledger.Predicted(new SimEvent { Type = SimEventType.TimeUp, Actor = -1, Target = -1 }, 100, 110, 105);
            _ledger.Predicted(new SimEvent { Type = SimEventType.Decided, Actor = -1, Target = -1 }, 100, 110, 105);
            Assert.AreEqual(0, _sink.Felt.Count, "예측 세계가 먼저 끝났다고 해도 판정은 내지 않는다");

            _ledger.Confirmed(new SimEvent { Type = SimEventType.Finish, Actor = 0, Target = -1 }, 104, 114, 118);

            Assert.AreEqual(1, _sink.Felt.Count);
            Assert.AreEqual(SimEventType.Finish, _sink.Felt[0].Event.Type);
        }

        [Test]
        public void PredictedEventBehindTheConfirmedWorld_IsIgnored()
        {
            _ledger.Predicted(Hit(), 100, 110, 111);

            Assert.AreEqual(0, _sink.Felt.Count, "확정 쪽이 이미 낸 프레임이다");
        }

        [Test]
        public void Preview_IsMatchedByTheRealEvent_SoItIsNotFeltTwice()
        {
            var start = new SimEvent { Type = SimEventType.ShoveStart, Actor = 2, Target = -1 };
            _ledger.Preview(start, 100, 110);

            _ledger.Predicted(start, 102, 112, 105);
            _ledger.BeginPass();
            _ledger.Predicted(start, 102, 112, 106);
            _ledger.Confirmed(start, 102, 112, 115);

            Assert.AreEqual(1, _sink.Felt.Count);
            Assert.AreEqual(0, _ledger.Pending);
        }

        [Test]
        public void Flush_RetractsWhatWasNeverConfirmed()
        {
            _ledger.Predicted(Hit(1, 0), 100, 110, 105);
            _ledger.Predicted(Hit(2, 0), 100, 110, 105);
            _ledger.Confirmed(Hit(1, 0), 100, 110, 115);

            _ledger.Flush();

            Assert.AreEqual(1, _sink.Retracted.Count);
            Assert.AreEqual(2, _sink.Retracted[0].Event.Actor);
        }
    }
}
