#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>App Store 스크린샷의 여섯째 장: 옆 당구대의 사구. 나머지 다섯과 쓰는 법은 StoreCaptureTests 와 같다.</summary>
    public sealed class CaromStoreCaptureTests : CaromTestBase
    {
        private const string Name = "6_carom";
        private const ulong MostSeeds = 200;
        private const int Kkami = 2;

        // 선은 당기기 전에 보통 세기 (0.5) 로 그린다. 정말 그렇게 칠 샷만 고른다.
        private const double ShownPower = 0.5;
        private const double PowerSlack = 0.12;

        // 작은 그림에서도 휜 것이 보일 만큼
        private const double LeastTip = 0.5;

        // 공 셋이 당구대의 가운데쯤에 모여 있어야 작은 그림에서도 한눈에 든다
        private const double FarthestFromMiddle = 0.35;
        private const double WidestSpread = 0.45;

        // 처음 찾은 판. 같은 씨앗은 같은 판이라 다음 크기와 언어는 여기서부터 찾는다 (찾는 데 2분쯤 걸린다)
        private static ulong s_seed = 1;

        // 까미가 공 하나를 잡고 있고, 나는 당점을 옮겨 그 공부터 둘 다 맞히는 길을 겨눈다
        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator Capture_TheOtherTable(
            [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language, [ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.StoreSizes))] Vector2Int size)
        {
            string folder = StoreFolder.Open();
            FreshStart(language);
            PassTheFirstRun();
            yield return OpenBoard(size.x, size.y);
            for (ulong seed = s_seed; seed <= MostSeeds; seed++)
            {
                Opener.Open(Kkami, CaromGame.Four, 1, seed, CaromPlay.Me);
                CaromShot shot = default;
                yield return PlayRound(null, () => Round.Match.ShotCount >= 2 && Round.Stage == CaromStage.Aim && Round.HeldBall != CaromBalls.None && TryFindBend(out shot));
                if (Round.Stage != CaromStage.Aim) continue;
                Snap(shot);
                yield return Wait(0.6f);
                Phone.SavePng(StoreFolder.PathOf(folder, language, size, Name, ".png"));
                s_seed = seed;
                yield break;
            }

            Assert.Fail("당점으로 둘 다 맞히는 순간이 없다");
        }

        private bool TryFindBend(out CaromShot shot)
        {
            shot = default;
            if (!IsSeenClose()) return false;
            shot = MyMind().ChooseShot(Round.Match).Shot;
            if (shot.TipX * shot.TipX + shot.TipY * shot.TipY < LeastTip * LeastTip || Math.Abs(shot.Power - ShownPower) > PowerSlack) return false;
            shot = CaromShot.Toward(shot.DirectionX, shot.DirectionY, ShownPower, shot.TipX, shot.TipY);
            return new CaromTrial(Round.Setup).Scores(Round.Match, shot);
        }

        private bool IsSeenClose()
        {
            double[] heights = { Round.Match.Balls.Y(CaromBalls.OwnOf(CaromPlay.Me)), Round.Match.Balls.Y(CaromBalls.FirstRed), Round.Match.Balls.Y(CaromBalls.FirstRed + 1) };
            double middle = heights.Average();
            return Math.Abs(middle - Round.Setup.Table.Length * 0.5) < FarthestFromMiddle && heights.All(y => Math.Abs(y - middle) < WidestSpread);
        }
    }
}
#endif
