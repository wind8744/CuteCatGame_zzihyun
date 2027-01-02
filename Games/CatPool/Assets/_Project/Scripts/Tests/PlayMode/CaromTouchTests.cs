#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// 당점, 겨눔, 띠가 좁은 띠 하나를 나눠 쓰면서 서로를 건드리지 않나 (M2 §5.4, §8 S2). 가장 작은 화면과 왼손까지 본다.
    /// 오차는 떼고 난 뒤의 값에서, 떨지 않았으면 됐을 값을 뺀 것이다.
    /// </summary>
    public sealed class CaromTouchTests : CaromTestBase
    {
        private const float Tremble = 1.5f;
        private const int Tries = 60;

        private static readonly Vector2Int[] s_phones = { new Vector2Int(640, 1136), new Vector2Int(1170, 2532) };

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Tip_ByAShakingFinger_IsWithinEightPercent([ValueSource(nameof(s_phones))] Vector2Int size, [Values] bool isLeftHanded, [Values] bool isPicked)
        {
            yield return OpenCarom(7, size.x, size.y, isLeftHanded);
            yield return SkipToAim(7);
            var random = new PoolRandom(31);
            var errors = new List<double>();
            int centred = 0;
            double worst = 0.0;
            string worstCase = string.Empty;
            for (int i = 0; i < Tries; i++)
            {
                // 가운데에 붙는 데는 오차가 0 이라 뺀다
                float far = Mathf.Lerp(0.2f, 1f, Mathf.Sqrt((float)random.Next()));
                float angle = (float)random.Next() * 2f * Mathf.PI;
                var wanted = new Vector2(Mathf.Cos(angle) * far, Mathf.Sin(angle) * far);
                if (isPicked)
                {
                    yield return OpenBigBall();
                    yield return PickTip(wanted, Tremble);
                }
                else
                {
                    yield return TipTo(wanted, Tremble);
                }

                Assert.AreEqual(CaromStage.Aim, Round.Stage, "당점을 만지다 샷이 나갔다");
                double error = (Carom.Tip - wanted).magnitude;
                errors.Add(error);
                if (Carom.Tip == Vector2.zero) centred++;
                if (error <= worst) continue;
                worst = error;
                worstCase = $"({wanted.x:F2}, {wanted.y:F2}) 를 바랐는데 ({Carom.Tip.x:F2}, {Carom.Tip.y:F2})";
            }

            double typical = Math.Sqrt(errors.Average(error => error * error));
            TestContext.WriteLine($"{size.x}x{size.y} {(isLeftHanded ? "왼손" : "오른손")} {(isPicked ? "눌러 고르기" : "끌기")}: 당점 오차 제곱평균 {100.0 * typical:F2} %, 90 % {100.0 * errors.OrderBy(e => e).ElementAt(Tries * 9 / 10):F2} %, 가장 큰 것 {100.0 * worst:F2} %: {worstCase}. 가운데에 붙은 것 {centred}번");
            Assert.Less(typical, 0.08);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Aim_ByAShakingFinger_IsWithinAThirdOfADegree([ValueSource(nameof(s_phones))] Vector2Int size, [Values(60f, 90f, 130f)] float arm)
        {
            yield return OpenCarom(7, size.x, size.y);
            yield return SkipToAim(7);
            var errors = new List<double>();
            for (int i = 0; i < Tries; i++)
            {
                // 손가락이 유리 안에 있는 쪽만: 내 공의 위쪽 90도
                double wanted = (i * 37 % 90 - 45) * Mathf.Deg2Rad;
                double x = Math.Sin(wanted);
                double y = Math.Cos(wanted);
                yield return Settle(x, y, arm, Tremble);
                errors.Add(Math.Abs(DegreesTo(x, y)));
            }

            double typical = Math.Sqrt(errors.Average(error => error * error));
            TestContext.WriteLine($"{size.x}x{size.y} 내 공에서 {arm:F0} pt: 각도 오차 제곱평균 {typical:F3}°");
            Assert.Less(typical, 0.35);
        }

        /// <summary>내 공이 어디에 서 있어도 어느 쪽이든 겨눌 수 있다. 모서리에서는 공 둘레의 많은 데가 유리 밖이다.</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Aim_FromAnyPlace_TurnsAnyWay([ValueSource(nameof(s_phones))] Vector2Int size, [Values(0.0, 0.5, 1.0)] double across, [Values(0.0, 0.5, 1.0)] double along)
        {
            yield return OpenCarom(7, size.x, size.y);
            yield return SkipToAim(7);
            var state = new CaromState(Round.Setup.BallCount);
            Round.Match.WriteTo(state);
            for (int ball = 0; ball < state.Xs.Length; ball++) (state.Xs[ball], state.Ys[ball]) = (0.25 + 0.5 * (ball % 2), 0.4 + 0.4 * (ball / 2));
            CaromTable table = Round.Setup.Table;
            double edge = Round.Setup.Tuning.BallRadius;
            int cue = CaromBalls.OwnOf(CaromPlay.Me);
            state.Xs[cue] = edge + across * (table.Width - 2.0 * edge);
            state.Ys[cue] = edge + along * (table.Length - 2.0 * edge);
            Assert.IsTrue(Round.Match.TryRestore(state), "전제: 나올 수 있는 배치");
            foreach (double turn in new[] { 167.0, -167.0, 90.0, -90.0 })
            {
                double angle = Math.Atan2(Round.AimY, Round.AimX) + turn * Mathf.Deg2Rad;
                yield return AimTo(Math.Cos(angle), Math.Sin(angle));
                Assert.Less(Math.Abs(DegreesTo(Math.Cos(angle), Math.Sin(angle))), 0.05, turn + "도");
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Pull_ByAShakingFinger_IsWithinFivePercent([ValueSource(nameof(s_phones))] Vector2Int size, [Values] bool isLeftHanded)
        {
            yield return OpenCarom(7, size.x, size.y, isLeftHanded);
            var errors = new List<double>();
            for (int i = 0; i < 40; i++)
            {
                yield return SkipToAim((ulong)i + 1);
                double power = 0.2 + 0.7 * (i * 7 % 10) / 10.0;
                double shot = 0.0;
                void OnShot(double strength) => shot = strength;
                Carom.Hand.Shot += OnShot;
                Shake = Tremble;
                yield return Pull(power);
                yield return LetGo(power);
                Shake = 0f;
                Carom.Hand.Shot -= OnShot;
                Assert.Greater(shot, 0.0, "치지 못했다");
                errors.Add(Math.Abs(shot - power) / power);
            }

            double typical = Math.Sqrt(errors.Average(error => error * error));
            TestContext.WriteLine($"{size.x}x{size.y} {(isLeftHanded ? "왼손" : "오른손")} 당김 {Layout.FullPull:F0} pt: 세기 오차 제곱평균 {100.0 * typical:F2} %, 가장 큰 것 {100.0 * errors.Max():F2} %");
            Assert.Less(typical, 0.05);
        }

        /// <summary>아무 데나 누르고 아무렇게나 끈다. 당점에서 시작한 손가락은 샷을 내지 않고, 띠에서 시작한 손가락은 당점을 바꾸지 않는다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Touches_AtRandom_NeverMixTheTipAndThePull([ValueSource(nameof(s_phones))] Vector2Int size, [Values] bool isLeftHanded)
        {
            const int Touches = 2000;
            yield return OpenCarom(7, size.x, size.y, isLeftHanded);
            yield return SkipToAim(1);

            // 아무 데나 누르다 구슬판으로 나가지 않게 한다. 꺼 두면 새 판이 다시 켠다.
            GameObject.Find("MenuButton").GetComponent<Button>().enabled = false;
            var random = new PoolRandom(77);
            float point = Layout.PixelsPerPoint;
            int shots = 0;
            void OnShot(double power) => shots++;
            Carom.Hand.Shot += OnShot;
            int tips = 0;
            int pulls = 0;
            int played = 0;
            for (int i = 0; i < Touches; i++)
            {
                // 셋에 둘은 띠의 높이에서, 나머지는 당구대에서 시작한다
                bool isLow = random.Next() < 0.67;
                var at = new Vector2((float)random.Next() * size.x, isLow ? (float)random.Next() * Layout.BandTop : Layout.BandTop + (float)random.Next() * (size.y - Layout.BandTop));
                bool isBand = at.y >= Layout.Safe.yMin && at.y < Layout.BandTop;
                bool wasOpen = Carom.IsTipOpen;
                bool isTip = isBand && (wasOpen || Carom.TipPlace.IsOnButton(at));
                bool isPull = isBand && !isTip;
                Vector2 tipBefore = Carom.Tip;
                int before = shots;
                yield return Touch(TouchPhase.Began, at);
                int moves = random.Next(5);
                for (int k = 0; k < moves; k++)
                {
                    at += new Vector2((float)random.NextSigned(), (float)random.NextSigned()) * (70f * point);
                    at = new Vector2(Mathf.Clamp(at.x, 0f, size.x - 1f), Mathf.Clamp(at.y, 0f, size.y - 1f));
                    yield return Touch(TouchPhase.Moved, at);
                    if (isPull) Assert.AreEqual(tipBefore, Carom.Tip, i + ": 띠를 쥐었는데 당점이 바뀌었다");
                }

                yield return Touch(TouchPhase.Ended, at);
                if (isTip) tips++;
                if (isPull) pulls++;
                if (!isPull) Assert.AreEqual(before, shots, i + ": 띠를 안 쥐었는데 샷이 나갔다 (당점 " + isTip + ")");
                if (shots == before)
                {
                    if (isPull) Assert.AreEqual(tipBefore, Carom.Tip, i + ": 띠를 쥐었는데 당점이 바뀌었다");
                    continue;
                }

                played++;
                yield return SkipToAim((ulong)i + 2);
            }

            Carom.Hand.Shot -= OnShot;
            TestContext.WriteLine($"{size.x}x{size.y} {(isLeftHanded ? "왼손" : "오른손")}: {Touches}번 가운데 당점 {tips}, 띠 {pulls}, 나간 샷 {played}. 당점에서 나간 샷 0, 띠에서 바뀐 당점 0");
            Assert.Greater(tips, 100);
            Assert.Greater(played, 50);
        }

        [UnityTest]
        public IEnumerator Tip_Tapped_StaysOpen_AndTheTableClosesIt([ValueSource(nameof(s_phones))] Vector2Int size, [Values] bool isLeftHanded)
        {
            yield return OpenCarom(7, size.x, size.y, isLeftHanded);
            yield return SkipToAim(7);
            yield return OpenBigBall();
            Assert.AreEqual(Vector2.zero, Carom.Tip, "톡 했을 뿐인데 당점이 움직였다");
            yield return PickTip(new Vector2(0.5f, -0.5f));
            Assert.Less((Carom.Tip - new Vector2(0.5f, -0.5f)).magnitude, 0.02f);
            Assert.IsFalse(Carom.IsTipOpen, "고르고 떼면 닫힌다");
            yield return OpenBigBall();

            // 당구대를 누르면 닫히고, 그 손가락이 바로 겨눈다
            double x = Round.AimX;
            double y = Round.AimY;
            yield return TurnBy(12.0);
            Assert.IsFalse(Carom.IsTipOpen);
            Assert.Greater(Math.Abs(DegreesTo(x, y)), 8.0, "닫은 손가락이 겨누지 못한다");
        }

        /// <summary>당점 단추의 손가락은 제자리에서 시작해 튀지 않고, 친 뒤에는 가운데로 돌아가며 친 것이 흐린 점으로 남는다.</summary>
        [UnityTest]
        public IEnumerator Tip_AfterTheShot_GoesBackToTheCentre_AndLeavesAFaintDot()
        {
            yield return OpenCarom(7, 640, 1136);
            yield return SkipToAim(7);
            yield return Touch(TouchPhase.Began, Carom.TipPlace.Button + Vector2.one * 20f);
            Assert.AreEqual(Vector2.zero, Carom.Tip, "누른 자리로 튀었다");
            yield return Touch(TouchPhase.Ended, Carom.TipPlace.Button + Vector2.one * 20f);
            yield return TipTo(new Vector2(-0.6f, 0.4f));
            Vector2 tip = Carom.Tip;
            yield return Pull(0.5);
            yield return LetGo(0.5);
            Assert.AreEqual(CaromStage.Roll, Round.Stage);
            Assert.AreEqual(Vector2.zero, Carom.Tip);
            Assert.AreEqual(tip, Carom.Hand.LastTip);
        }

        /// <summary>구르는 공의 무늬가 돈다. 옆을 친 공은 나아가는 만큼보다 더 돈다: 회전이 눈에 보인다.</summary>
        [UnityTest]
        public IEnumerator Balls_WhileRolling_ShowTheirSpin()
        {
            const float Seconds = 0.15f;
            var axes = new List<float>();
            foreach (float side in new[] { 0f, 0.9f })
            {
                yield return OpenCarom(7);
                yield return SkipToAim(7);
                if (side > 0f) yield return TipTo(new Vector2(side, 0f));
                yield return Pull(0.5);
                yield return LetGo(0.5);
                Quaternion from = Carom.View.Balls.TurnedOf(CaromPlay.Me);
                for (float until = Time.time + Seconds; Time.time < until;) yield return null;
                Assert.AreEqual(CaromStage.Roll, Round.Stage);
                Round.SpinOf(CaromPlay.Me, out _, out _, out double z);
                axes.Add(Mathf.Abs((float)z));
                Assert.Greater(Quaternion.Angle(from, Carom.View.Balls.TurnedOf(CaromPlay.Me)), 10f, "공의 무늬가 돌지 않는다");
            }

            Assert.Greater(axes[1], axes[0] + 5f, "옆 당점이 공을 더 돌리지 않는다");
        }
    }
}
#endif
