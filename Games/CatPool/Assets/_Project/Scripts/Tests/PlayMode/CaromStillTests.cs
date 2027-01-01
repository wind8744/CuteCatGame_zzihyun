#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// 옆 당구대의 이해 시험의 정지 화면 열두 장 (M2 §8 S3, StillQuestionTests 와 같은 짜임). CATPOOL_STILLS_DIR 를 주면 그 아래 carom 폴더에 그림과 질문을, carom-answers 에 정답을 쓴다.
    /// 정답은 전부 규칙에서 뽑는다: 국면을 베껴 실제로 쳐 보거나 앉아 본다.
    /// </summary>
    public sealed class CaromStillTests : CaromTestBase
    {
        private const string DirVariable = "CATPOOL_STILLS_DIR";
        private const int Questions = 12;

        private readonly StringBuilder _questions = new StringBuilder();
        private readonly StringBuilder _answers = new StringBuilder();
        private string _folder;
        private int _number;
        private CaromBot _mind;

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Stills_WithQuestionsAndAnswers()
        {
            string folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(folder)) Assert.Ignore(DirVariable + " 이 없다");
            _folder = Path.Combine(folder, "carom");
            Directory.CreateDirectory(_folder);
            Directory.CreateDirectory(_folder + "-answers");
            _questions.AppendLine("그림마다 답한다. 공은 색으로 말하고, 같은 색이 둘이면 자리(더 왼쪽, 더 위 …)로 가른다. 그림에서 알 수 없으면 알 수 없다고 적는다.\n");
            _answers.AppendLine("규칙에서 뽑은 정답. 자리는 당구대의 왼쪽 아래에서 잰 몫이다. 공의 길은 그 겨눔, 그 당점, 세기 50 % 로 정말 쳐 본 결과다.\n");

            yield return Seen(0, CaromGame.Four, 41, IsHeldAndOpen, "지금 내가 친다. 점수를 내려면 어느 공을 먼저 맞혀야 하나? 아무거나 먼저 맞혀도 되나? 그 까닭은?", TellHeld);
            yield return Seen(2, CaromGame.Three, 52, () => IsCountedFirst(CaromJudgeWorth.Front), "이대로 치면 내 공이 처음 부딪히는 쿠션은 몇으로 세나? 왜 그런가?", TellCushions);
            yield return Seen(0, CaromGame.Four, 63, () => IsSeatWithLook() && Look().First != Look().Second && Look().IsFound, "지금 내가 할 일은 무엇인가? 내가 지금 자리에 그대로 있으면 저쪽은 다음에 어느 두 공을 어떤 차례로 노리나?", TellLook);
            yield return Tipped(1, CaromGame.Four, 74, new Vector2(0f, -0.85f), "이 당점으로 이대로 치면 내 공은 빨간 공을 맞힌 뒤 어느 쪽으로 가나? 공의 어디를 치려는 것인가?", () => Round.Preview.Hit >= CaromBalls.FirstRed && Round.Preview.Hit == Round.HeldBall && IsBack());
            yield return Seen(1, CaromGame.Three, 85, () => IsRolling(CaromPlay.Me) && Round.CushionsNow == 2 && Round.SecondTouched == CaromBalls.None && Round.StageTime > 0.5, "공이 구르는 중이다. 지금까지 쿠션을 몇으로 셌나? 점수가 되려면 둘째 공에 닿기 전에 모두 몇이어야 하나?", TellCount, true);
            yield return Seen(0, CaromGame.Four, 96, () => IsMissed(CaromPlay.Me, CaromMiss.HeldBall), "방금 공이 모두 멎었다. 누가 쳤고, 왜 점수가 아니었나?", TellMiss, true);
            yield return Held(1, CaromGame.Four, 107, "내가 자리 하나를 손가락으로 꾹 누르고 있다. 여기 앉으면 내 고양이는 어느 공을 잡나? 그때 저쪽은 어느 두 공을 어떤 차례로 노리나?");
            yield return Seen(2, CaromGame.Three, 118, () => IsCountedFirst(CaromJudgeWorth.Plain) && Round.Preview.CushionCount > 1, "이대로 치면 선이 보이는 데까지 쿠션은 모두 몇으로 세어지나?", TellCushions);
            yield return Seen(1, CaromGame.Four, 129, () => Round.Stage == CaromStage.RivalAim && Round.StageTime > 0.45 && Round.Preview.Hit != CaromBalls.None, "지금은 누구의 차례인가? 곧 어느 공이 먼저 맞나?", TellRival, true);
            yield return Tipped(1, CaromGame.Three, 140, new Vector2(0.85f, 0f), "공의 어디를 치려는 것인가? 당점을 가운데로 옮긴다면 첫 쿠션에서 꺾인 뒤의 길이 지금과 같을까, 다를까? 지금은 첫 쿠션에서 어느 쪽으로 꺾여 나가나?", () => Round.Preview.Hit != CaromBalls.None && Round.Preview.CushionCount > 0 && IsBefore());
            yield return Seen(0, CaromGame.Four, 151, () => IsMissed(CaromPlay.Rival, CaromMiss.OneBall) || IsMissed(CaromPlay.Rival, CaromMiss.NoBall), "방금 공이 모두 멎었다. 누가 쳤고, 왜 점수가 아니었나?", TellMiss, true);
            yield return Seen(1, CaromGame.Three, 162, () => IsMissed(CaromPlay.Me, CaromMiss.FewCushions), "방금 공이 모두 멎었다. 빨간 공과 저쪽 공에 둘 다 닿았는데 왜 점수가 아니었나? 몇이 모자랐나?", TellMiss, true);

            Assert.AreEqual(Questions, _number);
            File.WriteAllText(Path.Combine(_folder, "questions.md"), _questions.ToString());
            File.WriteAllText(Path.Combine(_folder + "-answers", "answers.md"), _answers.ToString());
        }

        private enum CaromJudgeWorth
        {
            Plain = 1,
            Front = 2,
        }

        // 봇끼리 쳐 나가다 바라던 국면이 나오면 남긴다
        private IEnumerator Seen(int rival, CaromGame game, ulong seed, Func<bool> isWanted, string question, Action tell, bool isPassing = false)
        {
            const int MostMatches = 60;
            for (int i = 0; i < MostMatches; i++)
            {
                FreshStart(SystemLanguage.Korean);
                yield return OpenCarom();
                Opener.Open(rival, game, 1, seed + (ulong)i * 1000UL, CaromPlay.Me);
                _mind = CaromBot.Of(Carom.Hall.Rivals[0].ToRival(), Round.Setup, Carom.Hall.NormalHand.ToHand());
                while (Round.Stage != CaromStage.Over)
                {
                    if (isWanted())
                    {
                        yield return Save(question, isPassing);
                        tell();
                        yield break;
                    }

                    if (Round.Stage == CaromStage.Seat && !Round.TryGetLook(out _)) yield return null;
                    else if (Round.Stage == CaromStage.Aim || Round.Stage == CaromStage.Seat) Decide();
                    yield return null;
                }
            }

            Assert.Fail("국면이 나오지 않았다: " + question);
        }

        // 그 당점으로 여러 쪽을 겨눠 보고 바라던 길이 나오면 남긴다
        private IEnumerator Tipped(int rival, CaromGame game, ulong seed, Vector2 tip, string question, Func<bool> isWanted)
        {
            yield return Seen(
                rival,
                game,
                seed,
                () =>
                {
                    if (Round.Stage != CaromStage.Aim) return false;
                    Carom.Hand.PutTip(tip);
                    return FindAim(isWanted);
                },
                question,
                () => TellTip(tip));
        }

        private IEnumerator Held(int rival, CaromGame game, ulong seed, string question)
        {
            yield return Seen(
                rival,
                game,
                seed,
                () =>
                {
                    if (!IsSeatWithLook()) return false;
                    for (int seat = 0; seat < Round.Setup.Table.SeatCount; seat++)
                    {
                        if (seat == Round.Match.SeatOf(CaromPlay.Me) || !Round.Match.CanSit(seat) || !Round.Mind.TryGetLook(seat, out CaromBotShot look) || !look.IsFound) continue;
                        Round.HoldSeat(seat);
                        if (Round.Trial.HeldBy(CaromPlay.Me) != CaromBalls.None) return true;
                    }

                    Round.HoldSeat(CaromMatch.NoSeat);
                    return false;
                },
                question,
                () =>
                {
                    _answers.AppendLine("- 내 고양이가 잡는 공: " + Name(Round.Trial.HeldBy(CaromPlay.Me), Round.Trial.Balls));
                    TellLook();
                });
        }

        private bool FindAim(Func<bool> isWanted)
        {
            const int Ways = 360;
            for (int i = 0; i < Ways; i++)
            {
                double angle = i * 2.0 * Math.PI / Ways;
                Round.Aim(Math.Sin(angle), Math.Cos(angle));
                if (isWanted()) return true;
            }

            return false;
        }

        private IEnumerator Save(string question, bool isPassing)
        {
            // 지나가는 국면은 한 프레임만 기다리고, 서 있는 국면은 움직이던 것이 멎기를 기다린다
            if (isPassing) yield return null;
            else yield return Wait(0.9f);
            string name = (++_number).ToString("00");
            Phone.SavePng(Path.Combine(_folder, name + ".png"));
            _questions.AppendLine("- **" + name + ".png** " + question);
            _answers.AppendLine("\n## " + name);
        }

        private void Decide()
        {
            if (Round.Stage == CaromStage.Seat)
            {
                Round.Sit(_mind.ChooseSeat(Round.Match));
                return;
            }

            CaromShot shot = _mind.Tremble(Round.Match, _mind.ChooseShot(Round.Match));
            Round.Aim(shot.DirectionX, shot.DirectionY);
            Carom.Hand.PutTip(new Vector2((float)shot.TipX, (float)shot.TipY));
            Carom.Shoot(shot.Power);
        }

        private bool IsHeldAndOpen() => Round.Stage == CaromStage.Aim && Round.HeldBall != CaromBalls.None;

        private bool IsSeatWithLook() => Round.Stage == CaromStage.Seat && Round.TryGetLook(out _);

        private bool IsRolling(int side) => Round.Stage == CaromStage.Roll && Round.Match.LastShot.Shooter == side;

        // 칠판이 까닭 대신 "조금 약했다" 고 하는 샷은 묻지 않는다: 묻는 까닭이 화면에 없다
        private bool IsMissed(int side, CaromMiss miss) => Round.Stage == CaromStage.Hush && !Round.WasSoft && Round.Match.LastShot.Shooter == side && Round.Match.LastShot.Miss == miss;

        private CaromBotShot Look()
        {
            Assert.IsTrue(Round.TryGetLook(out CaromBotShot look));
            return look;
        }

        private bool IsCountedFirst(CaromJudgeWorth worth)
        {
            return Round.Stage == CaromStage.Aim && FindAim(() => Round.Preview.CushionCount > 0 && Round.Preview.CushionAt(0).Worth == (int)worth && Round.Preview.Hit != CaromBalls.None);
        }

        // 정면으로 맞힌 내 공이 되돌아오나
        private bool IsBack()
        {
            const double Back = -0.8;
            CaromPreview line = Round.Preview;
            double x = line.PointX(line.PointCount - 1) - line.PointX(line.GhostIndex);
            double y = line.PointY(line.PointCount - 1) - line.PointY(line.GhostIndex);
            double length = Math.Sqrt(x * x + y * y);
            return line.CushionCount == 0 && length > 0.05 && (x * Round.AimX + y * Round.AimY) / length < Back;
        }

        // 첫 공보다 쿠션이 먼저다
        private bool IsBefore()
        {
            CaromPreview line = Round.Preview;
            ref readonly CaromEvent first = ref line.CushionAt(0);
            for (int i = 0; i < line.GhostIndex; i++) if (Math.Abs(line.PointX(i) - first.X) + Math.Abs(line.PointY(i) - first.Y) < 1e-6) return true;
            return false;
        }

        private void TellHeld()
        {
            _answers.AppendLine("- 먼저 맞힐 공: " + Name(Round.HeldBall, Round.Match.Balls) + ". 저쪽 고양이가 앞발로 잡고 있어서다. 아무거나 먼저 맞히면 안 된다: 잡힌 공을 나중에 맞히면 점수가 아니다.");
        }

        private void TellCushions()
        {
            CaromPreview line = Round.Preview;
            int count = 0;
            for (int i = 0; i < line.CushionCount; i++)
            {
                CaromEvent cushion = line.CushionAt(i);
                count += cushion.Worth;
                _answers.AppendLine("- 쿠션 " + (i + 1) + " " + Place(cushion.X, cushion.Y) + ": " + cushion.Worth + " 로 센다" + (cushion.Worth > 1 ? " (내 고양이 앞이라서)" : string.Empty) + ". 여기까지 " + count);
            }

            _answers.AppendLine("- 필요한 수: " + Round.Setup.Cushions + ". 보이는 데까지 모자란 수: " + Math.Max(0, Round.Setup.Cushions - count));
        }

        private void TellLook()
        {
            CaromBotShot look = Look();
            CaromBalls balls = Round.HeldSeat == CaromMatch.NoSeat ? Round.Match.Balls : Round.Trial.Balls;
            _answers.AppendLine("- 할 일: 자리 고르기. 저쪽이 노리는 차례: 먼저 " + Name(look.First, balls) + ", 그다음 " + Name(look.Second, balls));
        }

        private void TellCount()
        {
            _answers.AppendLine("- 지금까지 " + Round.CushionsNow + ", 필요한 수 " + Round.Setup.Cushions);
        }

        private void TellMiss()
        {
            CaromOutcome shot = Round.Match.LastShot;
            _answers.AppendLine("- 친 쪽: " + (shot.Shooter == CaromPlay.Me ? "나" : "저쪽") + ". 까닭: " + shot.Miss + (shot.Miss == CaromMiss.FewCushions ? " (센 쿠션 " + shot.Cushions + ", 필요한 수 " + Round.Setup.Cushions + ")" : string.Empty));
        }

        private void TellRival()
        {
            _answers.AppendLine("- 저쪽의 차례. 먼저 맞을 공: " + Name(Round.Preview.Hit, Round.Match.Balls));
        }

        private void TellTip(Vector2 tip)
        {
            CaromPreview line = Round.Preview;
            _answers.AppendLine("- 당점: " + (tip.y < 0f ? "가운데보다 아래" : "가운데보다 오른쪽"));
            _answers.AppendLine("- 먼저 닿는 공: " + Name(line.Hit, Round.Match.Balls) + ". 겨눈 쪽 " + Way(Round.AimX, Round.AimY) + ", 선이 끝나는 쪽 " + Way(line.PointX(line.PointCount - 1) - line.PointX(line.GhostIndex), line.PointY(line.PointCount - 1) - line.PointY(line.GhostIndex)));
            if (line.CushionCount == 0) return;
            (double x, double y) = AfterCushion();
            _answers.AppendLine("- 첫 쿠션 " + Place(line.CushionAt(0).X, line.CushionAt(0).Y) + " 에서 나가는 쪽: " + Way(x, y));
            Carom.Hand.PutTip(Vector2.zero);
            if (Round.Preview.CushionCount == 0) return;
            (x, y) = AfterCushion();
            _answers.AppendLine("- 당점이 가운데면: " + Way(x, y) + ". 다르다");
        }

        private (double X, double Y) AfterCushion()
        {
            const double Far = 0.1;
            CaromPreview line = Round.Preview;
            CaromEvent cushion = line.CushionAt(0);
            bool isPast = false;
            for (int i = 0; i < line.PointCount; i++)
            {
                double x = line.PointX(i) - cushion.X;
                double y = line.PointY(i) - cushion.Y;
                if (Math.Abs(x) + Math.Abs(y) < 1e-6) isPast = true;
                if (isPast && Math.Sqrt(x * x + y * y) > Far) return (x, y);
            }

            return (0.0, 0.0);
        }

        private string Name(int ball, CaromBalls balls)
        {
            if (ball == CaromBalls.None) return "없음";
            string place = " " + Place(balls.X(ball), balls.Y(ball));
            if (!CaromBalls.IsRed(ball)) return (ball == CaromPlay.Me ? "내 공" : "저쪽 공") + place;
            if (Round.Setup.Game == CaromGame.Three) return "빨간 공" + place;
            int other = ball == CaromBalls.FirstRed ? ball + 1 : ball - 1;
            return (balls.X(ball) < balls.X(other) ? "왼쪽" : "오른쪽") + " (" + (balls.Y(ball) > balls.Y(other) ? "더 위" : "더 아래") + ") 빨간 공" + place;
        }

        private string Place(double x, double y) => "(가로 " + (x / Round.Setup.Table.Width * 100.0).ToString("0") + " %, 아래에서 " + (y / Round.Setup.Table.Length * 100.0).ToString("0") + " %)";

        private static string Way(double x, double y)
        {
            string[] names = { "위", "오른쪽 위", "오른쪽", "오른쪽 아래", "아래", "왼쪽 아래", "왼쪽", "왼쪽 위" };
            if (x * x + y * y < 1e-8) return "거의 멎는다";
            double angle = Math.Atan2(x, y) * 180.0 / Math.PI;
            return names[((int)Math.Round(angle / 45.0) + 8) % 8] + " (위에서 시계 방향 " + ((angle + 360.0) % 360.0).ToString("0") + "도)";
        }
    }
}
#endif
