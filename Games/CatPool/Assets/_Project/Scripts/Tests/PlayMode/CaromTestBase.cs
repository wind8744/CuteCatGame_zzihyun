#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Settings;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>진짜 Carom 씬의 판을 손가락으로 치는 테스트의 바탕. 손가락은 포켓볼의 시험과 같은 것이고 당점이 더 있다.</summary>
    public abstract class CaromTestBase : LayoutTestBase
    {
        internal CaromScene Carom { get; private set; }
        internal CaromScreen Opener { get; private set; }
        internal BeadBoard Board { get; private set; }
        internal CaromPlay Round => Carom.Play;
        internal override TableLayout Layout => Carom.Layout;
        protected override (double X, double Y) Line => (Round.AimX, Round.AimY);

        protected override double ShareAt(float arm) => Carom.Hand.ShareAt(arm);

        protected override Vector2 CuePixel() => PixelOf(CaromBalls.OwnOf(Round.Match.Shooter));

        internal Vector2 PixelOf(int ball) => Layout.ToPixel(Round.Match.Balls.X(ball), Round.Match.Balls.Y(ball));

        /// <summary>그 화면에서 Carom 씬을 열고 모찌와의 판을 정한 씨앗으로 시작한다.</summary>
        protected IEnumerator OpenCarom(ulong seed = 7, int width = 1170, int height = 2532, bool isLeftHanded = false, int first = CaromPlay.Me)
        {
            Services.Get<DeviceSettings>().SetLeftHanded(isLeftHanded);
            yield return OpenBoard(width, height);
            Opener.Open(seed, first);
            yield return null;
        }

        /// <summary>그 화면에서 Carom 씬만 연다. 이어 할 판이 저장돼 있으면 게임이 스스로 잇고, 없으면 구슬판이다.</summary>
        protected IEnumerator OpenBoard(int width = 1170, int height = 2532)
        {
            yield return OpenOnPhone(SceneNames.Carom, width, height);
            Find();
        }

        /// <summary>게임이 스스로 연 Carom 씬을 그 화면에 건다.</summary>
        protected IEnumerator TakeCarom(int width = 1170, int height = 2532)
        {
            yield return TakePhone(width, height);
            Find();
        }

        private void Find()
        {
            Carom = Object.FindAnyObjectByType<CaromScene>();
            Opener = Object.FindAnyObjectByType<CaromScreen>();
            Board = Object.FindAnyObjectByType<BeadBoard>(FindObjectsInactive.Include);
        }

        /// <summary>판을 흘린다. 사람이 정할 것은 눈이 바로 정한다: 손가락은 안 쓴다. 판이 끝나거나 됐다고 할 때까지다.</summary>
        /// <param name="states">지난 판의 지문. null 이면 적지 않는다.</param>
        /// <param name="goodEvery">몇 샷마다 한 번 잘 치나. 1 이면 늘, 0 이면 한 번도. 나머지는 빈 데로 살살 민다.</param>
        protected IEnumerator PlayRound(List<ulong> states, Func<bool> isEnough, int goodEvery = 1)
        {
            CaromBot mind = MyMind();
            while (true)
            {
                ulong now = Round.Match.Fingerprint();
                if (states != null && (states.Count == 0 || states[states.Count - 1] != now)) states.Add(now);
                if (Round.Stage == CaromStage.Over || isEnough()) yield break;
                if (Round.Stage == CaromStage.Pass)
                {
                    Round.TakeOver();
                }
                else if (Round.Stage == CaromStage.Seat)
                {
                    Round.Sit(mind.ChooseSeat(Round.Match));
                }
                else if (Round.Stage == CaromStage.Aim)
                {
                    bool isGood = goodEvery > 0 && Round.Match.ShotCount % goodEvery == goodEvery - 1;
                    if (isGood && Round.Setup.Game == CaromGame.Three) Round.Sit(mind.ChooseSeat(Round.Match));
                    CaromShot shot = isGood ? mind.ChooseShot(Round.Match).Shot : CaromShot.Toward(0.3, 1.0, 0.15);
                    Snap(shot);
                    Carom.Shoot(shot.Power);
                }

                yield return null;
            }
        }

        /// <summary>그 칸의 판을 그렇게 끝날 때까지 치고 결과를 기다린다. 씨앗은 그렇게 끝나는 것을 만날 때까지 바꾼다.</summary>
        internal IEnumerator PlayToResult(CaromCell cell, bool isWon)
        {
            const ulong MostSeeds = 20;
            for (ulong seed = 1; ; seed++)
            {
                Assert.Less(seed, MostSeeds, "그렇게 끝나지 않는다");
                Opener.Open(cell.Rival, cell.Game, cell.Step, seed, CaromPlay.Me);
                yield return PlayRound(null, () => false, isWon ? 1 : 0);
                if (Round.Match.Winner == CaromPlay.Me == isWon) break;
            }

            yield return WaitForResult();
        }

        protected static IEnumerator WaitForResult()
        {
            yield return WaitUntil(() => GameObject.Find("ResultBar") != null, "결과");
            yield return null;
        }

        /// <summary>둘이서: 폰을 받은 쪽이 화면의 한가운데를 누른다.</summary>
        protected IEnumerator TakeThePhoneHere()
        {
            yield return WaitUntil(() => Round.StageTime > 0.45, "폰을 넘기는 틈");
            var middle = new Vector2(Phone.Width * 0.5f, Phone.Height * 0.5f);
            yield return Touch(TouchPhase.Began, middle);
            yield return Touch(TouchPhase.Ended, middle);
        }

        /// <summary>이어 한 바로 뒤의 자리 고르기에 떨어진 톡은 자리를 고르지 않는다.</summary>
        protected IEnumerator TapSeatTooEarly(ulong before)
        {
            yield return SitAt(SeatThatHolds());
            Assert.Less(Round.StageTime, 0.4, "전제: 시험이 느려 이미 들을 때가 됐다");
            Assert.AreEqual((CaromStage.Seat, before), (Round.Stage, Round.Match.Fingerprint()), "너무 이른 톡이 자리를 고른다");
        }

        /// <summary>판을 적는 순간을 재는 쪽에 알린다: 친 때와 사구에서 앉은 때. 삼구의 겨누며 옮기기는 적지 않는다 (M2 §7).</summary>
        internal void MarkSaves(FrameAllocations allocations)
        {
            Carom.Happened += moment =>
            {
                if (moment.Kind == CaromMomentKind.Struck || (moment.Kind == CaromMomentKind.Seated && Round.Setup.Game == CaromGame.Four)) allocations.MarkSave();
            };
        }

        /// <summary>저장은 글을 만들고 파일을 쓰느라 할당한다. 한 번에 드는 것이 판이 길어져도 불어나지 않는지 본다 (MatchTouchTests 와 같다).</summary>
        internal static void AssertSavesStaySmall(FrameAllocations allocations)
        {
            const int MostPerSave = 1200;
            Assert.Greater(allocations.SaveCount, 0, "저장하는 프레임을 가려내지 못했다");
            string each = allocations.SaveCount + " / " + allocations.Saves;
            TestContext.WriteLine("저장 한 번에 " + allocations.SaveCount / allocations.Saves + " (" + each + ")");
            Assert.Less(allocations.SaveCount / allocations.Saves, MostPerSave, each);
        }

        /// <summary>그 칸들의 구슬을 얻은 것으로 한다 (그 놀이에서 몇째 칸인가).</summary>
        protected static void GiveBeads(CaromGame game, params int[] cells)
        {
            var book = Services.Get<CaromBook>();
            const string Key = "\"_beads\":[";
            string json = book.CaptureState();
            int at = json.IndexOf(Key, StringComparison.Ordinal);
            if (game == CaromGame.Three) at = json.IndexOf(Key, at + 1, StringComparison.Ordinal);
            at += Key.Length;
            string beads = string.Join(",", Enumerable.Range(0, CaromCell.Count).Select(i => Array.IndexOf(cells, i) >= 0 ? 1 : 0));
            book.RestoreState(CaromBook.Version, json.Substring(0, at) + beads + json.Substring(at + beads.Length));
        }

        protected IEnumerator WaitForStage(CaromStage stage)
        {
            yield return WaitUntil(() => Round.Stage == stage, stage.ToString());
            yield return null;
        }

        /// <summary>내가 정할 것이 생기거나 판이 끝날 때까지.</summary>
        protected IEnumerator WaitForMyTurn()
        {
            yield return WaitUntil(() => Round.Stage == CaromStage.Aim || Round.Stage == CaromStage.Seat || Round.Stage == CaromStage.Over, "내 차례");
        }

        /// <summary>보기만 하는 때를 건너뛴다. 손가락을 많이 대 보는 시험이 쓴다.</summary>
        protected IEnumerator SkipToAim(ulong seed)
        {
            Opener.Open(seed, CaromPlay.Me);
            for (int i = 0; i < 10 && Round.Stage != CaromStage.Aim; i++) Round.Tick(1.0);
            Assert.AreEqual(CaromStage.Aim, Round.Stage);
            yield return null;
        }

        /// <summary>당점 단추에서 끌어 당점을 그리로 옮긴다. 큰 공의 점을 보며 모자란 만큼 더 가고, 멈춘 뒤 뗀다.</summary>
        protected IEnumerator TipTo(Vector2 wanted, float shake = 0f)
        {
            Vector2 finger = Carom.TipPlace.Button;
            yield return Touch(TouchPhase.Began, finger);
            Shake = shake;
            yield return Follow(finger, wanted);
            Shake = 0f;
        }

        /// <summary>당점 단추를 톡 해서 큰 공을 연다.</summary>
        protected IEnumerator OpenBigBall()
        {
            yield return Touch(TouchPhase.Began, Carom.TipPlace.Button);
            yield return Touch(TouchPhase.Ended, Carom.TipPlace.Button);
            Assert.IsTrue(Carom.IsTipOpen, "톡 해도 큰 공이 안 열린다");
        }

        /// <summary>열린 큰 공의 그 자리를 눌러 당점을 고른다.</summary>
        protected IEnumerator PickTip(Vector2 wanted, float shake = 0f)
        {
            TipLayout place = Carom.TipPlace;
            Vector2 finger = place.BigBall + wanted * place.EdgeOf(place.BigRadius);
            Shake = shake;
            yield return Touch(TouchPhase.Began, finger);
            yield return Follow(finger, wanted);
            Shake = 0f;
        }

        // 보이는 점이 맞을 때까지 손가락을 옮긴다
        private IEnumerator Follow(Vector2 finger, Vector2 wanted)
        {
            const int Steps = 24;
            const int Looks = 4;
            const int Glances = 6;
            float travel = Carom.CaromFeel.TipTravel * Layout.PixelsPerPoint;
            for (int i = 0; i < Steps; i++)
            {
                finger += (wanted - Carom.Tip) * (travel * 0.4f);
                finger.y = Mathf.Max(finger.y, 1f);
                yield return Touch(TouchPhase.Moved, finger);
            }

            // 사람은 점을 보며 모자란 만큼의 반씩 더 간다. 몇 pt 를 가야 점이 얼마나 가는지는 모른다 (TipGrip 이 아래쪽을 줄일 때가 있다).
            for (int look = 0; look < Looks; look++)
            {
                Vector2 mean = Vector2.zero;
                for (int i = 0; i < Glances; i++)
                {
                    yield return Touch(TouchPhase.Moved, finger);
                    mean += (wanted - Carom.Tip) / Glances;
                }

                finger += mean * (travel * 0.5f);
                finger.y = Mathf.Max(finger.y, 1f);
            }

            yield return Hold(finger);
            yield return Touch(TouchPhase.Ended, finger);
        }

        /// <summary>그 샷을 손가락으로 친다: 겨누고, 당점을 끌고, 당겼다 놓는다.</summary>
        protected IEnumerator PlayShot(CaromShot shot)
        {
            yield return AimTo(shot.DirectionX, shot.DirectionY);
            Assert.Less(Math.Abs(DegreesTo(shot.DirectionX, shot.DirectionY)), 0.05, "겨눔이 맞지 않는다");
            if (!shot.IsCentre) yield return TipTo(new Vector2((float)shot.TipX, (float)shot.TipY));
            double power = Math.Max(0.06, shot.Power);
            yield return Pull(power);
            yield return LetGo(power);
        }

        /// <summary>그 연습이 되는 대로 손가락으로 친다: 가르친 것만 하고 당긴다.</summary>
        protected IEnumerator SolveLesson()
        {
            CaromLesson lesson = Round.Lesson;
            if (Round.CanUse(CaromControl.Seat)) yield return SitAt(lesson.AnswerSeat);
            if (Round.CanUse(CaromControl.Aim)) yield return AimTo(lesson.Answer.DirectionX, lesson.Answer.DirectionY);
            if (Round.CanUse(CaromControl.Tip)) yield return TipTo(new Vector2((float)lesson.Answer.TipX, (float)lesson.Answer.TipY) * 0.9f);
            double power = (lesson.Answer.Power + lesson.MostPower) * 0.5;
            yield return Pull(power);
            yield return LetGo(power);
        }

        /// <summary>그 연습을 처음 놓인 그대로 친다. 가르치는 것을 안 했으니 못 맞힌다.</summary>
        protected IEnumerator MissLesson()
        {
            double power = Round.CanUse(CaromControl.Power) && !Round.CanUse(CaromControl.Aim) ? 0.15 : 0.5;
            yield return Pull(power);
            yield return LetGo(power);
        }

        /// <summary>그 자리를 톡 한다.</summary>
        protected IEnumerator SitAt(int seat)
        {
            Vector2 pixel = Carom.Hand.SeatPixel(seat);
            yield return Touch(TouchPhase.Began, pixel);
            yield return Touch(TouchPhase.Ended, pixel);
        }

        /// <summary>
        /// 지금 판에서 그런 결과가 나는 샷을 찾는다: 정말로 굴려 본다. 국면을 운에 맡기지 않으려는 시험이 쓴다.
        /// 손가락의 떨림이 결과를 바꾸지 않게 PlayExactly 로 친다.
        /// </summary>
        protected CaromShot FindShot(Func<CaromShot, CaromOutcome, bool> isWanted, string what)
        {
            const int Ways = 360;
            var trial = new CaromMatch(Round.Setup);
            foreach (double power in new[] { 0.5, 0.35, 0.65, 0.8, 0.2, 0.95, 0.12 })
            {
                for (int i = 0; i < Ways; i++)
                {
                    double angle = i * 2.0 * Math.PI / Ways;
                    CaromShot shot = CaromShot.Toward(Math.Sin(angle), Math.Cos(angle), power);
                    trial.CopyFrom(Round.Match);
                    trial.Shoot(shot);
                    if (isWanted(shot, trial.LastShot)) return shot;
                }
            }

            Assert.Fail("이 배치에는 그런 샷이 없다: " + what);
            return default;
        }

        /// <summary>칠판이 "조금 약했다" 고 말할 샷인가: 놓쳤고, 세기만 Feel 의 SoftMore 안에서 올리면 점수다.</summary>
        internal bool IsSoft(CaromShot shot, CaromOutcome outcome)
        {
            if (outcome.Miss != CaromMiss.NoBall && outcome.Miss != CaromMiss.OneBall && outcome.Miss != CaromMiss.FewCushions) return false;
            const int Steps = 3;
            var trial = new CaromTrial(Round.Setup);
            for (int i = 1; i <= Steps; i++)
            {
                if (trial.Scores(Round.Match, CaromShot.Toward(shot.DirectionX, shot.DirectionY, shot.Power * (1.0 + (double)Carom.CaromFeel.SoftMore * i / Steps), shot.TipX, shot.TipY))) return true;
            }

            return false;
        }

        /// <summary>손가락으로 겨누고 당점을 옮긴 뒤, 마지막에 그 샷 그대로 맞춰 친다: 같은 씨앗이면 늘 같은 판이다.</summary>
        protected IEnumerator PlayExactly(CaromShot shot)
        {
            yield return AimTo(shot.DirectionX, shot.DirectionY);
            if (!shot.IsCentre) yield return TipTo(new Vector2((float)shot.TipX, (float)shot.TipY));
            Snap(shot);
            yield return Wait(0.5f);
        }

        /// <summary>겨눔과 당점을 그 샷 그대로 맞춘다.</summary>
        protected void Snap(CaromShot shot)
        {
            Round.Aim(shot.DirectionX, shot.DirectionY);
            Carom.Hand.PutTip(new Vector2((float)shot.TipX, (float)shot.TipY));
        }

        /// <summary>눌러 보면 내가 잡을 공이 생기는 자리. 없으면 옮길 수 있는 아무 자리다.</summary>
        protected int SeatThatHolds()
        {
            int any = Round.Match.SeatOf(CaromPlay.Me);
            var trial = new CaromMatch(Round.Setup);
            for (int seat = 0; seat < Round.Setup.Table.SeatCount; seat++)
            {
                if (seat == Round.Match.SeatOf(CaromPlay.Me) || !Round.Match.CanSit(seat)) continue;
                any = seat;
                trial.CopyFrom(Round.Match);
                trial.Sit(seat);
                if (trial.HeldBy(CaromPlay.Me) != CaromBalls.None) return seat;
            }

            return any;
        }

        /// <summary>내 대신 정하는 눈. 가장 센 상대의 것이다.</summary>
        internal CaromBot MyMind() => CaromBot.Of(Carom.Hall.Rivals[Carom.Hall.Rivals.Count - 1].ToRival(), Round.Setup, Carom.Hall.NormalHand.ToHand());
    }
}
#endif
