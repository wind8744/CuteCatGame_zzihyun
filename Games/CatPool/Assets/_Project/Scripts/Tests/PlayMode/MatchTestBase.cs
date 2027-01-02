#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Save;
using TMPro;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>진짜 Game 씬의 판을 손가락으로 치는 테스트의 바탕. 겨누기, 당기기, 앉기를 모두 가상 터치로 한다: 규칙을 직접 부르지 않는다.</summary>
    public abstract class MatchTestBase : SceneTestBase
    {
        protected const int Thumb = 1;

        // 혼자 하는 판의 말. 둘이서 판에 서면 누구의 말인지 알 수 없다.
        private static readonly Regex s_soloWords = new Regex(@"저쪽|상대|내가|나보다|나랑|내 차례|내 고양이|이제 내|\bthey\b|\btheir\b|\bthem\b|\bI\b|\bmy\b|\bopponent\b", RegexOptions.IgnoreCase);
        private const int FramesPerSecond = 60;

        // 선을 돌리는 손가락이 흰 공에서 떨어진 거리 (pt)
        private const float ArmPoints = 130f;
        private const double SecondsToSettle = 0.09;

        internal PhoneScreen Phone { get; private set; }
        internal GameTable Table { get; private set; }
        internal NightScreen Night { get; private set; }
        internal MatchPlay Play => Table.Play;

        // 옆 당구대의 시험은 같은 손가락으로 다른 씬을 만진다. 그쪽이 바꿔 끼우는 것은 이 셋과 CuePixel 이다.
        internal virtual TableLayout Layout => Table.Layout;

        /// <summary>지금 겨눈 쪽.</summary>
        protected virtual (double X, double Y) Line => (Play.AimX, Play.AimY);

        /// <summary>내 공에서 그만큼 (pt) 떨어진 손가락이 돈 각도 가운데 선이 도는 몫.</summary>
        protected virtual double ShareAt(float arm) => Table.Hand.ShareAt(arm);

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

        /// <summary>그 화면에서 Game 씬을 열고 그 시각 (9–12, 1–6) 의 판을 정한 씨앗으로 시작한다.</summary>
        protected IEnumerator OpenMatch(int hour, ulong seed = 7, int width = 1170, int height = 2532)
        {
            yield return OpenGame(width, height);
            Assert.IsTrue(Night.Open(hour, seed), hour + "시의 판이 없다");
            yield return null;
        }

        /// <summary>그 화면에서 Game 씬만 연다. 하던 판이 저장돼 있으면 게임이 스스로 잇는다.</summary>
        protected IEnumerator OpenGame(int width = 1170, int height = 2532) => OpenOnPhone(SceneNames.Game, width, height);

        /// <summary>그 화면에서 그 씬을 연다.</summary>
        protected IEnumerator OpenOnPhone(string scene, int width, int height)
        {
            // 한 프레임이 늘 1/60 초라 배치 모드에서도 진짜 기기처럼 흐른다
            Time.captureFramerate = FramesPerSecond;

            // Boot 를 거친 시험이 60 을 남겼으면 실시간으로 흘러 전체가 몇 배로 길어진다
            if (_frameRateBefore == 0) _frameRateBefore = Application.targetFrameRate;
            Application.targetFrameRate = -1;
            yield return OpenScene(scene);
            yield return TakePhone(width, height);
        }

        /// <summary>이미 열린 Game 씬을 그 화면에 건다.</summary>
        protected IEnumerator TakePhone(int width = 1170, int height = 2532)
        {
            Phone = PhoneScreen.Of(width, height);
            Phone.Attach();
            yield return null;
            Phone.Fit();
            yield return null;

            // 배율이 바뀐 캔버스는 여백을 진짜 화면의 것으로 되돌린다. 한 번 더 맞춘다.
            Phone.Fit();
            yield return null;
            Table = Object.FindAnyObjectByType<GameTable>();
            Night = Object.FindAnyObjectByType<NightScreen>();
        }

        /// <summary>그 화면에서 Game 씬을 열고 그 시각의 당구대에서 둘이서 치는 판을 시작한다.</summary>
        protected IEnumerator OpenDuo(int hour, ulong seed = 7, int width = 1170, int height = 2532)
        {
            PassTheFirstRun();
            yield return OpenGame(width, height);
            Assert.IsTrue(Night.OpenDuo(hour, seed), hour + "시의 판이 없다");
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
            yield return WaitUntil(() => Play.Stage == PlayStage.Aim || Play.Stage == PlayStage.Seat || Play.Stage == PlayStage.Pass || Play.Stage == PlayStage.Over, "내 차례");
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
            (double aimX, double aimY) = Line;
            double cross = aimX * y - aimY * x;
            double dot = aimX * x + aimY * y;
            return Math.Atan2(cross, dot) * Mathf.Rad2Deg;
        }

        /// <summary>흰 공에서 그만큼 (pt) 떨어진 손가락이 선을 1도 돌리려면 돌아야 하는 각도.</summary>
        protected float FingerPerLine(float arm) => (float)(1.0 / ShareAt(arm));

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

            // 끌기 문턱은 흰 공 쪽으로 넘는다: 각도가 그대로다
            Vector2 PressAt(float angle) => At(angle) + (At(angle) - cue).normalized * (12f * Layout.PixelsPerPoint);

            // 공이 모서리에 서면 호의 처음이 유리 밖일 수 있다. 거기서 누른 것은 아무도 못 들으니 안으로 들인다.
            var glass = new Rect(Vector2.zero, Layout.Screen);
            for (int i = 0; i < 90 && !glass.Contains(PressAt(start)); i++) start = Mathf.MoveTowardsAngle(start, middle, 1f);
            Assert.IsTrue(glass.Contains(PressAt(start)), "손가락이 유리 밖을 누른다");
            yield return Touch(TouchPhase.Began, PressAt(start));
            yield return Touch(TouchPhase.Moved, At(start));
            for (int i = 1; i <= steps; i++) yield return Touch(TouchPhase.Moved, At(start + turn * i / steps));
            yield return Hold(At(start + turn));
            yield return Touch(TouchPhase.Ended, At(start + turn));
        }

        /// <summary>선을 그쪽에 놓고, 보이는 차이만큼 손가락을 조금씩 옮기다가 멈춘 뒤 뗀다. 옮기는 동안에도, 멈춘 동안에도 떤다.</summary>
        protected IEnumerator Settle(double x, double y, float arm, float shake)
        {
            const int Looks = 24;
            const float MostTurn = 60f;
            Vector2 cue = CuePixel();
            float far = arm * Layout.PixelsPerPoint;
            float angle = 90f - (float)DegreesTo(x, y);
            Vector2 At() => cue + new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * far;
            float perLine = FingerPerLine(arm);
            Shake = shake;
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

        /// <summary>그 구멍을 꾹 누르고만 있다가 뗀다.</summary>
        protected IEnumerator PeekFrom(int pocket)
        {
            Vector2 seat = SeatPixel(pocket);
            yield return Touch(TouchPhase.Began, seat);
            for (float until = Time.unscaledTime + 0.7f; Time.unscaledTime < until;) yield return null;
            Assert.AreEqual(pocket, Play.HeldSeat, "누르는 동안 미리 본다");
            yield return Touch(TouchPhase.Ended, seat);
        }

        /// <summary>봇이 고르는 것을 손가락으로 쳐서 내 결정 하나를 마친다.</summary>
        protected IEnumerator Decide(PoolBot mind)
        {
            if (Play.Stage == PlayStage.Pass)
            {
                yield return TakeThePhone();
                yield break;
            }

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

        /// <summary>둘이서: 폰을 받은 쪽이 화면의 한가운데를 누른다.</summary>
        protected IEnumerator TakeThePhone()
        {
            yield return WaitUntil(() => Play.StageTime > 0.45, "폰을 넘기는 틈");
            var middle = new Vector2(Phone.Width * 0.5f, Phone.Height * 0.5f);
            yield return Touch(TouchPhase.Began, middle);
            yield return Touch(TouchPhase.Ended, middle);
        }

        /// <summary>멎어 있는 그 공이 그 편의 앞발이 닿는 데에 있나. 자리는 화면의 것이다.</summary>
        internal bool IsInReach(int side, int ball)
        {
            Play.BallAt(ball, out double x, out double y);
            return Play.Setup.Table.PocketAt(Play.SeatOf(side)).IsWithin(x, y, Play.Setup.ReachOf(side));
        }

        protected virtual Vector2 CuePixel()
        {
            BallSet balls = Play.Match.Balls;
            return Layout.ToPixel(balls.X(BallSet.Cue), balls.Y(BallSet.Cue));
        }

        protected Vector2 BallPixel(int ball) => Layout.ToPixel(Play.Match.Balls.X(ball), Play.Match.Balls.Y(ball));

        protected Vector2 SeatPixel(int pocket) => Layout.ToPixel(Play.Setup.Table.PocketAt(pocket).X, Play.Setup.Table.PocketAt(pocket).Y);

        protected Vector2 KnobPixel() => Layout.KnobAt(0f);

        protected Vector2 PullPixel(double power) => Layout.KnobAt((float)power);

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

        /// <summary>봇이 내 대신 정하며, 멈출 때가 되거나 판이 끝날 때까지 친다. 판이 바뀔 때마다 지문을 적는다.</summary>
        /// <param name="mind">없으면 보통 솜씨의 봇이다.</param>
        protected IEnumerator PlayOn(List<ulong> states, Func<bool> isEnough, PoolBot mind = null)
        {
            mind ??= MindOf(Play);
            while (true)
            {
                ulong now = Play.Match.Fingerprint();
                if (states.Count == 0 || states[states.Count - 1] != now) states.Add(now);
                if (isEnough() || Play.Stage == PlayStage.Over) yield break;
                if (Play.Stage == PlayStage.Pass && Play.StageTime > 0.2)
                {
                    Play.TakeOver();
                    continue;
                }

                if (Play.Stage == PlayStage.Seat && Play.StageTime > 0.2)
                {
                    Play.Sit(mind.ChooseSeat(Play.Match));
                    continue;
                }

                if (Play.Stage == PlayStage.Aim && Play.StageTime > 0.2)
                {
                    Shot shot = mind.Tremble(Play.Match, mind.ChooseShot(Play.Match));
                    Play.Aim(shot.DirectionX, shot.DirectionY);
                    Play.Shoot(shot.Speed / Play.Setup.Tuning.MaxSpeed);
                    continue;
                }

                yield return null;
            }
        }

        /// <summary>그 시각의 판을 화면 없이 끝까지 돌려, 끝났지만 결과를 아직 보지 않은 저장을 남긴다. 그 씬을 열면 결과부터 보인다.</summary>
        protected IEnumerator LeaveFinished(int hour, bool isWonByMe, bool isHard = false)
        {
            yield return OpenMatch(hour);
            MatchSetup setup = Play.Setup;
            PoolBot mind = MindOf(Play);
            var match = new PoolMatch(setup);
            for (ulong seed = 1; match.Phase != MatchPhase.Over || match.Winner == MatchPlay.Me != isWonByMe; seed++)
            {
                Assert.Less(seed, 400, "그렇게 끝나는 판이 없다");
                match.Open(seed, MatchPlay.Me);
                while (match.Phase != MatchPhase.Over)
                {
                    if (match.Phase == MatchPhase.Shot) match.Shoot(mind.Tremble(match, mind.ChooseShot(match)));
                    else match.Sit(mind.ChooseSeat(match));
                }
            }

            var book = Services.Get<MatchBook>();
            var night = Services.Get<NightBook>();
            book.Begin(hour, match, isHard);
            int now = night.Now;
            if (isHard) night.FinishHard(hour, isWonByMe);
            else night.Finish(hour, isWonByMe, new[] { new Footprint(500, 400, 90), new Footprint(560, 480, 60), new Footprint(620, 560, 60) });
            if (night.Now != now) book.MarkMoved();
            Services.Get<SaveSystem>().Save();
        }

        /// <summary>그 시각까지의 판을 모두 이긴 밤으로 만든다 (그 시각은 아직이다).</summary>
        protected static void WinUntil(int hour)
        {
            for (int i = 0; i < NightHours.Count && NightHours.At(i) != hour; i++) Services.Get<NightBook>().Finish(NightHours.At(i), true, Array.Empty<Footprint>());
        }

        /// <summary>그 이름의 단추를 누른다. 막 켜진 단추는 한 번 그려진 뒤에야 눌리고, 막 바뀐 화면은 잠깐 누름을 듣지 않는다 (TapGuard).</summary>
        protected IEnumerator Press(string name)
        {
            for (int i = 0; i < 2; i++) yield return null;
            yield return WaitToListen();
            yield return TapButton(name);
            for (int i = 0; i < 2; i++) yield return null;
        }

        /// <summary>지금 언어로 표에 적힌 글.</summary>
        protected static string TextOf(string key) => GameText.Find(key);

        /// <summary>그 이름의 글에 지금 적힌 것.</summary>
        protected static string LabelOf(string name)
        {
            GameObject found = GameObject.Find(name);
            Assert.IsNotNull(found, name);
            return found.GetComponent<TMP_Text>().text;
        }

        /// <summary>보이는 글 가운데 혼자 하는 판의 말이 없다 (둘이서).</summary>
        protected static void AssertNoSoloWords(string where)
        {
            foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>())
            {
                if (text.canvasRenderer.GetAlpha() <= 0f || text.text.Length == 0) continue;
                Assert.IsFalse(s_soloWords.IsMatch(text.text), where + ": " + text.name + " \"" + text.text + "\"");
            }
        }

        /// <summary>앱을 뒤로 보내거나 (true) 다시 앞에 둔다. 배치 모드에는 그 알림이 없어 넣어 준다.</summary>
        protected static void SendBack(bool isPaused)
        {
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>()) behaviour.SendMessage("OnApplicationPause", isPaused, SendMessageOptions.DontRequireReceiver);
        }

        /// <summary>비치기로 켜고 끄는 글이 지금 보이나.</summary>
        protected static bool IsShown(string name)
        {
            GameObject found = GameObject.Find(name);
            return found != null && found.GetComponent<CanvasRenderer>().GetAlpha() > 0f;
        }

        /// <summary>한 줄이고 상자를 넘지 않는다.</summary>
        /// <summary>고양이가 앉은 그 구멍으로 색 공을 보내는 겨눔. 흰 공이 그 공에 곧장 닿고, 맞은 공의 짧은 선이 고양이의 배에 닿는 것만 찾는다.</summary>
        /// <param name="near">공이 구멍에서 이보다 가까워야 한다 (당구대의 단위).</param>
        protected bool TryFindShotInto(int pocket, double near, out Vector2 toward)
        {
            // 너무 얇게 맞으면 공의 선이 짧아 무엇을 노렸는지 안 보인다
            const float LeastFull = 0.7f;
            const double Slack = 1e-3;
            toward = default;
            BallSet balls = Play.Match.Balls;
            Pocket hole = Play.Setup.Table.PocketAt(pocket);
            double radius = Play.Setup.Tuning.BallRadius;
            var cue = new Vector2((float)balls.X(BallSet.Cue), (float)balls.Y(BallSet.Cue));
            (double wasX, double wasY) = (Play.AimX, Play.AimY);
            bool isFound = false;
            for (int ball = 1; ball < balls.Count && !isFound; ball++)
            {
                if (!balls.IsOn(ball) || !hole.IsWithin(balls.X(ball), balls.Y(ball), near)) continue;
                var place = new Vector2((float)balls.X(ball), (float)balls.Y(ball));
                Vector2 into = (new Vector2((float)hole.X, (float)hole.Y) - place).normalized;
                toward = (place - into * (float)(2.0 * radius) - cue).normalized;
                if (Vector2.Dot(toward, into) < LeastFull) continue;
                Play.Aim(toward.x, toward.y);
                ShotPreview preview = Play.Preview;
                isFound = preview.Hit == ShotEventKind.Ball && preview.HitIndex == ball && hole.IsWithin(preview.ObjectEndX, preview.ObjectEndY, Play.Setup.Tuning.CatRadius + radius + Slack);
            }

            Play.Aim(wasX, wasY);
            return isFound;
        }

        protected static void AgreeThatItFits(TMP_Text line)
        {
            line.ForceMeshUpdate();
            Assert.AreEqual(1, line.textInfo.lineCount, line.text);
            Assert.IsFalse(line.isTextOverflowing, line.text);

            // 줄을 안 바꾸는 글은 상자 밖으로 나가도 넘쳤다고 하지 않는다
            Assert.LessOrEqual(line.textBounds.size.x, line.rectTransform.rect.width + 0.5f, line.text);
        }

        protected static PoolBot MindOf(MatchPlay play, BotStyle style = null)
        {
            // 보통 솜씨의 눈 (허브 §6.5)
            return new PoolBot(play.Setup, style ?? BotStyle.Sight(), new Hand(0.3, 3.0, 0.08));
        }
    }
}
#endif
