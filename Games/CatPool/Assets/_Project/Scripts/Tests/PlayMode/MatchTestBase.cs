#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Proto;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>진짜 Game 씬의 판을 손가락으로 치는 테스트의 바탕. 겨누기, 당기기, 앉기를 모두 가상 터치로 한다: 규칙을 직접 부르지 않는다.</summary>
    public abstract class MatchTestBase : SceneTestBase
    {
        protected const int Thumb = 1;
        private const int FramesPerSecond = 60;

        // 선을 돌리는 손가락이 흰 공에서 떨어진 거리 (pt)
        private const float ArmPoints = 130f;
        private const double SecondsToSettle = 0.09;

        internal PhoneScreen Phone { get; private set; }
        internal GameTable Table { get; private set; }
        internal HourPanel Hours { get; private set; }
        internal MatchPlay Play => Table.Play;
        internal TableLayout Layout => Table.Layout;

        /// <summary>손가락의 떨림 (pt, 표준편차). 0 이면 곧은 손이다.</summary>
        protected float Shake { get; set; }

        private int _frameRateBefore;
        private PoolRandom _random = new PoolRandom(20261231);

        [TearDown]
        public void ReleasePhone()
        {
            Phone?.Release();
            Phone = null;
            Time.captureFramerate = 0;
            if (_frameRateBefore != 0) Application.targetFrameRate = _frameRateBefore;
            _frameRateBefore = 0;
            Shake = 0f;
        }

        /// <summary>그 화면에서 Game 씬을 열고 그 시각의 판을 정한 씨앗으로 시작한다.</summary>
        protected IEnumerator OpenMatch(int hour, ulong seed = 7, int width = 1170, int height = 2532)
        {
            // 한 프레임이 늘 1/60 초라 배치 모드에서도 진짜 기기처럼 흐른다
            Time.captureFramerate = FramesPerSecond;

            // Boot 를 거친 시험이 60 을 남겼으면 실시간으로 흘러 전체가 몇 배로 길어진다
            if (_frameRateBefore == 0) _frameRateBefore = Application.targetFrameRate;
            Application.targetFrameRate = -1;
            yield return OpenScene(SceneNames.Game);
            Phone = PhoneScreen.Of(width, height);
            Phone.Attach();
            yield return null;
            Phone.Fit();
            yield return null;
            Table = Object.FindAnyObjectByType<GameTable>();
            Hours = Object.FindAnyObjectByType<HourPanel>();
            Hours.Open(hour, seed);
            yield return null;
        }

        /// <summary>판 고르기에 아직 없는 상대까지, 에셋의 이름(06_Two)으로 연다. 칠판의 글은 9시 판의 것이다.</summary>
        protected IEnumerator OpenRival(string rival, ulong seed = 7, int width = 1170, int height = 2532)
        {
            yield return OpenMatch(0, seed, width, height);
            Table.Open(AssetDatabase.LoadAssetAtPath<RivalAsset>("Assets/_Project/Data/Rivals/SO_Rival_" + rival + ".asset"), seed, MatchPlay.Me);
            yield return null;
        }

        protected IEnumerator WaitForStage(PlayStage stage)
        {
            yield return WaitUntil(() => Play != null && Play.Stage == stage, stage.ToString());
            yield return null;
        }

        /// <summary>내가 정할 것이 생기거나 판이 끝날 때까지.</summary>
        protected IEnumerator WaitForMe()
        {
            yield return WaitUntil(() => Play.Stage == PlayStage.Aim || Play.Stage == PlayStage.Seat || Play.Stage == PlayStage.Over, "내 차례");
        }

        /// <summary>흰 공 둘레로 손가락을 돌려 선을 그쪽으로 맞춘다. 눈으로 보며 맞추듯 모자라면 다시 돌린다.</summary>
        protected IEnumerator AimTo(double x, double y, double withinDegrees = 0.02, int tries = 14)
        {
            // 한 번에 많이 돌리면 손가락이 띠에서 출발하게 된다. 사람처럼 몇 번에 나눠 돌린다.
            const double MostFinger = 110.0;
            double most = MostFinger / FingerPerLine(ArmPoints);
            for (int i = 0; i < tries && Math.Abs(DegreesTo(x, y)) > withinDegrees; i++) yield return TurnBy(Math.Max(-most, Math.Min(most, DegreesTo(x, y))));
        }

        /// <summary>지금 선에서 그쪽까지 돌려야 할 각도 (도, 반시계가 양수).</summary>
        protected double DegreesTo(double x, double y)
        {
            double cross = Play.AimX * y - Play.AimY * x;
            double dot = Play.AimX * x + Play.AimY * y;
            return Math.Atan2(cross, dot) * Mathf.Rad2Deg;
        }

        /// <summary>흰 공에서 그만큼 (pt) 떨어진 손가락이 선을 1도 돌리려면 돌아야 하는 각도.</summary>
        protected float FingerPerLine(float arm) => (float)(1.0 / Table.Hand.ShareAt(arm));

        /// <summary>선이 그만큼 돌도록 손가락을 돌린다.</summary>
        protected IEnumerator TurnBy(double degrees, int steps = 8)
        {
            Vector2 cue = CuePixel();
            float arm = ArmPoints * Layout.PixelsPerPoint;
            var turn = (float)degrees * FingerPerLine(ArmPoints);

            // 당구대의 가운데 쪽을 지나는 호를 그린다
            float middle = Mathf.Atan2(Layout.ToPixel(0.5, 0.825).y - cue.y, Layout.ToPixel(0.5, 0.825).x - cue.x) * Mathf.Rad2Deg;
            float start = middle - turn * 0.5f;
            Vector2 At(float angle) => cue + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * arm;
            Vector2 inward = (cue - At(start)).normalized;

            // 끌기 문턱은 흰 공 쪽으로 넘는다: 각도가 그대로다
            yield return Touch(TouchPhase.Began, At(start) - inward * (12f * Layout.PixelsPerPoint));
            yield return Touch(TouchPhase.Moved, At(start));
            for (int i = 1; i <= steps; i++) yield return Touch(TouchPhase.Moved, At(start + turn * i / steps));
            yield return Hold(At(start + turn));
            yield return Touch(TouchPhase.Ended, At(start + turn));
        }

        /// <summary>띠를 그 세기까지 당긴다. 떼지 않는다.</summary>
        protected IEnumerator Pull(double power)
        {
            yield return Touch(TouchPhase.Began, KnobPixel());
            for (int i = 1; i <= 6; i++) yield return Touch(TouchPhase.Moved, PullPixel(power * i / 6.0));
            yield return Hold(PullPixel(power));
        }

        /// <summary>당긴 띠를 놓는다.</summary>
        protected IEnumerator LetGo(double power)
        {
            yield return Touch(TouchPhase.Ended, PullPixel(power));
        }

        protected IEnumerator Sit(int pocket)
        {
            Vector2 seat = SeatPixel(pocket);
            yield return Touch(TouchPhase.Began, seat);
            yield return Touch(TouchPhase.Ended, seat);
        }

        /// <summary>봇이 고르는 것을 손가락으로 쳐서 내 결정 하나를 마친다.</summary>
        protected IEnumerator Decide(PoolBot mind)
        {
            if (Play.Stage == PlayStage.Seat)
            {
                yield return Sit(mind.ChooseSeat(Play.Match));
                yield break;
            }

            BotShot chosen = mind.ChooseShot(Play.Match);
            double power = Math.Max(0.06, chosen.Shot.Speed / Play.Setup.Tuning.MaxSpeed);
            yield return AimTo(chosen.Shot.DirectionX, chosen.Shot.DirectionY);
            Assert.Less(Math.Abs(DegreesTo(chosen.Shot.DirectionX, chosen.Shot.DirectionY)), 0.05, "겨눔이 맞지 않는다");
            yield return Pull(power);
            yield return LetGo(power);
        }

        /// <summary>멎어 있는 그 공이 그 편의 앞발이 닿는 데에 있나. 자리는 화면의 것이다.</summary>
        internal bool IsInReach(int side, int ball)
        {
            Play.BallAt(ball, out double x, out double y);
            return Play.Setup.Table.PocketAt(Play.SeatOf(side)).IsWithin(x, y, Play.Setup.ReachOf(side));
        }

        protected Vector2 CuePixel()
        {
            BallSet balls = Play.Match.Balls;
            return Layout.ToPixel(balls.X(BallSet.Cue), balls.Y(BallSet.Cue));
        }

        protected Vector2 BallPixel(int ball) => Layout.ToPixel(Play.Match.Balls.X(ball), Play.Match.Balls.Y(ball));

        protected Vector2 SeatPixel(int pocket) => Layout.ToPixel(Play.Setup.Table.PocketAt(pocket).X, Play.Setup.Table.PocketAt(pocket).Y);

        protected Vector2 KnobPixel() => Layout.Band.center + Vector2.left * (Layout.FullPull * 0.5f * Layout.PixelsPerPoint);

        protected Vector2 PullPixel(double power) => KnobPixel() + Vector2.right * ((float)power * Layout.FullPull * Layout.PixelsPerPoint);

        protected IEnumerator Touch(TouchPhase phase, Vector2 pixel, int finger = Thumb)
        {
            var tremble = new Vector2((float)_random.NextGauss(), (float)_random.NextGauss()) * (Shake * Layout.PixelsPerPoint);
            yield return TouchAt(finger, phase, pixel + tremble);
        }

        /// <summary>떼기 전에 잠깐 머문다 (떼기 직전의 60 ms 는 버려진다).</summary>
        protected IEnumerator Hold(Vector2 pixel)
        {
            double until = Time.unscaledTimeAsDouble + SecondsToSettle;
            while (Time.unscaledTimeAsDouble < until) yield return Touch(TouchPhase.Moved, pixel);
        }

        protected static PoolBot MindOf(MatchPlay play, BotStyle style = null)
        {
            // 보통 솜씨의 눈 (허브 §6.5)
            return new PoolBot(play.Setup, style ?? BotStyle.Sight(), new Hand(0.3, 3.0, 0.08));
        }
    }
}
#endif
