#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Scenes;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>성능 예산 (허브 §17) 을 진짜 Carom 씬에서 잰다. 기준은 PerformanceTests 와 같다. 할당은 CaromFlowTests 와 CaromDuoTests 가, 그림의 크기는 PerformanceTests 가 본다.</summary>
    public sealed class CaromPerformanceTests : CaromTestBase
    {
        /// <summary>판 하나를 끝까지 흘리고 결과까지 보는 동안, 그리고 구슬판과 둘이서를 고르는 화면. 자리를 누르고 있는 때도 든다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Drawing_OnEveryScreenOfThisTable_StaysInTheBudget([Values] CaromGame game, [Values(0, 1, 2)] int rival, [Values] bool isDuo)
        {
            GiveEveryBead();
            yield return OpenBoard();
            var watch = new GameObject(nameof(DrawWatch)).AddComponent<DrawWatch>();
            yield return Wait(0.5f);
            yield return Press(game == CaromGame.Three ? "GameThree" : "GameFour");
            yield return Wait(0.5f);
            if (isDuo)
            {
                yield return Press("DuoButton");
                yield return Wait(0.5f);
                Opener.OpenDuo(new CaromDeal(game, 3, 3, 3), 5, CaromPlay.Me);
            }
            else
            {
                Opener.Open(rival, game, 1, 5, CaromPlay.Me);
            }

            while (Round.Stage != CaromStage.Over)
            {
                yield return PlayRound(null, () => Round.Stage == CaromStage.Seat, 2);
                if (Round.Stage == CaromStage.Over) break;
                Round.HoldSeat(SeatThatHolds());
                yield return Wait(0.3f);
                Round.Sit(Round.HeldSeat);
            }

            yield return WaitForResult();
            yield return Wait(1.5f);
            string report = $"{game} 상대 {rival}{(isDuo ? " 둘이서" : string.Empty)}: SetPass {watch.MostSetPasses}, 그리기 {watch.MostDraws}";
            TestContext.WriteLine(report);
            Assert.Greater(watch.MostDraws, 0, "전제: 그리는 횟수를 읽을 수 있다");
            Assert.LessOrEqual(watch.MostSetPasses, PerformanceTests.MostSetPasses, report);
            Assert.LessOrEqual(watch.MostDraws, PerformanceTests.MostDraws, report);
        }

        /// <summary>손가락이 선이나 당점을 움직일 때마다 드는 시간: 미리보기 하나를 새로 셈한다. 가장 센 샷과 옆회전이 가장 길게 구른다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Preview_TurnedAllAround_TakesUnderAMillisecond([Values] CaromGame game, [Values(0.0, 0.8)] double tip, [Values(0.5, 1.0)] double power)
        {
            yield return OpenBoard();
            Opener.OpenDuo(new CaromDeal(game, 6, 6, 3), 5, CaromPlay.Me);
            yield return PlayRound(null, () => Round.Match.ShotCount > 1 && Round.Stage == CaromStage.Aim, 0);
            const int Turns = 3600;
            var times = new double[Turns];
            for (int round = 0; round < 2; round++)
            {
                for (int i = 0; i < Turns; i++)
                {
                    double angle = i * 2.0 * Math.PI / Turns;
                    Round.SetPower(power);
                    Round.SetTip(tip * Math.Cos(angle * 7.0), tip * Math.Sin(angle * 7.0));
                    long start = Stopwatch.GetTimestamp();
                    Round.Aim(Math.Cos(angle), Math.Sin(angle));
                    times[i] = Since(start);
                }
            }

            Array.Sort(times);
            string report = $"{game} 당점 {tip}, 세기 {power} 미리보기: 가운데 {times[Turns / 2] * 1000:F1} µs, 99 % {times[Turns * 99 / 100] * 1000:F1} µs, 가장 긴 것 {times[Turns - 1] * 1000:F1} µs";
            TestContext.WriteLine(report);
            Assert.Less(times[Turns * 99 / 100], PerformanceTests.MostPreviewMs, report);
        }

        /// <summary>구슬판에서 판이 놓이기까지, 그리고 적어 둔 판을 잇기까지. 처음 여는 판과 그 뒤를 갈라 적는다. 다음 프레임이 그려지는 것까지 든다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Open_EveryMatch_IsQuick()
        {
            GiveEveryBead();
            yield return OpenBoard();
            var report = new List<string>();
            double most = 0.0;
            void Note(string what, long start)
            {
                double took = Since(start);
                most = Math.Max(most, took);
                report.Add(what + " " + took.ToString("F0"));
            }

            for (int round = 0; round < 2; round++)
            {
                foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three })
                {
                    for (int rival = 0; rival < CaromCell.Rivals; rival++)
                    {
                        long start = Stopwatch.GetTimestamp();
                        Opener.Open(rival, game, 1, 3, CaromPlay.Me);
                        yield return null;
                        Note(game + " " + rival, start);
                    }

                    long duo = Stopwatch.GetTimestamp();
                    Opener.OpenDuo(new CaromDeal(game, 3, 3, 3), 3, CaromPlay.Me);
                    yield return null;
                    Note(game + " 둘이서", duo);
                    yield return PlayRound(null, () => Round.Match.ShotCount > 0 && Round.Stage == CaromStage.Aim, 0);
                    yield return Press("MenuButton");
                    yield return Press("DuoButton");
                    yield return WaitToListen();
                    long resumed = Stopwatch.GetTimestamp();
                    yield return TapButton("DuoResumeButton");
                    yield return null;
                    Note(game + " 이어 하기", resumed);
                    Assert.AreEqual(CaromStage.Pass, Round.Stage, "이어졌다");
                }
            }

            TestContext.WriteLine("판 열기 (ms): " + string.Join(", ", report) + ". 가장 긴 것 " + most.ToString("F0"));
            Assert.Less(most, PerformanceTests.MostOpenMs);
        }

        private static void GiveEveryBead()
        {
            var book = Services.Get<CaromBook>();
            foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three })
            {
                book.Teach(game);
                GiveBeads(game, 0, 1, 2, 3, 4, 5, 6, 7, 8);
            }
        }

        private static double Since(long start) => (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
    }
}
#endif
