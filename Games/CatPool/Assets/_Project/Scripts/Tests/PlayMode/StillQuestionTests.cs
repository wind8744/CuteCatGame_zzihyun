#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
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
    /// 이해 시험의 정지 화면 열두 장 (M1 관문 B). CATPOOL_STILLS_DIR 를 주면 그 폴더에 그림과 질문을, 이름 끝에 -answers 를 붙인 옆 폴더에 정답을 쓴다.
    /// 정답은 전부 규칙(PoolMatch)에서 뽑는다: 국면을 베껴 실제로 쳐 보거나 앉아 본다.
    /// </summary>
    public sealed class StillQuestionTests : MatchTestBase
    {
        private const string DirVariable = "CATPOOL_STILLS_DIR";
        private const string QuestionsFile = "questions.md";
        private const double TestPower = 0.6;
        private static readonly string[] s_colors = { "흰 공", "노란 공", "파란 공", "빨간 공", "보라 공", "주황 공", "초록 공", "갈색 공", "검은 공", "분홍 공" };
        private static readonly string[] s_holes = { "왼쪽 아래", "왼쪽 가운데", "왼쪽 위", "오른쪽 위", "오른쪽 가운데", "오른쪽 아래" };

        private readonly StringBuilder _questions = new StringBuilder();
        private readonly StringBuilder _answers = new StringBuilder();
        private string _folder;
        private PoolMatch _trial;
        private int _number;
        private int _trialPocket;

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Stills_WithQuestionsAndAnswers()
        {
            _folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_folder)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_folder);
            Directory.CreateDirectory(_folder + "-answers");
            _questions.AppendLine("그림마다 답한다. 나는 주황이고 상대는 파랑이다. 공은 색으로, 구멍은 자리(왼쪽 위, 왼쪽 가운데 …)로 말한다.\n");
            _answers.AppendLine("Sim 에서 뽑은 정답. 맞은 공의 길은 그 방향으로 세기 60 % 로 정말 쳐 본 결과다.\n");

            // 미리보기: 맞은 공이 열린 구멍으로, 막힌 구멍으로, 흰 공이 쿠션으로
            const string Path = "내가 이대로 치면 흰 공은 무엇에 먼저 닿나? 그것이 공이면, 맞은 공은 어느 쪽으로 가나? 가는 쪽에 구멍이 있으면 어느 구멍이고, 거기에 떨어질 수 있나?";
            yield return Aimed(2, 21, () => PotsWith(out _), Path);
            yield return Aimed(3, 33, () => RunsIntoCat(0), Path);
            yield return Aimed(1, 14, () => RunsIntoCat(1), Path);
            yield return Aimed(4, 52, FirstIsCushion, "내가 이대로 치면 흰 공은 무엇에 먼저 닿나? 닿은 뒤 흰 공은 어느 쪽으로 가나?");

            // 떨어질 공
            const string Drops = "공이 모두 지금 자리에 멎어 있다. 지금 앞발이 나온다면, 내 고양이와 상대 고양이는 저마다 무엇을 떨어뜨리나? (없으면 없다)";
            yield return Seen(1, 5, () => Play.Stage == PlayStage.Hush && IsColor(Play.DropOf(0)) && Play.DropOf(1) == BallSet.None, Drops, TellDrops);
            yield return Seen(3, 6, () => Play.Stage == PlayStage.Hush && ((IsColor(Play.DropOf(0)) && CountInReach(0) > 1) || (IsColor(Play.DropOf(1)) && CountInReach(1) > 1)), Drops, TellDrops);
            yield return Seen(2, 7, () => Play.Stage == PlayStage.Hush && (Play.DropOf(0) == BallSet.Cue || Play.DropOf(1) == BallSet.Cue), Drops, TellDrops);

            // 자리와 눈길
            const string Seats = "지금 내가 할 일은 무엇인가? 내가 앉을 수 있는 구멍을 모두 말하라. 파란 세모들은 무엇을 말하나?";
            yield return Seen(1, 8, () => IsSeatWithLook() && LookPocket() != PoolMatch.NoSeat, Seats, TellSeats);
            yield return Held(3, 9, seat => IsColor(Play.Match.InReachFrom(0, seat)));
            yield return Held(1, 10, seat => LookPocketAt(Play.Match.SeatOf(0)) == seat);
            yield return Seen(4, 11, () => Play.Stage == PlayStage.Seat, "지금 내가 할 일은 무엇인가? 내가 앉을 수 있는 구멍을 모두 말하라. 어느 구멍이 막혀 있고 누가 막고 있나?", TellSeats);

            // 상대의 차례
            yield return Seen(3, 12, () => Play.Stage == PlayStage.RivalAim && Play.StageTime > 0.2 && Play.Preview.Hit == ShotEventKind.Ball, "지금은 누구의 차례인가? 무엇을 하려고 하나? 어느 공이 맞고 어느 쪽으로 가나?", TellPath);

            Assert.AreEqual(12, _number);
            File.WriteAllText(System.IO.Path.Combine(_folder, QuestionsFile), _questions.ToString());
            File.WriteAllText(System.IO.Path.Combine(_folder + "-answers", "answers.md"), _answers.ToString());
        }

        // 봇끼리 쳐 나가며 내 차례마다 여러 쪽으로 겨눠 보고, 바라던 국면이 나오면 남긴다
        private IEnumerator Aimed(int hour, ulong seed, Func<bool> isWanted, string question)
        {
            ColdStart(SystemLanguage.Korean);
            yield return OpenMatch(hour, seed);
            PoolBot mind = MindOf(Play);
            _trial = new PoolMatch(Play.Setup);
            while (true)
            {
                yield return WaitForMe();
                Assert.AreNotEqual(PlayStage.Over, Play.Stage, "국면이 나오지 않았다");
                if (Play.Stage == PlayStage.Aim && Play.Match.ShotCount > 0 && FindAim(isWanted)) break;
                Decide(mind, Play);
                yield return null;
            }

            yield return Save(question);
            TellPath();
        }

        private bool FindAim(Func<bool> isWanted)
        {
            const int Ways = 720;
            for (int i = 0; i < Ways; i++)
            {
                double angle = i * 2.0 * Math.PI / Ways;
                Play.Aim(Math.Sin(angle), Math.Cos(angle));
                if (isWanted()) return true;
            }

            return false;
        }

        private IEnumerator Seen(int hour, ulong seed, Func<bool> isWanted, string question, Action tell)
        {
            const int MostMatches = 100;
            for (int i = 0; i < MostMatches; i++)
            {
                ColdStart(SystemLanguage.Korean);
                yield return OpenMatch(hour, seed + (ulong)i * 100UL);
                PoolBot mind = MindOf(Play);
                while (Play.Stage != PlayStage.Over)
                {
                    if (isWanted())
                    {
                        yield return Save(question, false);
                        tell();
                        yield break;
                    }

                    // 자리를 고를 때는 눈길이 떠오를 때까지 기다려 본다
                    if (Play.Stage == PlayStage.Seat && Play.Mind.HasLook && !Play.TryGetLook(out _, out _)) yield return null;
                    else if (Play.Stage == PlayStage.Aim || Play.Stage == PlayStage.Seat) Decide(mind, Play);
                    yield return null;
                }
            }

            Assert.Fail("국면이 나오지 않았다: " + question);
        }

        private IEnumerator Held(int hour, ulong seed, Func<int, bool> isWanted)
        {
            int seat = PoolMatch.NoSeat;
            bool Find()
            {
                if (!IsSeatWithLook()) return false;
                seat = PoolMatch.NoSeat;
                for (int i = 0; i < Play.Setup.Table.PocketCount && seat == PoolMatch.NoSeat; i++)
                {
                    if (i != Play.Match.SeatOf(0) && Play.Match.CanSit(i) && HasLookAt(i) && isWanted(i)) seat = i;
                }

                if (seat == PoolMatch.NoSeat) return false;
                Play.HoldSeat(seat);
                return true;
            }

            yield return Seen(
                hour,
                seed,
                Find,
                "옅은 내 고양이는 손가락으로 누르고 있는 자리다. 떼면 거기 앉는다. 앉으면 어느 구멍이 막히고, 처음부터 열려 있거나 새로 열리는 구멍은 어디인가? 공이 이대로면 내 앞발은 무엇을 떨어뜨리나? 상대는 다음에 무엇을 하려고 하나?",
                () =>
                {
                    TellSeats();
                    TellDrops();
                });
        }

        private IEnumerator Save(string question, bool canSettle = true)
        {
            // 떨어지는 공이나 번쩍임이 남지 않게 한다. 때가 지나가는 국면은 한 프레임만 기다린다.
            const int SettleFrames = 40;
            for (int i = 0; i < (canSettle ? SettleFrames : 1); i++) yield return null;
            string name = (++_number).ToString("00");
            Phone.SavePng(System.IO.Path.Combine(_folder, name + ".png"));
            _questions.AppendLine("- **" + name + ".png** " + question);
            _answers.AppendLine("\n## " + name);
        }

        private static void Decide(PoolBot mind, MatchPlay play)
        {
            if (play.Stage == PlayStage.Seat)
            {
                play.Sit(mind.ChooseSeat(play.Match));
                return;
            }

            Shot shot = mind.Tremble(play.Match, mind.ChooseShot(play.Match));
            play.Aim(shot.DirectionX, shot.DirectionY);
            play.Shoot(shot.Speed / play.Setup.Tuning.MaxSpeed);
        }

        private void TellPath()
        {
            ShotPreview line = Play.Preview;
            string first = line.Hit == ShotEventKind.Ball ? s_colors[line.HitIndex] : line.Hit == ShotEventKind.Cushion ? "쿠션" : line.Hit.ToString();
            _answers.AppendLine("- 차례: " + (Play.Match.Shooter == 0 ? "나" : "상대") + ". 먼저 닿는 것: " + first + " (닿을 때 흰 공 " + Place(line.GhostX, line.GhostY) + ")");
            _answers.AppendLine("- 흰 공이 닿은 뒤: " + Way(line.CueEndX - line.GhostX, line.CueEndY - line.GhostY));
            if (Play.TryGetLook(out int aimed, out int pocketAimed)) _answers.AppendLine("- 세모: " + s_colors[aimed] + (pocketAimed == PoolMatch.NoSeat ? string.Empty : " → " + s_holes[pocketAimed] + " 구멍을 노린다"));
            if (line.Hit != ShotEventKind.Ball) return;
            BallSet balls = Play.Match.Balls;
            _answers.AppendLine("- 맞은 공의 방향: " + Way(line.ObjectEndX - balls.X(line.HitIndex), line.ObjectEndY - balls.Y(line.HitIndex)));
            _answers.AppendLine("- 정말 쳐 보면: " + (PotsWith(out int pocket) ? s_holes[pocket] + " 구멍에 떨어진다" : RunsIntoCat(0) || RunsIntoCat(1) ? s_holes[_trialPocket] + " 구멍에 앉은 고양이(" + (RunsIntoCat(0) ? "나" : "상대") + ")에게 막힌다" : "바로 떨어지지 않는다"));
        }

        private void TellDrops()
        {
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                int ball = Play.DropOf(side);
                string others = string.Join(", ", Enumerable.Range(0, Play.Match.Balls.Count).Where(i => i != ball && Play.IsBallShown(i) && Play.IsInReach(side, i)).Select(i => s_colors[i]));
                _answers.AppendLine("- " + (side == 0 ? "내" : "상대") + " 앞발: " + (ball == BallSet.None ? "없다" : s_colors[ball]) + (others.Length > 0 ? " (닿지만 더 먼 공: " + others + ")" : string.Empty));
            }
        }

        private void TellSeats()
        {
            int holes = Play.Setup.Table.PocketCount;
            int mine = Play.SeatOf(0);
            int theirs = Play.SeatOf(1);
            _answers.AppendLine("- 할 일: 자리 고르기. 앉을 수 있는 구멍: " + string.Join(", ", Enumerable.Range(0, holes).Where(Play.Match.CanSit).Select(i => s_holes[i])));
            _answers.AppendLine("- 화면대로면 막힌 구멍: " + s_holes[mine] + "(나), " + s_holes[theirs] + "(상대). 열린 구멍: " + string.Join(", ", Enumerable.Range(0, holes).Where(i => i != mine && i != theirs).Select(i => s_holes[i])));
            if (Play.HeldSeat != PoolMatch.NoSeat) _answers.AppendLine("- 앉기 전 내 자리(새로 열린다): " + s_holes[Play.Match.SeatOf(0)]);
            if (!Play.TryGetLook(out int ball, out int pocket)) _answers.AppendLine("- 눈길 없음");
            else _answers.AppendLine("- 세모: 상대가 다음에 " + s_colors[ball] + (pocket == PoolMatch.NoSeat ? "을 친다" : "을 " + s_holes[pocket] + " 구멍" + (pocket == theirs ? "(제 앞발)" : string.Empty) + "으로 보내려 한다"));
        }

        // 베낀 판에서 지금 겨눈 쪽으로 쳐 본다. 맞은 공이 다른 것에 닿지 않고 바로 간 데를 본다.
        private bool Try(ShotEventKind kind)
        {
            if (Play.Preview.Hit != ShotEventKind.Ball) return false;
            int ball = Play.Preview.HitIndex;
            var record = new ShotRecord(Play.Setup);
            _trial ??= new PoolMatch(Play.Setup);
            _trial.CopyFrom(Play.Match);
            _trial.Shoot(Shot.Toward(Play.AimX, Play.AimY, TestPower * Play.Setup.Tuning.MaxSpeed), record);
            bool isHit = false;
            for (int i = 0; i < record.EventCount; i++)
            {
                ref readonly ShotEvent happened = ref record.EventAt(i);
                if (!isHit)
                {
                    isHit = happened.Kind == ShotEventKind.Ball;
                    continue;
                }

                if (happened.Ball != ball && !(happened.Kind == ShotEventKind.Ball && happened.Other == ball)) continue;
                _trialPocket = happened.Other;
                return happened.Kind == kind;
            }

            return false;
        }

        private bool PotsWith(out int pocket)
        {
            bool isPot = Try(ShotEventKind.Pocketed);
            pocket = _trialPocket;
            return isPot;
        }

        private bool RunsIntoCat(int side)
        {
            _trialPocket = PoolMatch.NoSeat;
            return Try(ShotEventKind.Cat) && _trialPocket == Play.Match.SeatOf(side);
        }

        // 튕긴 뒤의 선이 짧게 막히지 않고, 구멍에서 떨어진 데에 닿아야 물을 수 있다
        private bool FirstIsCushion()
        {
            const double LeastRun = 0.2;
            const double LeastGap = 0.3;
            ShotPreview line = Play.Preview;
            double x = line.CueEndX - line.GhostX;
            double y = line.CueEndY - line.GhostY;
            if (line.Hit != ShotEventKind.Cushion || x * x + y * y < LeastRun * LeastRun) return false;
            return Enumerable.Range(0, Play.Setup.Table.PocketCount).All(i => !Play.Setup.Table.PocketAt(i).IsWithin(line.GhostX, line.GhostY, LeastGap));
        }

        private static bool IsColor(int ball) => ball > BallSet.Cue;

        private int CountInReach(int side) => Enumerable.Range(0, Play.Match.Balls.Count).Count(i => Play.IsBallShown(i) && Play.IsInReach(side, i));

        private bool IsSeatWithLook() => Play.Stage == PlayStage.Seat && Enumerable.Range(0, Play.Setup.Table.PocketCount).All(i => !Play.Match.CanSit(i) || HasLookAt(i));

        private bool HasLookAt(int seat) => Play.Mind.TryGetLook(seat, out _);

        private int LookPocketAt(int seat) => Play.Mind.TryGetLook(seat, out BotShot look) ? look.Pocket : PoolMatch.NoSeat;

        private int LookPocket() => LookPocketAt(Play.Match.SeatOf(0));

        private static string Place(double x, double y) => "(가로 " + (x * 100.0).ToString("0") + " %, 아래에서 " + (y / 1.65 * 100.0).ToString("0") + " %)";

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
