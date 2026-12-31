#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>CATPOOL_CAPTURE_DIR 를 주면 판의 국면마다 화면을 남긴다: 겨눔, 당김, 자리 고르기, 상대의 겨눔, 앞발. 사람이 눈으로 본다.</summary>
    public sealed class MatchCaptureTests : MatchTestBase
    {
        internal const string DirVariable = "CATPOOL_CAPTURE_DIR";

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Capture_EveryStage([ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size, [Values(0, 2, 3, 4)] int hour)
        {
            string folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(folder)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(folder);
            ColdStart(hour % 2 == 0 ? SystemLanguage.Korean : SystemLanguage.English);
            yield return OpenMatch(hour, 11, size.x, size.y);
            string name = "Match_" + size.x + "x" + size.y + "_h" + hour + "_";
            void Save(string what) => Phone.SavePng(Path.Combine(folder, name + what + ".png"));

            yield return WaitForStage(PlayStage.Aim);
            Save("1aim");
            PoolBot mind = MindOf(Play);
            BotShot shot = mind.ChooseShot(Play.Match);
            yield return AimTo(shot.Shot.DirectionX, shot.Shot.DirectionY);
            yield return Pull(0.6);
            Save("2pull");
            yield return LetGo(0.6);
            bool hasTap = false;
            bool hasSeat = false;
            bool hasRival = false;
            for (int i = 0; i < 20000 && !(hasTap && hasSeat && hasRival); i++)
            {
                if (Play == null || Play.Stage == PlayStage.Over) break;
                if (!hasTap && Play.Stage == PlayStage.Tap && Play.TapProgress > 0.4)
                {
                    hasTap = true;
                    Save("5tap");
                }
                else if (!hasRival && Play.Stage == PlayStage.RivalAim)
                {
                    hasRival = true;
                    yield return null;
                    Save("6rival");
                }
                else if (Play.Stage == PlayStage.Seat)
                {
                    if (!hasSeat)
                    {
                        yield return WaitUntil(() => Play.TryGetLook(out _, out _) || !Play.Mind.HasLook, "눈길");
                        yield return null;
                        Save("3seat");
                        int seat = mind.ChooseSeat(Play.Match);
                        if (seat == Play.Match.SeatOf(0)) seat = Play.Match.CanSit(5) ? 5 : 2;
                        yield return Touch(UnityEngine.InputSystem.TouchPhase.Began, SeatPixel(seat));
                        yield return WaitUntil(() => Play.TryGetLook(out _, out _) || !Play.Mind.HasLook, "눈길");
                        yield return null;
                        Save("4held");
                        hasSeat = true;
                        yield return Touch(UnityEngine.InputSystem.TouchPhase.Ended, SeatPixel(seat));
                    }
                    else
                    {
                        yield return Decide(mind);
                    }
                }
                else if (Play.Stage == PlayStage.Aim)
                {
                    yield return Decide(mind);
                }

                yield return null;
            }
        }

        /// <summary>지나가는 순간들: 안 닿은 앞발, 상대 차례의 내 앞발(찜), 흰 공을 잃은 구멍과 돌아오는 흰 공, 날아가는 점수, 한 번 더와 마지막 샷, 지워진 차례.</summary>
        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator Capture_PassingMoments([Values(750, 1170, 2048)] int width)
        {
            string folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(folder)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(folder);
            const int Kinds = 8;
            var saved = new bool[Kinds];
            string[] names = { "miss", "claim", "cueLost", "cueBack", "point", "again", "last", "turnLost" };
            int height = width == 750 ? 1334 : width == 1170 ? 2532 : 2732;
            for (ulong seed = 0; seed < 40 && Array.IndexOf(saved, false) >= 0; seed++)
            {
                ColdStart(SystemLanguage.Korean);
                yield return OpenMatch(1 + (int)(seed % 3), 300 + seed, width, height);
                PoolBot mind = MindOf(Play);
                PlayMoment last = default;
                float since = 0f;
                int again = PoolMatch.NoSide;
                float sinceAgain = 0f;
                Table.Happened += moment =>
                {
                    last = moment;
                    since = 0f;
                    if (moment.Kind != PlayMomentKind.Again) return;
                    again = moment.Side;
                    sinceAgain = 0f;
                };
                while (Play != null && Play.Stage != PlayStage.Over)
                {
                    since += Time.deltaTime;
                    sinceAgain += Time.deltaTime;
                    bool isTap = Play.Stage == PlayStage.Tap && Play.TapProgress > 0.42 && Play.TapProgress < 0.55;
                    bool isPotted = last.Kind == PlayMomentKind.Pocketed && since > 0.15f && since < 0.25f;
                    bool isAgain = again == MatchPlay.Me && sinceAgain < 1.1f;
                    int kind = isAgain && sinceAgain > 0.25f && sinceAgain < 0.4f ? 5
                        : isAgain && sinceAgain > 0.95f ? 6
                        : Play.Stage == PlayStage.Seat && Play.Match.LastShot.CueLoss != CueLoss.None && since > 1.1f && since < 1.4f ? 7
                        : isTap && Play.IsTapInVain ? 0
                        : isTap && Play.TapSide == MatchPlay.Me && Play.Match.LastShot.Shooter == MatchPlay.Rival ? 1
                        : isPotted && last.Ball == 0 ? 2
                        : last.Kind == PlayMomentKind.SeatAsked && Play.Match.LastShot.CueLoss != CueLoss.None && since > 0.2f && since < 0.35f ? 3
                        : isPotted ? 4 : -1;
                    if (kind >= 0 && !saved[kind])
                    {
                        saved[kind] = true;
                        Phone.SavePng(Path.Combine(folder, "Moment_" + width + "_" + names[kind] + ".png"));
                    }

                    // 한 번 더의 표시가 다 지나가고, 가위표가 차례를 지울 때까지 기다렸다가 정한다
                    bool isWatching = isAgain || (Play.Match.LastShot.CueLoss != CueLoss.None && Play.Stage == PlayStage.Seat && since < 1.4f);
                    if (isWatching)
                    {
                        yield return null;
                        continue;
                    }

                    if (Play.Stage == PlayStage.Aim)
                    {
                        Shot shot = mind.Tremble(Play.Match, mind.ChooseShot(Play.Match));
                        Play.Aim(shot.DirectionX, shot.DirectionY);
                        Play.Shoot(shot.Speed / Play.Setup.Tuning.MaxSpeed);
                    }
                    else if (Play.Stage == PlayStage.Seat && Play.StageTime > 0.6)
                    {
                        Play.Sit(mind.ChooseSeat(Play.Match));
                    }

                    yield return null;
                }
            }

            Assert.AreEqual(-1, Array.IndexOf(saved, false), "나오지 않은 순간이 있다");
        }
    }
}
#endif
