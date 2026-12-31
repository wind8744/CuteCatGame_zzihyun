#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>CATPOOL_CAPTURE_DIR 를 주면 판의 국면마다 화면을 남긴다: 겨눔, 당김, 자리 고르기, 상대의 겨눔, 앞발. 사람이 눈으로 본다.</summary>
    public sealed class MatchCaptureTests : MatchTestBase
    {
        private const string DirVariable = "CATPOOL_CAPTURE_DIR";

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
    }
}
#endif
