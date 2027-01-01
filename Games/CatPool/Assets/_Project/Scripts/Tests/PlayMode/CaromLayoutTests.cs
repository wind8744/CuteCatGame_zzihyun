#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>옆 당구대의 국면마다 글이 잘리거나 겹치지 않나. CATPOOL_CAPTURE_DIR 를 주면 국면마다 그림을 남긴다.</summary>
    public sealed class CaromLayoutTests : CaromTestBase
    {
        private static readonly string[] s_moments = { "4roll", "5scored", "6reason", "7seat", "8held", "9paws", "a-rival", "b-hold" };

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Screen_AtEveryMoment_FitsAndReads([Values(640, 750, 1170, 1290)] int width, [Values] bool isKorean, [Values] bool isLeftHanded)
        {
            SystemLanguage language = isKorean ? SystemLanguage.Korean : SystemLanguage.English;
            FreshStart(language);
            var size = new Vector2Int(width, width == 640 ? 1136 : width == 750 ? 1334 : width == 1170 ? 2532 : 2796);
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

            // 나머지 국면은 한 판을 치는 동안 처음 온 때를 잡는다
            var seen = new HashSet<string>();
            int turn = 0;
            bool isGood = true;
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

            for (int i = 0; i < 40000 && seen.Count < s_moments.Length; i++)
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
                        if (Round.Match.LastShot.Miss != CaromMiss.None) See("6reason");
                        break;
                    case CaromStage.Seat:
                        yield return WaitUntil(() => Round.TryGetLook(out _), "눈길");
                        yield return Wait(0.3f);
                        See("7seat");
                        int seat = mind.ChooseSeat(Round.Match);
                        if (seat == Round.Match.SeatOf(CaromPlay.Me)) seat = Round.Match.CanSit(5) ? 5 : 2;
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
                        if (Round.HeldBall != CaromBalls.None) See("b-hold");
                        isGood = turn++ % 2 == 0;
                        yield return isGood ? PlayShot(mind.ChooseShot(Round.Match).Shot) : PlayShot(CaromShot.Toward(Round.AimX, Round.AimY, 0.25));
                        continue;
                    case CaromStage.Over:
                        Opener.Open((ulong)i, CaromPlay.Me);
                        break;
                }

                yield return null;
            }

            Assert.AreEqual(s_moments.Length, seen.Count, "못 본 국면이 있다: " + string.Join(", ", seen));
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
