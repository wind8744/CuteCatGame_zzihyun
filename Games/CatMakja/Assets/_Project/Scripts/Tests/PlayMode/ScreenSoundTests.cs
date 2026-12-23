using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Stickers;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>경기 밖의 소리: 화면과 카드, 연습, 결과와 새 소식, 엔딩. 진동의 틈도 여기서 본다.</summary>
    public sealed class ScreenSoundTests : SoundTestBase
    {
        private const string FurCard = FurCanvas + "/Card";
        private const float RevealWait = 3.5f;

        [UnityTest]
        public IEnumerator Title_TurningPages_PlaysPaper()
        {
            yield return BootToTitle();
            Listen();
            yield return Tap(SettingsButton);
            Assert.AreEqual(1, CountHeard("SFX_UI_Page"));
            Assert.AreEqual("BGM_Title", Player.CurrentMusic.name);
            yield return Tap(SettingsCloseButton);
            yield return Tap(MapPickerButton);
            Assert.AreEqual(3, CountHeard("SFX_UI_Page"));
        }

        // 칸을 바로 누르고, 고른 칸의 제곱만큼 들린다 (공통 패키지 core 0.12.0 · ui 0.8.0). 끝의 크기는 예전 그대로다
        [UnityTest]
        public IEnumerator Settings_VolumePipTouched_IsSavedAndHeardAsItsSquare()
        {
            yield return BootToTitle();
            Listen();
            var volumes = new List<float>();
            Player.Played += (cue, clip, volume, pitch) => volumes.Add(volume);
            var settings = Services.Get<DeviceSettings>();
            yield return Tap(SettingsButton);
            var more = Find(SettingsCard + "/Sfx/MoreButton").GetComponent<Button>();
            Assert.IsFalse(more.interactable, "처음 음량은 끝이다");

            volumes.Clear();
            yield return Tap(SettingsCard + "/LeftHanded");
            yield return Tap(SettingsCard + "/Sfx/Pip3");
            Assert.AreEqual(0.8f, settings.SfxVolume, 0.001f);
            Assert.IsTrue(more.interactable);
            yield return Tap(SettingsCard + "/LeftHanded");
            Assert.AreEqual(2, volumes.Count, string.Join(", ", Heard));
            Assert.AreEqual(volumes[0] * 0.64f, volumes[1], 0.001f);

            yield return Tap(SettingsCard + "/Music/Pip0");
            Assert.AreEqual(0.2f, settings.MusicVolume, 0.001f, "첫 칸은 0 이 아니다");
        }

        [UnityTest]
        public IEnumerator Fur_Picked_TheHeroAnswers()
        {
            yield return FreshInstall(SystemLanguage.English);
            yield return BootToTitle();
            Listen();
            yield return Tap(StartButton);
            CollectionAssert.DoesNotContain(Heard, "SFX_Hero_Meow", "열기만 해서는 말하지 않는다");
            yield return Tap(FurCard + "/Fur_GreyTabby");
            Assert.AreEqual(1, CountHeard("SFX_Hero_Meow"));
        }

        [UnityTest]
        public IEnumerator Ending_AndItsCredits_ShareOneSong()
        {
            yield return BootToTitle();
            Services.Get<GameFlow>().Page = TitlePage.Ending;
            Listen();
            yield return Services.Get<ISceneFlow>().LoadAsync(SceneNames.Title);
            yield return WaitForScene(SceneNames.Title);
            Assert.AreEqual("BGM_Ending", Player.CurrentMusic.name);
            CollectionAssert.IsSubsetOf(new[] { "SFX_News_Crown", "SFX_Crowd_Confetti" }, Heard);
            var show = Find(EndingCanvas).GetComponent<CutShow>();
            while (IsShown(EndingCanvas))
            {
                int cut = show.Index;
                yield return WaitUntil(() => Find(EndingCanvas + "/Hint").GetComponent<CanvasGroup>().alpha > 0f, "컷 " + cut);
                yield return Tap(EndingCanvas + "/SkipArea");
            }

            Find(CreditsCanvas);
            Assert.AreEqual("BGM_Ending", Player.CurrentMusic.name, "크레딧까지 이어진다");
        }

        [UnityTest]
        public IEnumerator Opening_ShowsItselfWithACard()
        {
            yield return BootToTitle();
            Services.Get<CampaignProgress>().FinishEnding();
            Listen();
            yield return BootToTitle();
            Assert.IsTrue(IsShown(OpeningCanvas), "전제: 도전장이 떴다");
            CollectionAssert.Contains(Heard, "SFX_UI_Card");
        }

        [UnityTest]
        public IEnumerator Picker_LockedItem_SaysNo()
        {
            yield return OpenSoundMatch();
            yield return Tap(PickButtonPrefix + ItemKind.Spring);
            Assert.AreEqual(1, CountHeard("SFX_UI_Tap"), "고르면 톡");
            Assert.AreEqual(0, CountHeard("SFX_UI_Deny"));

            LineupReady lineup = default;
            var bus = Services.Get<EventBus>();
            bus.Subscribe<LineupReady>(ready => lineup = ready);
            Match.Restart();
            yield return null;
            lineup.LockedItems = 1 << (int)ItemKind.Vacuum;
            bus.Publish(lineup);
            yield return null;
            Heard.Clear();
            yield return Tap(PickButtonPrefix + ItemKind.Vacuum);
            CollectionAssert.AreEqual(new[] { "SFX_UI_Deny" }, Heard);
        }

        [UnityTest]
        public IEnumerator Result_NewsComesOneByOne_AfterTheReveal()
        {
            yield return OpenSoundMatch();
            while (Director.Stage != MatchStage.Result) Step();
            var bus = Services.Get<EventBus>();
            RecordRace race = UnityEngine.Object.FindAnyObjectByType<RecordRace>();
            yield return WaitUntil(() => !race.IsRunning, "첫 달리기");
            yield return new WaitForSecondsRealtime(RevealWait);
            Player.StopMusic(0f);
            bus.Publish(new MatchBegan());
            Heard.Clear();
            bus.Publish(new ResultReady
            {
                News = new MatchNews { Stickers = default(StickerSet).With((StickerId)0), IsStamped = true, IsRunRecord = true, IsHoldRecord = true, IsCrowned = true },
            });
            bus.Publish(new MatchEnded(true, false, new TeamScore(true, 21.37f, 1f), new TeamScore(true, 21.61f, 1f)));
            yield return null;
            StringAssert.StartsWith("BGM_Win", Player.CurrentMusic.name, "승패의 곡은 카드가 승패를 보이는 순간에 나온다");
            CollectionAssert.AreEqual(new[] { "SFX_Race_Roll" }, Heard, "달리는 동안에는 북뿐이다");
            Assert.AreEqual(1, Player.ActiveVoices);

            yield return WaitUntil(() => Heard.Count > 1, "다 달리기");
            Assert.AreEqual("SFX_News_Stamp", Heard[1], "두 기록이 찍힌다");
            Heard.Clear();
            yield return new WaitForSecondsRealtime(RevealWait);
            string[] news = Heard.Where(name => name.StartsWith("SFX_News", StringComparison.Ordinal) || name == "SFX_UI_Sticker").ToArray();
            CollectionAssert.AreEqual(new[] { "SFX_UI_Sticker", "SFX_News_Stamp", "SFX_News_Record", "SFX_News_Crown" }, news);
            yield return WaitUntil(() => Player.CurrentMusic != null && Player.CurrentMusic.name == "BGM_Title", "결과의 곡 뒤에 이어지는 곡");
        }

        [UnityTest]
        public IEnumerator Result_RaceSkipped_StampsAtOnceOverTheSameSong()
        {
            yield return OpenSoundMatch();
            while (Director.Stage != MatchStage.Result) Step();
            yield return null;
            AudioClip song = Player.CurrentMusic;
            Assert.IsTrue(song.name.StartsWith("BGM_Win", StringComparison.Ordinal) || song.name.StartsWith("BGM_Lose", StringComparison.Ordinal), song.name);
            Heard.Clear();
            RecordRace race = UnityEngine.Object.FindAnyObjectByType<RecordRace>();
            yield return Tap(ResultCanvas + "/Content/SkipArea");
            Assert.IsFalse(race.IsRunning);
            Assert.AreEqual(1, CountHeard("SFX_News_Stamp"), "넘긴 순간에 한 번 찍힌다");
            Assert.AreSame(song, Player.CurrentMusic, "승패의 곡은 다시 시작하지 않는다");
        }

        [UnityTest]
        public IEnumerator Result_LeftBeforeTheReveal_LeavesNoDrumRoll()
        {
            yield return OpenSoundMatch();
            while (Director.Stage != MatchStage.Result) Step();
            yield return null;
            CollectionAssert.Contains(Heard, "SFX_Race_Roll");
            Match.Restart();
            Player.StopAllSounds();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(0, Player.ActiveVoices, "앞 경기의 북이 남는다");
            StringAssert.StartsWith("BGM_Match_", Player.CurrentMusic.name);
        }

        [UnityTest]
        public IEnumerator Reward_IsAnnounced_AndCaptionsTick()
        {
            yield return OpenSoundMatch();
            var bus = Services.Get<EventBus>();
            Heard.Clear();
            bus.Publish(new CommentaryShown("…"));
            CollectionAssert.AreEqual(new[] { "SFX_UI_Caption" }, Heard);
            bus.Publish(new RewardShown(ItemKind.Box));
            CollectionAssert.IsSubsetOf(new[] { "SFX_Item_Get", "SFX_Crowd_Confetti" }, Heard);
            yield return null;
            yield return null;
            Assert.Less(Player.MusicDip, 1f, "나팔이 들리게 음악이 물러난다");
        }

        [UnityTest]
        public IEnumerator Practice_EachStep_HasItsSound()
        {
            yield return BootToTitle();
            Services.Get<GameFlow>().ChoosePractice(TitlePage.Menu);
            Listen();
            yield return Services.Get<ISceneFlow>().LoadAsync(SceneNames.Game);
            yield return WaitForScene(SceneNames.Game);
            Assert.AreEqual(1, CountHeard("SFX_Practice_Next"), "첫 장면");
            Assert.AreEqual(0, CountHeard("SFX_Match_Go"), "연습에는 시작 구호가 없다");

            PracticeSession session = UnityEngine.Object.FindAnyObjectByType<PracticeSession>();
            session.Retry();
            Assert.AreEqual(1, CountHeard("SFX_Practice_Retry"));
            session.Open(1);
            Assert.AreEqual(2, CountHeard("SFX_Practice_Next"));
            var bus = Services.Get<EventBus>();
            bus.Publish(new PracticeStep(1, 5, default, false, true));
            Assert.AreEqual(3, Heard.Count(name => name.StartsWith("SFX_Practice_", StringComparison.Ordinal)), "털이 서는 것은 장면이 바뀐 것이 아니다");
            bus.Publish(new PracticeStep(1, 5, default, true, false));
            Assert.AreEqual(1, CountHeard("SFX_Practice_Good"));
            session.Open(4);
            bus.Publish(new PracticeStep(4, 5, default, false, false, true));
            Assert.AreEqual(1, CountHeard("SFX_Practice_Good"), "못 하고 넘어가는 것은 칭찬하지 않는다");
            Assert.AreEqual(0, CountHeard("SFX_Practice_Done"));
            bus.Publish(new PracticeStep(4, 5, default, true, false));
            Assert.AreEqual(1, CountHeard("SFX_Practice_Done"));
        }

        [UnityTest]
        public IEnumerator Haptics_InARow_OnlyTheStrongerComesThrough()
        {
            yield return BootToTitle();
            var played = new RecordingHaptics();
            Services.Unregister<IHaptics>();
            Services.Register<IHaptics>(played);
            yield return TouchStart();
            Match.enabled = false;
            int me = Director.PlayerCat;
            SimEvent dash = Make(SimEventType.LungeStart, me);
            SimEvent strike = Make(SimEventType.Hit, me, 2f, SimEvent.FlagCharged);
            yield return new WaitForSecondsRealtime(0.3f);
            played.Kinds.Clear();
            Raise(dash);
            Raise(dash);
            Raise(strike);
            Raise(dash);
            CollectionAssert.AreEqual(new[] { HapticKind.Light, HapticKind.Heavy }, played.Kinds);
            yield return new WaitForSecondsRealtime(0.3f);
            Raise(dash);
            Assert.AreEqual(3, played.Kinds.Count, "틈이 지나면 다시 울린다");

            var bus = Services.Get<EventBus>();
            yield return new WaitForSecondsRealtime(0.3f);
            bus.Publish(new MatchEnded(false, false, default, default));
            Assert.AreEqual(3, played.Kinds.Count, "지면 울리지 않는다");
            bus.Publish(new MatchEnded(true, false, default, default));
            Assert.AreEqual(HapticKind.Success, played.Kinds[3]);

            Services.Get<DeviceSettings>().SetVibration(false);
            yield return new WaitForSecondsRealtime(0.3f);
            Raise(strike);
            bus.Publish(new RewardShown(ItemKind.Box));
            Assert.AreEqual(4, played.Kinds.Count, "설정에서 끄면 울리지 않는다");
        }
    }
}
