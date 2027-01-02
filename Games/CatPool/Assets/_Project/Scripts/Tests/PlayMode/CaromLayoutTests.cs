#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>옆 당구대의 국면마다 글이 잘리거나 겹치지 않나. CATPOOL_CAPTURE_DIR 를 주면 국면마다 그림을 남긴다.</summary>
    public sealed class CaromLayoutTests : CaromTestBase
    {
        private static readonly string[] s_moments = { "4roll", "5scored", "6soft", "6reason", "7seat", "8held", "9paws", "a-rival", "b-hold" };

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Screen_AtEveryMoment_FitsAndReads([Values(640, 750, 1170, 1290, 1640, 2048)] int width, [Values] bool isKorean, [Values] bool isLeftHanded)
        {
            SystemLanguage language = isKorean ? SystemLanguage.Korean : SystemLanguage.English;
            FreshStart(language);
            Vector2Int size = Array.Find(PhoneScreen.Sizes, one => one.x == width);
            yield return OpenCarom(11, size.x, size.y, isLeftHanded);
            Begin("Carom_" + (isLeftHanded ? "L_" : "R_"), size, language);
            CaromBot mind = MyMind();
            yield return WaitForStage(CaromStage.Aim);
            CaromShot shot = mind.ChooseShot(Round.Match).Shot;
            yield return AimTo(shot.DirectionX, shot.DirectionY);
            Look("1aim");
            yield return TryTips();
            yield return TipTo(new Vector2(0.45f, 0.6f));
            yield return Pull(0.6);
            Look("3pull");
            yield return LetGo(0.6);

            // 나머지 국면은 정한 씨앗의 판에서 차례로 만든다. 샷은 결과를 굴려 보고 고르므로 어느 국면도 운이 아니다 (M2 §8 S3).
            Opener.Open(11, CaromPlay.Me);
            var seen = new HashSet<string>();
            bool hasFirst = false;
            Carom.Happened += moment =>
            {
                if (moment.Kind == CaromMomentKind.Struck) hasFirst = false;
                if (moment.Kind == CaromMomentKind.First || moment.Kind == CaromMomentKind.WrongFirst) hasFirst = true;
            };
            void See(string name)
            {
                if (seen.Add(name)) Look(name);
            }

            const int MostShots = 40;
            int shots = 0;
            while (seen.Count < s_moments.Length)
            {
                switch (Round.Stage)
                {
                    case CaromStage.Roll:
                        if (hasFirst && Round.Match.LastShot.Shooter == CaromPlay.Me && !seen.Contains("4roll"))
                        {
                            yield return Wait(0.1f);
                            See("4roll");
                        }

                        if (Round.SecondTouched != CaromBalls.None && Round.Match.LastShot.IsPoint && !seen.Contains("5scored"))
                        {
                            yield return Wait(0.12f);
                            See("5scored");
                        }

                        break;
                    case CaromStage.Hush:
                        if (Round.Match.LastShot.Miss != CaromMiss.None) See(Round.WasSoft ? "6soft" : "6reason");
                        break;
                    case CaromStage.Seat:
                        yield return WaitUntil(() => Round.TryGetLook(out _), "눈길");
                        yield return Wait(0.3f);
                        See("7seat");
                        int seat = SeatThatHolds();
                        yield return Touch(TouchPhase.Began, Carom.Hand.SeatPixel(seat));
                        yield return WaitUntil(() => Round.TryGetLook(out _), "눈길");
                        yield return Wait(0.2f);
                        See("8held");
                        yield return Touch(TouchPhase.Ended, Carom.Hand.SeatPixel(seat));
                        if (Round.Stage == CaromStage.Seat) yield return SitAt(seat);
                        break;
                    case CaromStage.Paws:
                        if (Round.DragOf(CaromPlay.Me) > 0.4 || Round.DragOf(CaromPlay.Rival) > 0.4)
                        {
                            if (Round.Match.PullOf(CaromPlay.Me).IsMoved || Round.Match.PullOf(CaromPlay.Rival).IsMoved) See("9paws");
                        }

                        break;
                    case CaromStage.RivalAim:
                        if (Round.StageTime > 0.3) See("a-rival");
                        break;
                    case CaromStage.Aim:
                        Assert.Less(shots++, MostShots, "못 본 국면이 있다: 본 것은 " + string.Join(", ", seen));
                        if (Round.HeldBall != CaromBalls.None) See("b-hold");
                        CaromShot next = !seen.Contains("5scored") ? FindShot((one, outcome) => outcome.IsPoint, "점수")
                            : !seen.Contains("6soft") ? FindShot((one, outcome) => IsSoft(one, outcome), "조금 약한 샷")
                            : FindShot((one, outcome) => !outcome.IsPoint && !IsSoft(one, outcome), "놓치는 샷");
                        yield return PlayExactly(next);
                        Carom.Shoot(next.Power);
                        break;
                    case CaromStage.Over:
                        Opener.Open((ulong)shots + 100, CaromPlay.Me);
                        break;
                }

                yield return null;
            }
        }

        /// <summary>고른 천이 옆 당구대에도 깔린다. 겨눔, 구름, 득점을 천마다 남긴다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Cloth_Chosen_IsOnThisTableToo([Values] ClothChoice cloth, [Values] CaromGame game)
        {
            FreshStart(SystemLanguage.Korean);
            PassTheFirstRun();
            for (int i = 1; i <= OneShotBook.ProblemCount; i++) Services.Get<OneShotBook>().Solve(i);
            Services.Get<NightBook>().SeeEnding();
            Services.Get<LooksChoice>().Cloth = cloth;
            yield return OpenCarom();
            Opener.Open(0, game, 1, 11, CaromPlay.Me);
            Begin("Carom_C" + cloth + "_" + game + "_", new Vector2Int(1170, 2532), SystemLanguage.Korean);
            string name = GameObject.Find("CaromTable").GetComponent<SpriteRenderer>().sprite.name;
            Assert.AreEqual("SPR_Carom_Table" + (cloth == ClothChoice.Green ? string.Empty : cloth.ToString()), name);
            yield return WaitForStage(CaromStage.Aim);
            CaromShot shot = FindShot((one, outcome) => outcome.IsPoint, "점수");
            yield return PlayExactly(shot);
            Look("1aim");
            Carom.Shoot(shot.Power);
            yield return WaitUntil(() => Round.FirstTouched != CaromBalls.None, "첫 공");
            yield return Wait(0.1f);
            Look("4roll");
            yield return WaitUntil(() => Round.SecondTouched != CaromBalls.None, "둘째 공");
            yield return Wait(0.12f);
            Look("5scored");
        }

        /// <summary>삼구의 국면: 쿠션의 번호, 옮겨 앉기, 구르는 동안의 알, 득점, 모자란 쿠션, 상대가 겨누며 옮기는 것.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Three_AtEveryMoment_FitsAndReads([Values(640, 1170)] int width, [Values] bool isKorean, [Values(0, 1, 2)] int rival)
        {
            SystemLanguage language = isKorean ? SystemLanguage.Korean : SystemLanguage.English;
            FreshStart(language);
            var size = new Vector2Int(width, width == 640 ? 1136 : 2532);
            yield return OpenCarom(11, size.x, size.y);
            Opener.Open(rival, CaromGame.Three, 1, 23, CaromPlay.Me);
            Begin("Carom_T" + rival + "_", size, language);
            CaromBot mind = MyMind();
            var wanted = new List<string> { "1aim", "2moved", "4roll", "5scored", "6short", "6soft", "a-rival" };
            if (rival > 0) wanted.Add("9hop");
            var seen = new HashSet<string>();
            void See(string name)
            {
                if (seen.Add(name)) Look(name);
            }

            yield return null;
            Look("0open");

            // 샷은 결과를 굴려 보고 고른다. 봇이 고른 샷을 약하게 치며 기다리면 130 샷을 쳐도 모자란 쿠션이 안 나오는 판이 있었다 (M2 §8 S3).
            const int MostShots = 40;
            int shots = 0;
            while (seen.Count < wanted.Count)
            {
                switch (Round.Stage)
                {
                    case CaromStage.Aim:
                        Assert.Less(shots++, MostShots, "못 본 국면이 있다: 본 것은 " + string.Join(", ", seen));
                        if (!seen.Contains("2moved"))
                        {
                            int seat = mind.ChooseSeat(Round.Match);
                            for (int i = 0; i < Round.Setup.Table.SeatCount && !Round.CanMoveTo(seat); i++) seat = i;
                            yield return SitAt(seat);
                            Assert.AreEqual(seat, Round.Match.SeatOf(CaromPlay.Me));
                        }

                        if (!seen.Contains("1aim"))
                        {
                            yield return PlayExactly(LineOffTwoCushions());
                            See("1aim");
                        }

                        CaromShot shot = !seen.Contains("5scored") ? FindShot((one, outcome) => outcome.IsPoint && outcome.Cushions >= 2, "점수")
                            : !seen.Contains("6short") ? FindShot((one, outcome) => outcome.Miss == CaromMiss.FewCushions && !IsSoft(one, outcome), "모자란 쿠션")
                            : !seen.Contains("6soft") ? FindShot((one, outcome) => IsSoft(one, outcome), "조금 약한 샷")
                            : FindShot((one, outcome) => !outcome.IsPoint, "놓치는 샷");
                        yield return PlayExactly(shot);
                        See("2moved");
                        Carom.Shoot(shot.Power);
                        break;
                    case CaromStage.Roll:
                        if (Round.CushionsNow >= 2 && Round.SecondTouched == CaromBalls.None) See("4roll");
                        if (Round.SecondTouched != CaromBalls.None && Round.Match.LastShot.IsPoint && !seen.Contains("5scored"))
                        {
                            yield return Wait(0.12f);
                            See("5scored");
                        }

                        break;
                    case CaromStage.Hush:
                        if (Round.WasSoft) See("6soft");
                        else if (Round.Match.LastShot.Miss == CaromMiss.FewCushions && Round.Match.LastShot.Shooter == CaromPlay.Me) See("6short");
                        break;
                    case CaromStage.RivalAim:
                        if (Round.IsHopping && Round.StageTime > 0.15) See("9hop");
                        if (!Round.IsHopping && Round.StageTime > 0.55) See("a-rival");
                        break;
                    case CaromStage.Over:
                        Opener.Open(rival, CaromGame.Three, 1, (ulong)shots + 24, CaromPlay.Me);
                        break;
                }

                yield return null;
            }
        }

        /// <summary>연습 여섯: 앞발의 손짓, 못 맞힌 뒤, 됐을 때.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Lessons_AtEveryMoment_FitAndRead([Values(640, 1170)] int width, [Values] bool isKorean)
        {
            SystemLanguage language = isKorean ? SystemLanguage.Korean : SystemLanguage.English;
            FreshStart(language);
            var size = new Vector2Int(width, width == 640 ? 1136 : 2532);
            yield return OpenCarom(11, size.x, size.y);
            for (int lesson = 0; lesson < 6; lesson++)
            {
                Begin("Carom_E" + (lesson + 1) + "_", size, language);
                Opener.OpenLesson(lesson);
                yield return WaitForStage(CaromStage.Aim);
                yield return WaitUntil(() => Carom.View.Lesson.IsCoaching, "앞발");
                yield return Wait(0.75f);
                Look("1coach");
                yield return Wait(1.6f);
                Look("2pull");
                yield return MissLesson();
                yield return WaitUntil(() => Round.Stage == CaromStage.Hush, "멎기");
                yield return null;
                Look("3missed");
                yield return WaitForStage(CaromStage.Aim);
                yield return Wait(0.3f);
                Look("4again");
                CaromPlay played = Round;
                yield return SolveLesson();
                yield return WaitUntil(() => played.Stage == CaromStage.Over, "됨");
                yield return Wait(0.4f);
                Look("5solved");
            }
        }

        /// <summary>끝의 띠. 이기고 진 것은 화면 없이 미리 몰아 둔 판이 정한다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Result_WonOrLost_FitsAndReads([Values(640, 1170)] int width, [Values] bool isKorean, [Values] bool isWon)
        {
            SystemLanguage language = isKorean ? SystemLanguage.Korean : SystemLanguage.English;
            FreshStart(language);
            var size = new Vector2Int(width, width == 640 ? 1136 : 2532);
            yield return OpenCarom(11, size.x, size.y);
            Begin("Carom_", size, language);
            CaromBot mind = MyMind();
            while (Round.Stage != CaromStage.Over)
            {
                if (Round.Stage == CaromStage.Aim)
                {
                    CaromShot shot = isWon ? mind.ChooseShot(Round.Match).Shot : CaromShot.Toward(Round.AimX, Round.AimY, 0.1);
                    Round.Aim(shot.DirectionX, shot.DirectionY);
                    Round.SetTip(shot.TipX, shot.TipY);
                    Carom.Shoot(shot.Power);
                }
                else if (Round.Stage == CaromStage.Seat)
                {
                    Round.Sit(Round.Match.SeatOf(CaromPlay.Me));
                }

                Round.Tick(0.1, true);
                yield return null;
            }

            Assert.AreEqual(isWon, Round.Match.Winner == CaromPlay.Me);
            yield return Wait(1.6f);
            Look(isWon ? "c-won" : "c-lost");
        }

        // 쉬는 선이 쿠션 둘을 지나 공에 닿는 겨눔
        private CaromShot LineOffTwoCushions()
        {
            const int Ways = 720;
            const double RestingPower = 0.5;
            var preview = new CaromPreview(Round.Setup);
            for (int i = 0; i < Ways; i++)
            {
                double angle = i * 2.0 * Math.PI / Ways;
                CaromShot shot = CaromShot.Toward(Math.Sin(angle), Math.Cos(angle), RestingPower);
                preview.Compute(Round.Match, shot);
                if (preview.Hit != CaromBalls.None && preview.CushionCount > 1) return shot;
            }

            Assert.Fail("쿠션 둘을 지나는 선이 없다");
            return default;
        }

        // 다섯 낱말이 모두 큰 공 옆에 들어가나
        private IEnumerator TryTips()
        {
            yield return Touch(TouchPhase.Began, Carom.TipPlace.Button);
            float travel = Carom.CaromFeel.TipTravel * Layout.PixelsPerPoint;
            foreach ((string name, Vector2 tip) in new[] { ("centre", Vector2.zero), ("follow", new Vector2(0.1f, 0.7f)), ("draw", new Vector2(-0.1f, -0.9f)), ("left", new Vector2(-0.8f, 0.2f)), ("right", new Vector2(0.6f, 0.4f)) })
            {
                Vector2 at = Carom.TipPlace.Button + tip * travel;
                at.y = Mathf.Max(at.y, 1f);
                yield return Touch(TouchPhase.Moved, at);
                yield return null;
                Look("2tip-" + name);
            }

            yield return Touch(TouchPhase.Ended, Carom.TipPlace.Button);
        }
    }
}
#endif
