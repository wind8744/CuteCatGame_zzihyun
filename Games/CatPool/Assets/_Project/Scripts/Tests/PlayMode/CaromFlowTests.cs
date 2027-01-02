#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Scenes;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>사구와 삼구 한 판을 손가락만으로 처음부터 끝까지 친다 (M2 §8 S2, S3). 치면서 미리보기와 상대의 예고가 정말이었는지, 프레임이 할당하지 않는지를 본다.</summary>
    public sealed class CaromFlowTests : CaromTestBase
    {
        private const int MostSetPasses = 40;
        private const int MostDraws = 80;

        private static readonly Vector2Int[] s_phones = { new Vector2Int(640, 1136), new Vector2Int(1170, 2532) };

        private int _previews;
        private double _farthest;
        private int _forecasts;
        private int _ofRival;
        private bool _hasForecast;
        private CaromBotShot _forecast;

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Match_ByTouchAlone_IsPlayedToTheEnd([ValueSource(nameof(s_phones))] Vector2Int size, [Values] bool isWon, [Values] CaromGame game)
        {
            _previews = 0;
            _farthest = 0.0;
            _forecasts = 0;
            _ofRival = 0;
            _hasForecast = false;
            yield return OpenCarom(7, size.x, size.y, size.x == 640);

            // 사구는 모찌, 삼구는 이길 때 나비, 질 때 까미다: 상대 셋이 모두 진짜 화면을 지난다
            if (game == CaromGame.Three) Opener.Open(isWon ? 1 : 2, game, 1, 7, CaromPlay.Me);
            var draws = new GameObject(nameof(DrawWatch)).AddComponent<DrawWatch>();
            var points = new int[CaromMatch.Sides];
            Carom.Happened += moment =>
            {
                if (moment.Kind == CaromMomentKind.Scored) points[moment.Side]++;
                if (moment.Kind == CaromMomentKind.Struck && moment.Side == CaromPlay.Rival) _ofRival++;
            };
            CaromBot mind = MyMind();
            const int MostTurns = 300;
            int turns = 0;
            while (Round.Stage != CaromStage.Over)
            {
                Assert.Less(turns++, MostTurns, "판이 끝나지 않는다");
                if (Round.Stage == CaromStage.Seat) yield return ChooseSeat(mind, isWon);
                else if (Round.Stage == CaromStage.Aim) yield return TakeShot(mind, isWon);
                else yield return WatchRival();
            }

            Assert.AreEqual(isWon ? CaromPlay.Me : CaromPlay.Rival, Round.Match.Winner);
            for (int side = 0; side < CaromMatch.Sides; side++)
            {
                Assert.AreEqual(Round.Match.ScoreOf(side), points[side], "종이 울린 횟수와 점수");
                Assert.AreEqual(points[side], Round.ScoreOf(side), "칠판의 점수");
            }

            TestContext.WriteLine($"{game} {size.x}x{size.y}: {points[0]} 대 {points[1]}, 샷 {Round.Match.ShotCount}. 첫 공이 미리보기와 같은 내 샷 {_previews}, 길에서 가장 먼 점 {_farthest:E1}, 예고와 같은 상대의 샷 {_forecasts}/{_ofRival}. SetPass {draws.MostSetPasses}, 그리기 {draws.MostDraws}");

            // 지는 판은 빈 데로 민다. 공에 닿는 미리보기는 이기는 판에서 본다.
            if (isWon) Assert.Greater(_previews, 0);
            if (game == CaromGame.Four) Assert.Greater(_forecasts, 0);
            Assert.Less(_farthest, 1e-5, "미리보기가 본게임과 다른 길이다");
            Assert.Greater(draws.MostDraws, 0);
            Assert.LessOrEqual(draws.MostSetPasses, MostSetPasses);
            Assert.LessOrEqual(draws.MostDraws, MostDraws);

            // 결과의 띠에서 한 판 더, 그리고 구슬판을 지나 나가기. 이겼으면 다시 대신 다음 구슬이다.
            yield return WaitUntil(() => GameObject.Find("BeadsButton") != null, "결과");
            yield return Press(isWon ? "NextBeadButton" : "AgainButton");
            Assert.AreNotEqual(CaromStage.Over, Round.Stage);
            Assert.AreEqual(0, Round.ScoreOf(CaromPlay.Me) + Round.ScoreOf(CaromPlay.Rival));
            Assert.IsNull(GameObject.Find("BeadsButton"));
            yield return Press("MenuButton");
            yield return Press("BeadsBackButton");
            yield return WaitForScene(SceneNames.Title);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Frames_OfAMatch_AllocateNothing([Values(5, 6, 8)] int seed, [Values] CaromGame game)
        {
            yield return OpenCarom((ulong)seed);
            Opener.Open(0, game, 1, (ulong)seed, CaromPlay.Me);
            var allocations = new GameObject(nameof(FrameAllocations)).AddComponent<FrameAllocations>();
            MarkSaves(allocations);
            CaromBot mind = MyMind();

            // 할당이 났을 때 무슨 일의 뒤였는지 적는다
            const int MostMoments = 4096;
            var kinds = new CaromMomentKind[MostMoments];
            var frames = new int[MostMoments];
            int moments = 0;
            Carom.Happened += moment =>
            {
                if (moments >= MostMoments) return;
                kinds[moments] = moment.Kind;
                frames[moments++] = allocations.Frames;
            };

            // 처음 지나는 길은 JIT 와 소리의 준비가 섞인다: 센 샷과 약한 샷, 상대의 차례까지 한 번씩 지난 뒤에 잰다.
            // 한 프로세스에서 한 번뿐인 것이다 (차례를 바꿔 다른 씨앗을 먼저 돌리면 같은 판이 0 이다).
            for (int i = 0; i < 6; i++)
            {
                yield return WaitForMyTurn();
                if (Round.Stage == CaromStage.Over) Opener.Open(0, game, 1, (ulong)seed + 100, CaromPlay.Me);
                else if (Round.Stage == CaromStage.Aim) yield return TakeShot(mind, i % 2 == 0);
                else yield return ChooseSeat(mind, true);
            }

            CueCatWarmUp.Once(TablePlan.Of(Round.Setup.Table, Round.Setup.Tuning.BallRadius), Carom.Shapes);
            Opener.Open(0, game, 1, (ulong)seed, CaromPlay.Me);
            yield return WaitForMyTurn();
            allocations.IsOn = true;
            int decisions = 0;
            int moves = 0;
            Carom.Happened += moment => moves += moment.Kind == CaromMomentKind.Seated && moment.Side == CaromPlay.Me ? 1 : 0;
            for (int i = 0; i < 14 && Round.Stage != CaromStage.Over; i++)
            {
                if (Round.Stage == CaromStage.Aim)
                {
                    yield return TakeShot(mind, i % 3 == 0);
                    decisions |= 1;
                }
                else
                {
                    yield return ChooseSeat(mind, true);
                    decisions |= 2;
                }

                // 판이 끝나는 프레임에는 글이 있다
                yield return WaitUntil(() => Round.Match.Phase == CaromPhase.Over || Round.Stage == CaromStage.Aim || Round.Stage == CaromStage.Seat, "내 차례");
                if (Round.Match.Phase == CaromPhase.Over) break;
            }

            allocations.IsOn = false;
            TestContext.WriteLine(allocations.Report);
            for (int i = 0; i < moments && allocations.Count > 0; i++)
            {
                if (Math.Abs(frames[i] - allocations.FirstFrame) < 60) TestContext.WriteLine(frames[i] + " " + kinds[i]);
            }

            Assert.AreEqual(game == CaromGame.Four ? 3 : 1, decisions, "전제: 친 것과, 사구면 고른 자리가 있다");
            Assert.Greater(moves, 0, "전제: 옮겨 앉았다");
            Assert.Greater(allocations.Frames, 200);
            Assert.AreEqual(0, allocations.Count, allocations.Report);
            AssertSavesStaySmall(allocations);
        }

        // 이기는 판은 좋은 눈이 고른 샷이고, 지는 판은 아무 데로나 살살 민다
        private IEnumerator TakeShot(CaromBot mind, bool isGood)
        {
            if (Round.Setup.Game == CaromGame.Three)
            {
                int seat = mind.ChooseSeat(Round.Match);
                if (isGood && seat != Round.Match.SeatOf(CaromPlay.Me))
                {
                    yield return SitAt(seat);
                    Assert.AreEqual(seat, Round.Match.SeatOf(CaromPlay.Me), "겨누며 톡 했는데 안 옮겼다");
                    Assert.AreEqual(CaromStage.Aim, Round.Stage);
                }
            }

            CaromShot shot = isGood ? mind.ChooseShot(Round.Match).Shot : CaromShot.Toward(Round.AimY, -Round.AimX, 0.15, 0.3, 0.3);
            yield return AimTo(shot.DirectionX, shot.DirectionY);
            if (!shot.IsCentre) yield return TipTo(new Vector2((float)shot.TipX, (float)shot.TipY));
            double power = Math.Max(0.06, shot.Power);
            yield return Pull(power);
            CaromPreview preview = Round.Preview;
            int hit = preview.Hit;
            double ghostX = preview.PointX(preview.GhostIndex);
            double ghostY = preview.PointY(preview.GhostIndex);
            int cue = CaromBalls.OwnOf(CaromPlay.Me);
            var path = new (double X, double Y)[preview.PointCount];
            for (int i = 0; i < path.Length; i++) path[i] = (preview.PointX(i), preview.PointY(i));
            yield return LetGo(power);
            Assert.AreEqual(CaromStage.Roll, Round.Stage, "치지 못했다");
            List<(double X, double Y)> rolled = RolledPathOf(cue);
            foreach ((double x, double y) in path) _farthest = Math.Max(_farthest, DistanceToPath(rolled, x, y));
            if (hit == CaromBalls.None) yield break;
            for (int i = 0; i < Round.Record.EventCount; i++)
            {
                CaromEvent happened = Round.Record.EventAt(i);
                if (happened.Kind == CaromEventKind.Cushion || (happened.Ball != cue && happened.Other != cue)) continue;
                Assert.AreEqual(hit, happened.Ball == cue ? happened.Other : happened.Ball, "미리보기와 다른 공에 닿았다");
                Assert.AreEqual(ghostX, happened.Ball == cue ? happened.X : happened.OtherX, "유령 공의 자리");
                Assert.AreEqual(ghostY, happened.Ball == cue ? happened.Y : happened.OtherY, "유령 공의 자리");
                _previews++;
                yield break;
            }

            Assert.Fail("미리보기는 공에 닿는데 샷은 안 닿았다");
        }

        // 미리보기의 점이 본게임의 공이 정말 지난 길에서 얼마나 떨어져 있나. 박자 사이에 부딪힌 자리는 기록의 사건에 있다: 그것도 길의 꼭짓점이다.
        private static double DistanceToPath(List<(double X, double Y)> path, double x, double y)
        {
            double least = double.PositiveInfinity;
            for (int i = 1; i < path.Count; i++)
            {
                double wayX = path[i].X - path[i - 1].X;
                double wayY = path[i].Y - path[i - 1].Y;
                double squared = wayX * wayX + wayY * wayY;
                double share = squared > 0.0 ? Math.Max(0.0, Math.Min(1.0, ((x - path[i - 1].X) * wayX + (y - path[i - 1].Y) * wayY) / squared)) : 0.0;
                double apartX = x - path[i - 1].X - wayX * share;
                double apartY = y - path[i - 1].Y - wayY * share;
                least = Math.Min(least, apartX * apartX + apartY * apartY);
            }

            return Math.Sqrt(least);
        }

        private List<(double X, double Y)> RolledPathOf(int ball)
        {
            var path = new List<(double X, double Y)>();
            int next = 0;
            for (int i = 0; i <= Round.Record.Ticks; i++)
            {
                double time = i * Round.Setup.TickTime;
                for (; next < Round.Record.EventCount && Round.Record.EventAt(next).Time <= time; next++)
                {
                    CaromEvent happened = Round.Record.EventAt(next);
                    if (happened.Ball == ball) path.Add((happened.X, happened.Y));
                    else if (happened.Kind != CaromEventKind.Cushion && happened.Other == ball) path.Add((happened.OtherX, happened.OtherY));
                }

                Round.Record.PositionAt(ball, time, out double x, out double y);
                path.Add((x, y));
            }

            return path;
        }

        // 자리 하나를 눌러 상대가 거기서 무엇을 칠지 보고, 눈이 고른 자리에 앉는다
        private IEnumerator ChooseSeat(CaromBot mind, bool isGood)
        {
            int seat = isGood ? mind.ChooseSeat(Round.Match) : Round.Match.SeatOf(CaromPlay.Me);
            yield return Touch(TouchPhase.Began, Carom.Hand.SeatPixel(seat));
            yield return WaitUntil(() => Round.TryGetLook(out _), "눈길");
            Assert.AreEqual(seat, Round.HeldSeat);
            Round.TryGetLook(out _forecast);
            _hasForecast = true;
            for (float until = Time.unscaledTime + 0.6f; Time.unscaledTime < until;) yield return null;
            yield return Touch(TouchPhase.Ended, Carom.Hand.SeatPixel(seat));
            Assert.AreEqual(CaromStage.Seat, Round.Stage, "들여다보기만 했는데 앉았다");
            yield return SitAt(seat);
            Assert.AreEqual(seat, Round.Match.SeatOf(CaromPlay.Me));
            Assert.AreNotEqual(CaromStage.Seat, Round.Stage);
        }

        // 상대의 차례는 화면을 눌러 빨리 감는다
        private IEnumerator WatchRival()
        {
            var middle = new Vector2(Phone.Width * 0.5f, Phone.Height * 0.5f);
            yield return Touch(TouchPhase.Began, middle);
            while (Round.Stage != CaromStage.Aim && Round.Stage != CaromStage.Seat && Round.Stage != CaromStage.Over)
            {
                if (Round.Stage == CaromStage.RivalAim && _hasForecast)
                {
                    Assert.IsTrue(Round.TryGetLook(out CaromBotShot look));
                    Assert.AreEqual(_forecast.Shot.DirectionX, look.Shot.DirectionX, "예고와 다른 쪽");
                    Assert.AreEqual(_forecast.Shot.DirectionY, look.Shot.DirectionY, "예고와 다른 쪽");
                    Assert.AreEqual(_forecast.Shot.Power, look.Shot.Power, "예고와 다른 세기");
                    Assert.AreEqual((_forecast.Shot.TipX, _forecast.Shot.TipY), (look.Shot.TipX, look.Shot.TipY), "예고와 다른 당점");
                    Assert.AreEqual((_forecast.First, _forecast.Second), (look.First, look.Second), "예고와 다른 공");
                    Assert.AreEqual(look.Shot.DirectionX, Round.AimX, "그은 선이 그 샷이 아니다");
                    _hasForecast = false;
                    _forecasts++;
                }

                yield return Touch(TouchPhase.Moved, middle);
            }

            yield return Touch(TouchPhase.Ended, middle);
        }
    }
}
#endif
