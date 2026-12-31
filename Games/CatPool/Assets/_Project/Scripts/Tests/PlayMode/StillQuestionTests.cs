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
        private static readonly string[] s_colors = { "흰 공", "노란 점 공", "하늘색 줄무늬 공", "다홍 별 공", "보라 뼈 공", "살구색 물결 공", "민트 체크 공", "갈색 고리 공", "회색 달 공", "분홍 하트 공" };
        private static readonly string[] s_holes = { "왼쪽 아래", "왼쪽 가운데", "왼쪽 위", "오른쪽 위", "오른쪽 가운데", "오른쪽 아래" };

        private readonly StringBuilder _questions = new StringBuilder();
        private readonly StringBuilder _answers = new StringBuilder();
        private string _folder;
        private PoolMatch _trial;
        private int _number;
        private int _trialPocket;
        private float _potTime;

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator Stills_WithQuestionsAndAnswers()
        {
            _folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_folder)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_folder);
            Directory.CreateDirectory(_folder + "-answers");
            _questions.AppendLine("그림마다 답한다. 나는 왼쪽 얼굴의 고양이다. 공은 색과 무늬로, 구멍은 자리(왼쪽 위, 왼쪽 가운데 …)로 말한다. 그림에서 알 수 없으면 알 수 없다고 적는다.\n");
            _answers.AppendLine("Sim 에서 뽑은 정답. 맞은 공의 길은 그 방향으로 세기 60 % 로 정말 쳐 본 결과다.\n");
            const string Path = "내가 이대로 치면 흰 공은 어디로 가서 무엇에 먼저 닿나? 그다음에는 무슨 일이 일어나나?";
            const string Drops = "공이 모두 멎었고 이제 앞발이 나올 차례다. 두 고양이는 저마다 어떤 공을 건드리나? 그러면 무엇을 얻거나 잃나? 호 가까이 있는 공마다 닿는지 안 닿는지 말하라.";
            const string Seats = "지금 내가 할 일은 무엇이고 고를 수 있는 구멍은 어디인가? 내가 지금 자리에 그대로 있으면 상대는 다음에 무엇을 하려고 하나?";

            yield return Seen(12, 1021, () => IsSeatWithLook() && IsPot(LookAt(Play.Match.SeatOf(0))), Seats, TellSeats);
            yield return Seen(11, 1022, () => Play.Stage == PlayStage.Hush && IsBarelyOut(0) && Play.DropOf(0) == BallSet.None, Drops, TellDrops);
            yield return Aimed(12, 1023, () => RunsIntoCat(1) && IsStopped(1), Path);
            yield return Held(11, 1024, seat => IsPot(LookAt(seat)));
            yield return Seen(10, 1025, () => Play.Stage == PlayStage.Hush && Play.DropOf(0) == BallSet.Cue, Drops, TellDrops);
            yield return Seen(10, 1026, () => IsSeatWithLook() && LookAt(Play.Match.SeatOf(0)).Pocket == Play.Match.SeatOf(1), Seats, TellSeats);
            yield return Seen(12, 1027, () => Play.Stage == PlayStage.RivalAim && Play.StageTime > 0.2 && Play.Preview.Hit == ShotEventKind.Ball, "지금은 누구의 차례이고 무슨 일이 일어나려 하나? 천 위에 공은 흰 공까지 모두 몇 개인가?", TellPath);
            yield return Seen(12, 1028, () => Play.Stage == PlayStage.Hush && IsColor(Play.DropOf(1)) && CountInReach(1) > 1, Drops, TellDrops);
            yield return Seen(11, 1029, () => IsSeatWithLook() && LookAt(Play.Match.SeatOf(0)).Pocket == PoolMatch.NoSeat, Seats, TellSeats);
            yield return Aimed(10, 1030, () => PotsWith(out _), Path);
            yield return Held(12, 1031, seat => IsColor(Play.Match.InReachFrom(0, seat)));
            yield return Aimed(6, 1032, () => Play.Preview.Hit == ShotEventKind.Pocketed, Path);

            Assert.AreEqual(12, _number);
            File.WriteAllText(System.IO.Path.Combine(_folder, QuestionsFile), _questions.ToString());
            File.WriteAllText(System.IO.Path.Combine(_folder + "-answers", "answers.md"), _answers.ToString());
        }

        // 봇끼리 쳐 나가며 내 차례마다 여러 쪽으로 겨눠 보고, 바라던 국면이 나오면 남긴다
        private IEnumerator Aimed(int hour, ulong seed, Func<bool> isWanted, string question)
        {
            FreshStart(SystemLanguage.Korean);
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
                FreshStart(SystemLanguage.Korean);
                yield return OpenMatch(hour, seed + (ulong)i * 100UL);
                PoolBot mind = MindOf(Play);
                Table.Happened += moment =>
                {
                    if (moment.Kind == PlayMomentKind.Pocketed || moment.Kind == PlayMomentKind.Tapped || moment.Kind == PlayMomentKind.CueReturned) _potTime = Time.time;
                };
                while (Play.Stage != PlayStage.Over)
                {
                    // 떨어지는 공, 날아가는 점수, 돌아오는 흰 공이 남은 그림은 쓰지 않는다
                    const float FlourishSeconds = 1.2f;
                    bool isCalm = Time.time - _potTime > FlourishSeconds;
                    if (!isCalm && Play.Stage == PlayStage.Seat)
                    {
                        yield return null;
                        continue;
                    }

                    if (isCalm && isWanted())
                    {
                        yield return Save(question, false);
                        tell();
                        yield break;
                    }

                    // 자리를 고를 때는 눈길이 떠오를 때까지 기다려 본다
                    if (Play.Stage == PlayStage.Seat && !Play.TryGetLook(out _, out _)) yield return null;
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
                "내가 자리를 고르며 구멍 하나를 손가락으로 꾹 누르고 있다. 여기에 앉으면 무엇이 달라지나: 새로 막히는 구멍과 새로 열리는 구멍은 어디인가? 그러면 내 앞발이 닿는 공은 무엇이고, 상대는 다음에 무엇을 하려고 하나?",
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
            string first = line.Hit == ShotEventKind.Ball ? s_colors[line.HitIndex] : line.Hit == ShotEventKind.Cushion ? "쿠션" : line.Hit == ShotEventKind.Pocketed ? "열린 구멍" : line.Hit.ToString();
            _answers.AppendLine("- 차례: " + (Play.Match.Shooter == 0 ? "나" : "상대") + ". 먼저 닿는 것: " + first + " (닿을 때 흰 공 " + Place(line.GhostX, line.GhostY) + ")");
            _answers.AppendLine("- 흰 공이 닿은 뒤: " + Way(line.CueEndX - line.GhostX, line.CueEndY - line.GhostY));
            if (Play.Stage == PlayStage.RivalAim) _answers.AppendLine("- 천 위의 공: " + Enumerable.Range(0, Play.Match.Balls.Count).Count(Play.IsBallShown) + "개");
            if (line.Hit == ShotEventKind.Pocketed) _answers.AppendLine("- 흰 공이 " + s_holes[line.HitIndex] + " 구멍에 빠진다: 차례를 잃는다");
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
                string others = string.Join(", ", Enumerable.Range(0, Play.Match.Balls.Count).Where(i => i != ball && Play.IsBallShown(i) && IsInReach(side, i)).Select(i => s_colors[i]));
                _answers.AppendLine("- " + (side == 0 ? "내" : "상대") + " 앞발: " + (ball == BallSet.None ? "없다" : s_colors[ball]) + (others.Length > 0 ? " (닿지만 더 먼 공: " + others + ")" : string.Empty) + (ball == BallSet.Cue ? ". 점수가 아니고, 흰 공을 잃어 친 쪽의 차례가 끝난다" : string.Empty));
                Pocket hole = Play.Setup.Table.PocketAt(Play.SeatOf(side));
                for (int i = 0; i < Play.Match.Balls.Count; i++)
                {
                    const double Near = 0.06;
                    if (!Play.IsBallShown(i)) continue;
                    Play.BallAt(i, out double x, out double y);
                    double gap = Math.Sqrt((x - hole.X) * (x - hole.X) + (y - hole.Y) * (y - hole.Y)) - Play.Setup.ReachOf(side);
                    if (Math.Abs(gap) < Near) _answers.AppendLine("  - 끝에 가까운 공: " + s_colors[i] + (gap > 0.0 ? " 안 닿는다 (" : " 닿는다 (") + (gap * 100.0).ToString("+0.0;-0.0") + " % 폭)");
                }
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
            else _answers.AppendLine("- 눈길: 상대가 다음에 " + s_colors[ball] + (pocket == PoolMatch.NoSeat ? "을 친다" : "을 " + s_holes[pocket] + " 구멍" + (pocket == theirs ? "(제 앞발)" : string.Empty) + "으로 보내려 한다"));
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

        private static bool IsColor(int ball) => ball > BallSet.Cue;

        private int CountInReach(int side) => Enumerable.Range(0, Play.Match.Balls.Count).Count(i => Play.IsBallShown(i) && IsInReach(side, i));

        private bool IsSeatWithLook() => Play.Stage == PlayStage.Seat && Enumerable.Range(0, Play.Setup.Table.PocketCount).All(i => !Play.Match.CanSit(i) || HasLookAt(i));

        private bool HasLookAt(int seat) => Play.Mind.TryGetLook(seat, out _);

        private BotShot LookAt(int seat)
        {
            Assert.IsTrue(Play.Mind.TryGetLook(seat, out BotShot look));
            return look;
        }

        private bool IsPot(in BotShot look) => look.Pocket != PoolMatch.NoSeat && look.Pocket != Play.Match.SeatOf(1);

        // 공의 가장자리는 규칙의 거리 안에 들지만 중심은 모자란 공이 있나. 눈으로 볼 수 없을 만큼 (한 픽셀 안팎) 모자란 것은 묻지 않는다.
        private bool IsBarelyOut(int side)
        {
            const double LeastShare = 0.2;
            const double MostShare = 0.6;
            double reach = Play.Setup.ReachOf(side);
            double radius = Play.Setup.Tuning.BallRadius;
            Pocket hole = Play.Setup.Table.PocketAt(Play.Match.SeatOf(side));
            return Enumerable.Range(0, Play.Match.Balls.Count).Any(i =>
            {
                if (!Play.IsBallShown(i)) return false;
                Play.BallAt(i, out double x, out double y);
                return !hole.IsWithin(x, y, reach + radius * LeastShare) && hole.IsWithin(x, y, reach + radius * MostShare);
            });
        }

        // 맞은 공의 짧은 선이 그 고양이의 배에서 멈추나
        private bool IsStopped(int side)
        {
            const double Touching = 1e-3;
            return Play.Setup.Table.PocketAt(Play.Match.SeatOf(side)).IsWithin(Play.Preview.ObjectEndX, Play.Preview.ObjectEndY, Play.Setup.Tuning.CatRadius + Play.Setup.Tuning.BallRadius + Touching);
        }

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
