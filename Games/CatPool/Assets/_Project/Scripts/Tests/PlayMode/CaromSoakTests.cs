#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Scenes;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// 진짜 Carom 씬에서 판을 잇달아 친다 (SoakTests 와 같은 자): 두 놀이, 상대 셋의 세 칸, 둘이서, 사이사이 연습, 구슬판으로 나갔다 잇기. 그 뒤에는 타이틀에 다녀오기를 되풀이한다.
    /// 예외와 오류 로그가 없고, 메모리와 오브젝트가 늘지 않는다. 평소에는 데운 뒤에 열 판, CATPOOL_SOAK=1 이면 이백 판이다.
    /// </summary>
    public sealed class CaromSoakTests : CaromTestBase
    {
        private const string Variable = "CATPOOL_SOAK";
        private const float Frame = 1f / 30f;
        private const int MostShots = 400;
        private const int MostOldMatches = 2;

        private readonly List<string> _errors = new List<string>();
        private readonly List<WeakReference> _opened = new List<WeakReference>();
        private int _shots;
        private int _mostShots;
        private int _duos;
        private int _lessons;
        private int _pauses;
        private int _fromTheMiddle;

        [SetUp]
        public void Listen()
        {
            Application.logMessageReceivedThreaded += OnLog;
        }

        [TearDown]
        public void StopListening()
        {
            Application.logMessageReceivedThreaded -= OnLog;
            Time.captureDeltaTime = 0f;
        }

        [UnityTest]
        [Timeout(7_200_000)]
        public IEnumerator Matches_OneAfterAnother_NoErrorsNoGrowth()
        {
            bool isLong = Environment.GetEnvironmentVariable(Variable) == "1";
            int matches = isLong ? 200 : 10;

            // 글과 표시의 메시는 처음 보일 때 생긴다. 두 놀이와 둘이서의 결과까지 다 나온 뒤에 세어야 남는 것과 갈린다
            int warmUp = isLong ? 40 : 12;
            PassTheFirstRun();
            Services.Get<CaromBook>().Teach(CaromGame.Four);
            Services.Get<CaromBook>().Teach(CaromGame.Three);
            yield return OpenBoard();
            Time.captureDeltaTime = Frame;
            double began = Time.realtimeSinceStartupAsDouble;
            var start = new SceneCensus();
            for (int i = 0; i < warmUp + matches; i++)
            {
                if (i == warmUp)
                {
                    yield return start.Take();
                    _shots = _mostShots = _duos = _lessons = _pauses = _fromTheMiddle = 0;
                    _opened.Clear();
                }

                yield return PlayMatch(i);
                if (i % 4 == 1) yield return PlayLesson(i);
                Assert.IsEmpty(_errors, i + " 번째: " + string.Join("\n", _errors));
            }

            var end = new SceneCensus();
            yield return end.Take();
            TestContext.WriteLine($"판 {matches} (둘이서 {_duos}), 연습 {_lessons}, 샷 {_shots}, 가장 긴 판 {_mostShots}샷, 뒤로 보내기 {_pauses}, 구슬판으로 나갔다 잇기 {_fromTheMiddle}, 실제 {Time.realtimeSinceStartupAsDouble - began:F0}초");
            TestContext.WriteLine("처음 " + start);
            TestContext.WriteLine("끝   " + end);
            Assert.Greater(Mathf.Min(_duos, _lessons, _fromTheMiddle), 0, "전제");
            Assert.LessOrEqual(_opened.Count(play => play.IsAlive), 1 + MostOldMatches, "지나간 판이 남아 있다");
            end.AssertNoGrowthSince(start);
            yield return GoToTheTitleAndBack(isLong ? 20 : 2);
        }

        // 씬을 들고 나는 것은 따로 본다: 떠났다 오면 이 씬의 것이 모두 거둬져, 판 사이에 남는 것을 가린다
        private IEnumerator GoToTheTitleAndBack(int trips)
        {
            var first = new SceneCensus();
            var last = new SceneCensus();
            for (int i = 0; i <= trips; i++)
            {
                yield return OpenScene(SceneNames.Title);
                yield return Wait(0.5f);
                yield return OpenBoard();
                yield return PlayMatch(1);
                Assert.IsEmpty(_errors, i + " 번째 다녀오기: " + string.Join("\n", _errors));
                if (i == 0) yield return first.Take();
                else if (i == trips) yield return last.Take();
            }

            TestContext.WriteLine($"타이틀에 다녀오기 {trips}: 처음 {first}");
            TestContext.WriteLine("끝   " + last);
            last.AssertNoGrowthSince(first);
        }

        // 놀이를 번갈아, 상대와 칸을 돌아가며. 다섯 판에 하나는 둘이서다.
        private IEnumerator PlayMatch(int index)
        {
            CaromGame game = index % 2 == 0 ? CaromGame.Four : CaromGame.Three;
            bool isDuo = index % 5 == 2;
            ulong seed = 9000UL + (ulong)index;
            Services.Get<PoolSettings>().SetAlwaysFast(index % 3 == 1);
            if (isDuo)
            {
                _duos++;
                Opener.OpenDuo(new CaromDeal(game, 2 + index % 3, 3, 2 + index % 2), seed, index % CaromMatch.Sides);
            }
            else
            {
                Opener.Open(index % CaromCell.Rivals, game, index / 3 % CaromRival.Steps, seed, index % CaromMatch.Sides);
            }

            yield return null;
            Remember();
            CaromStage half = index % 3 == 0 ? CaromStage.Roll : CaromStage.Aim;
            yield return PlayRound(null, () => Round.Match.ShotCount >= 2 && Round.Stage == half, 2);
            if (Round.Stage != CaromStage.Over && index % 3 == 0) yield return SendToTheBack();
            else if (Round.Stage != CaromStage.Over && index % 3 == 1) yield return LeaveAndComeBack(isDuo);
            yield return PlayRound(null, () => Round.Match.ShotCount > MostShots, 2);
            Assert.AreEqual(CaromStage.Over, Round.Stage, game + ", 씨앗 " + seed + ": 끝나지 않는다");
            _shots += Round.Match.ShotCount;
            _mostShots = Mathf.Max(_mostShots, Round.Match.ShotCount);
            yield return WaitForResult();
            yield return Wait(2f);
            yield return Press("BeadsButton");
        }

        private IEnumerator SendToTheBack()
        {
            _pauses++;
            ulong before = Round.Match.Fingerprint();
            foreach (bool isPaused in new[] { true, false })
            {
                foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>()) behaviour.SendMessage("OnApplicationPause", isPaused, SendMessageOptions.DontRequireReceiver);
                yield return null;
            }

            Assert.AreEqual(before, Round.Match.Fingerprint());
        }

        private IEnumerator LeaveAndComeBack(bool isDuo)
        {
            _fromTheMiddle++;
            ulong before = Round.Match.Fingerprint();
            yield return Press("MenuButton");
            if (isDuo) yield return Press("DuoButton");
            yield return Press(isDuo ? "DuoResumeButton" : "ResumeButton");
            Assert.AreEqual(before, Round.Match.Fingerprint());
            Remember();
        }

        // 한 번 틀리고 푼 뒤 나간다
        private IEnumerator PlayLesson(int index)
        {
            _lessons++;
            Opener.OpenLesson(index / 4 % 6);
            yield return null;
            Remember();
            yield return WaitForStage(CaromStage.Aim);
            Carom.Shoot(0.1);
            yield return WaitUntil(() => Round.Tries > 0 && Round.Stage == CaromStage.Aim, "다시 놓이기");
            CaromLesson lesson = Round.Lesson;
            if (Round.CanUse(CaromControl.Seat)) Round.Sit(lesson.AnswerSeat);
            Snap(lesson.Answer);
            Carom.Shoot(lesson.Answer.Power);
            yield return WaitForStage(CaromStage.Over);
            yield return Press("MenuButton");
        }

        private void Remember() => _opened.Add(new WeakReference(Round));

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning) return;
            lock (_errors) _errors.Add(message + "\n" + stack);
        }
    }
}
#endif
