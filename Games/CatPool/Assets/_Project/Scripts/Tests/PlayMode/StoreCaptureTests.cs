#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// App Store 스크린샷의 바탕이 되는 실제 게임 화면 다섯을 두 언어와 애플이 받는 크기로 남긴다. 화면에는 아무것도 더하거나 빼지 않는다.
    /// 환경 변수 CATPOOL_STORE_DIR 이 없으면 건너뛴다. 칠판 띠는 Art/Pipeline/pool/store_shots.py 가 얹는다. 쓰는 법은 Docs/CatPool/store/README.md 에 있다.
    /// </summary>
    public sealed class StoreCaptureTests : MatchTestBase
    {
        private const string DirVariable = "CATPOOL_STORE_DIR";
        private const int MostSeeds = 60;
        private const int PawHour = 10;
        private const int SeatHour = 11;
        private const int BlockedHour = 12;
        private const int ClockHour = 3;

        // "둘을 한 번에" 의 첫 문제와, 그 묶음이 열리는 시각
        private const int ShownProblem = 31;
        private const int ProblemHour = 4;

        // 앞발이 공에 거의 닿은 때 (툭 하나의 0–1)
        private const double PawIsClose = 0.42;

        private string _folder;
        private SystemLanguage _language;
        private Vector2Int _size;

        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator Capture_StoreScenes(
            [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language, [ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.StoreSizes))] Vector2Int size)
        {
            _folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_folder)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_folder);
            _language = language;
            _size = size;

            // 벽시계가 먼저다. 하던 판이 있으면 게임이 시계 대신 그 판을 이어 연다.
            yield return ShowClock();
            yield return ShowProblem();
            yield return ShowPaw();
            yield return ShowSeat();
            yield return ShowBlocked();
        }

        // 내 앞발이 색 공을 떨어뜨리기 직전. 구멍 곁의 공이 화면 가운데쯤이면 앞발이 잘 보인다.
        private IEnumerator ShowPaw()
        {
            for (ulong seed = 1; seed <= MostSeeds; seed++)
            {
                yield return Begin(PawHour, seed);
                yield return PlayUntil(() => Play.Stage == PlayStage.Tap && Play.TapSide == MatchPlay.Me && !Play.IsTapInVain && Play.TapBall != BallSet.Cue && Play.TapProgress >= PawIsClose);
                if (Play.Stage != PlayStage.Tap) continue;
                Save("1_paw");

                // 첫 장은 이 고양이의 둘레를 크게 보인다. 그 한가운데를 적어 둔다 (왼쪽 위에서 잰 픽셀).
                Vector2 middle = Vector2.Lerp(SeatPixel(Play.SeatOf(MatchPlay.Me)), BallPixel(Play.TapBall), 0.5f);
                File.WriteAllText(PathOf("1_paw", ".txt"), FormattableString.Invariant($"{middle.x:F0} {_size.y - middle.y:F0}"));
                yield break;
            }

            Assert.Fail("내 앞발이 나오는 순간이 없다");
        }

        // 자리를 고르며 누르고 있다: 앞발 호와 찜할 공, 상대의 눈길
        private IEnumerator ShowSeat()
        {
            for (ulong seed = 1; seed <= MostSeeds; seed++)
            {
                yield return Begin(SeatHour, seed);
                yield return PlayUntil(() => Play.Stage == PlayStage.Seat && FindSeatWithBall() != PoolMatch.NoSeat);
                if (Play.Stage != PlayStage.Seat) continue;
                int seat = FindSeatWithBall();
                yield return Touch(TouchPhase.Began, SeatPixel(seat));
                yield return WaitUntil(() => Play.TryGetLook(out _, out _), "눈길");
                for (int i = 0; i < 30; i++) yield return Touch(TouchPhase.Moved, SeatPixel(seat));
                Save("2_seat");
                yield break;
            }

            Assert.Fail("공을 찜하는 자리가 없다");
        }

        // 까미가 막은 구멍으로 공을 곧장 겨눈다: 맞은 공의 선이 까미에 닿아 가위표가 선다
        private IEnumerator ShowBlocked()
        {
            const double BesideTheHole = 0.45;
            for (ulong seed = 1; seed <= MostSeeds; seed++)
            {
                yield return Begin(BlockedHour, seed);
                int opened = Play.SeatOf(MatchPlay.Rival);
                Vector2 toward = default;
                yield return PlayUntil(() => Play.Stage == PlayStage.Aim && Play.Match.ShotCount >= 2 && Play.SeatOf(MatchPlay.Rival) != opened && TryFindShotInto(Play.SeatOf(MatchPlay.Rival), BesideTheHole, out toward));
                if (Play.Stage != PlayStage.Aim) continue;
                yield return AimTo(toward.x, toward.y);
                yield return Wait(0.6f);
                if (!IsBarred()) continue;
                Save("3_blocked");
                yield break;
            }

            Assert.Fail("까미가 옮겨 막은 순간이 없다");
        }

        private IEnumerator ShowProblem()
        {
            FreshStart(_language);
            PassTheFirstRun();
            WinUntil(ProblemHour);
            yield return OpenGame(_size.x, _size.y);
            yield return Press("ShelfButton");
            yield return Press("Problem" + ShownProblem);
            OneShot problem = Play.Problem;
            yield return WaitForStage(PlayStage.Seat);
            yield return Wait(0.6f);
            Save("4_oneshot");
            Assert.AreEqual(OneShotKind.Two, problem.Kind);
        }

        // 3시까지 온 밤. 지나온 시각에 발자국이 있다.
        private IEnumerator ShowClock()
        {
            FreshStart(_language);
            PassTheFirstRun();
            WinUntil(ClockHour);
            yield return OpenGame(_size.x, _size.y);
            yield return Wait(0.6f);
            Save("5_clock");
        }

        private IEnumerator Begin(int hour, ulong seed)
        {
            FreshStart(_language);
            PassTheFirstRun();

            // 앞의 화면은 새 씬이 열린 뒤에 놓는다. 먼저 놓으면 큰 폰의 여백이 배치 모드의 작은 창에 걸려 자리가 없어진다.
            PhoneScreen before = Phone;
            yield return OpenMatch(hour, seed, _size.x, _size.y);
            before?.Release();
        }

        // 보통 솜씨의 손으로 그 순간까지 친다. 오지 않으면 판이 끝나 있다.
        private IEnumerator PlayUntil(Func<bool> isIt)
        {
            PoolBot mind = MindOf(Play);
            while (Play.Stage != PlayStage.Over && !isIt())
            {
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

        // 옮겨 앉으면 앞발이 닿는 데에 색 공이 있는 열린 구멍
        private int FindSeatWithBall()
        {
            for (int pocket = 0; pocket < Play.Setup.Table.PocketCount; pocket++)
            {
                if (pocket == Play.SeatOf(MatchPlay.Me) || !Play.Match.CanSit(pocket)) continue;
                int ball = Play.Match.InReachFrom(MatchPlay.Me, pocket);
                if (ball != BallSet.None && ball != BallSet.Cue) return pocket;
            }

            return PoolMatch.NoSeat;
        }

        // 손가락으로 맞춘 선에서도 가위표가 까미에 섰나
        private bool IsBarred()
        {
            GameObject bar = GameObject.Find("Bar");
            if (bar == null) return false;
            ref readonly Pocket hole = ref Play.Setup.Table.PocketAt(Play.SeatOf(MatchPlay.Rival));
            return hole.IsWithin(bar.transform.position.x, bar.transform.position.y, Play.Setup.Tuning.CatRadius + 0.01);
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }

        private void Save(string name)
        {
            Phone.SavePng(PathOf(name, ".png"));
        }

        private string PathOf(string name, string extension)
        {
            string code = _language == SystemLanguage.Korean ? "ko" : "en";
            return Path.Combine(_folder, code + "_" + _size.x + "x" + _size.y + "_" + name + extension);
        }
    }
}
#endif
