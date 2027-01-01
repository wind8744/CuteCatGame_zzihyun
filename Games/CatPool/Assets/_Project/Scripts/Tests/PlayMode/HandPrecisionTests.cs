#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Play;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// 떨리는 손가락(σ 1.5 pt)으로 얼마나 곧게, 얼마나 맞게 치나 (M1 관문 C). 사람처럼 선을 보며 맞추다가 멈추고 뗀다.
    /// 오차는 떼고 난 뒤의 겨눔과 세기에서, 떨지 않았으면 됐을 값을 뺀 것이다.
    /// </summary>
    public sealed class HandPrecisionTests : MatchTestBase
    {
        private const float Tremble = 1.5f;
        private const int Tries = 60;

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Aim_ByAShakingFinger_IsWithinAThirdOfADegree([Values(60f, 90f, 130f, 170f)] float arm)
        {
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            var errors = new List<double>();
            for (int i = 0; i < Tries; i++)
            {
                double wanted = (i * 37 % 90 - 45) * Mathf.Deg2Rad;
                double x = Math.Sin(wanted);
                double y = Math.Cos(wanted);
                yield return Settle(x, y, arm);
                errors.Add(Math.Abs(DegreesTo(x, y)));
            }

            double typical = Math.Sqrt(errors.Average(error => error * error));
            TestContext.WriteLine($"손가락이 흰 공에서 {arm:F0} pt: 각도 오차 제곱평균 {typical:F3}°, 평균 {errors.Average():F3}°, 90 % {errors.OrderBy(e => e).ElementAt(Tries * 9 / 10):F3}°");
            Assert.Less(typical, 0.35);
        }

        [UnityTest]
        public IEnumerator Aim_FingerOnlyComesCloserOrGoesAway_DoesNotTurnTheLine()
        {
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            double x = Play.AimX;
            double y = Play.AimY;
            var way = new Vector2(0.6f, 0.8f);
            foreach (float from in new[] { 170f, 40f })
            {
                float to = 210f - from;
                yield return Touch(TouchPhase.Began, At(way, from));
                for (int i = 1; i <= 20; i++)
                {
                    yield return Touch(TouchPhase.Moved, At(way, Mathf.Lerp(from, to, i / 20f)));
                    Assert.Less(Math.Abs(DegreesTo(x, y)), 0.01, "흰 공에서 " + Mathf.Lerp(from, to, i / 20f) + " pt");
                }

                yield return Touch(TouchPhase.Ended, At(way, to));
                Assert.Less(Math.Abs(DegreesTo(x, y)), 0.01);
            }
        }

        [UnityTest]
        public IEnumerator Aim_DragStartsOnTheCueBall_NeverJumps([Values(0f, 5f, 20f)] float off, [Values(6f, 40f)] float step)
        {
            // 흰 공 위에서 나와 위로, 그리고 다시 흰 공을 지나 아래로 끈다. step 이 40 이면 한 프레임에 흰 공을 건너뛴다.
            const float Far = 120f;
            yield return OpenMatch(9);
            yield return WaitForStage(PlayStage.Aim);
            yield return Touch(TouchPhase.Began, At(Vector2.up, 0f) + Vector2.right * (off * Layout.PixelsPerPoint));
            double most = 0.0;
            double x = Play.AimX;
            double y = Play.AimY;
            foreach (float way in new[] { 1f, -1f })
            {
                float start = way > 0f ? 0f : Far;
                for (float gone = step; gone <= (way > 0f ? Far : 2f * Far); gone += step)
                {
                    double beforeX = Play.AimX;
                    double beforeY = Play.AimY;
                    yield return Touch(TouchPhase.Moved, At(Vector2.up, start + way * gone) + Vector2.right * (off * Layout.PixelsPerPoint));
                    most = Math.Max(most, Math.Abs(DegreesTo(beforeX, beforeY)));
                }
            }

            yield return Touch(TouchPhase.Ended, At(Vector2.up, -Far) + Vector2.right * (off * Layout.PixelsPerPoint));
            TestContext.WriteLine($"옆으로 {off} pt, 한 번에 {step} pt: 한 프레임에 가장 많이 돈 것 {most:F2}°, 모두 {Math.Abs(DegreesTo(x, y)):F2}°");
            Assert.Less(most, 3.0, "선이 튀었다");
        }

        private Vector2 At(Vector2 way, float points) => CuePixel() + way.normalized * (points * Layout.PixelsPerPoint);

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Pull_ByAShakingFinger_IsWithinFivePercent()
        {
            var errors = new List<double>();
            double worst = 0.0;
            yield return OpenMatch(9);
            for (int i = 0; i < 40; i++)
            {
                if (Play == null || Play.Stage == PlayStage.Over) yield return OpenMatch(9, (ulong)i + 1);
                yield return WaitForMe();
                if (Play.Stage == PlayStage.Over) continue;
                if (Play.Stage == PlayStage.Seat)
                {
                    yield return Sit(Play.Match.SeatOf(0));
                    continue;
                }

                double power = 0.2 + 0.7 * (i * 7 % 10) / 10.0;
                double shot = 0.0;
                void OnShot(double strength) => shot = strength;
                Table.Hand.Shot += OnShot;
                Shake = Tremble;
                yield return Pull(power);
                yield return LetGo(power);
                Shake = 0f;
                Table.Hand.Shot -= OnShot;
                Assert.Greater(shot, 0.0, "치지 못했다");
                double error = Math.Abs(shot - power) / power;
                errors.Add(error);
                worst = Math.Max(worst, error);
            }

            double typical = Math.Sqrt(errors.Average(error => error * error));
            TestContext.WriteLine($"세기 0.2–0.9, {errors.Count}샷: 오차 제곱평균 {100.0 * typical:F2} %, 가장 큰 것 {100.0 * worst:F2} %");
            Assert.Less(typical, 0.05);
        }

        // 선을 그쪽에 놓고, 보이는 차이만큼 손가락을 조금씩 옮기다가 멈춘 뒤 뗀다. 옮기는 동안에도, 멈춘 동안에도 떤다.
        private IEnumerator Settle(double x, double y, float arm)
        {
            const int Looks = 24;
            const float MostTurn = 60f;
            Vector2 cue = CuePixel();
            float far = arm * Layout.PixelsPerPoint;
            float angle = 90f - (float)DegreesTo(x, y);
            Vector2 At() => cue + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * far;
            float perLine = FingerPerLine(arm);
            Shake = Tremble;
            Vector2 start = At();
            yield return Touch(TouchPhase.Began, start + (start - cue).normalized * (14f * Layout.PixelsPerPoint));
            yield return Touch(TouchPhase.Moved, At());
            for (int i = 0; i < Looks; i++)
            {
                // 손가락은 한 프레임에 흰 공을 반 바퀴 돌지 못한다
                angle += Mathf.Clamp((float)DegreesTo(x, y) * perLine * 0.5f, -MostTurn, MostTurn);
                yield return Touch(TouchPhase.Moved, At());
            }

            // 떨림을 걷어 낸 선이 맞을 때까지 눈으로 고른 자리: 마지막 몇 번의 평균을 본다
            double mean = 0.0;
            const int Glances = 12;
            for (int i = 0; i < Glances; i++)
            {
                yield return Touch(TouchPhase.Moved, At());
                mean += DegreesTo(x, y) / Glances;
            }

            angle += (float)mean * perLine;
            yield return Hold(At());
            yield return Touch(TouchPhase.Ended, At());
            Shake = 0f;
        }
    }
}
#endif
