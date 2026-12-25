using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 온라인 대진 카드의 소품 고르기와 함께 보는 하이라이트의 화면을 남긴다 (M2 S4d): 고르는 중, 상대가 다 고름, 시간이 얼마 안 남음,
    /// 모두 고른 뒤 드러난 상대의 소품, 내가 다 고르고 상대를 기다림, 다시 보기와 이모트 줄.
    /// </summary>
    public sealed partial class OnlineCaptureTests
    {
        private const int MaxReplayMatches = 6;
        private const float RevealSettle = 0.5f;

        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator Capture_Online_PicksAndTheSharedReplay([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            string tag = language == SystemLanguage.Korean ? "ko_" : "en_";
            yield return Relaunch(language);
            yield return BootToTitle();

            // 다음 경기는 OpenOnline 이 타이틀로 돌아가 새로 연다
            // 가: 둘 다 고르는 중 → 상대가 먼저 다 고름 → 시간이 얼마 안 남음 → 나도 다 고름 (상대의 소품이 드러난다)
            yield return OpenOnline(new OnlineBedOptions { Seed = 11u, RoundTripMs = 60, LockAt = -1f, RemoteLockAt = -1f, RemotePick = ItemKind.Vacuum });
            BeginPictures();
            for (int i = 0; i < 40; i++) StepOnline(default);
            Assert.IsTrue(Online.PickItem(ItemKind.Spring));
            for (int i = 0; i < 20; i++) StepOnline(default);
            yield return CaptureClock.Wait(CardSettle);
            Save(tag + "p1_both_choosing");

            Assert.IsTrue(Bed.Remote.LockPick());
            for (int i = 0; i < 30; i++) StepOnline(default);
            yield return CaptureClock.Wait(0.2f);
            Save(tag + "p2_rival_ready");

            while (Online.StageTime < Feel.ItemLineupSeconds * 0.88f) StepOnline(default);
            yield return CaptureClock.Wait(0.2f);
            Save(tag + "p3_time_low");

            Assert.IsTrue(Online.LockPick());
            for (int i = 0; i < 12; i++) StepOnline(default);
            Assert.AreEqual(ItemKind.Vacuum, Online.RivalItem, "전제: 닫히고 상대의 소품이 드러났다");
            yield return CaptureClock.Wait(RevealSettle);
            Save(tag + "p4_both_ready_revealed");
            EndPictures();

            // 나: 내가 먼저 다 고르고 상대를 기다린다. 이모트를 주고받는다.
            yield return OpenOnline(new OnlineBedOptions { Seed = 11u, RoundTripMs = 60, LockAt = -1f, RemoteLockAt = -1f, MyPick = ItemKind.Box });
            BeginPictures();
            for (int i = 0; i < 60; i++) StepOnline(default);
            Assert.IsTrue(Online.LockPick());
            for (int i = 0; i < 30; i++) StepOnline(default);
            yield return CaptureClock.Wait(CardSettle);
            Save(tag + "p5_mine_ready");
            yield return Emote(EmoteKind.Happy, EmoteKind.Meow);
            Save(tag + "p6_mine_ready_emotes");
            EndPictures();

            // 다: 함께 보는 하이라이트와 이모트 줄. 볼 만한 장면이 나오는 판까지 한다.
            for (int match = 0; ; match++)
            {
                Assert.Less(match, MaxReplayMatches, "다시 볼 장면이 나오지 않는다");
                yield return OpenOnline(new OnlineBedOptions { Seed = 11u + (uint)match, RoundTripMs = 60 });
                yield return PlayOnlineUntil(() => Online.Stage == MatchStage.Replay || Online.Stage == MatchStage.Result, "다시 보기나 결과");
                if (Online.Stage == MatchStage.Replay) break;
            }

            BeginPictures();
            for (int i = 0; i < 40; i++) StepOnline(default);
            yield return CaptureClock.Wait(0.3f);
            Save(tag + "r1_replay");
            yield return Emote(EmoteKind.Startle, EmoteKind.Happy);
            Save(tag + "r2_replay_emotes");
            while (Online.Stage == MatchStage.Replay && Online.Replay.SecondsToMoment > 0.05f) StepOnline(default);
            yield return CaptureClock.Wait(0.1f);
            Save(tag + "r3_replay_moment");
            EndPictures();
        }
    }
}
