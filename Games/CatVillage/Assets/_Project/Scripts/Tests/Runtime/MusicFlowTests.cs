using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Audio;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using CatGames.OtherAudio;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 실제 씬에서 곡과 환경음이 하루, 잠, 지역, 축제, 물가, 타이틀, 다른 앱을 따르는 흐름 (M10e S6). 무엇이 나야 하는지의 표는 MusicPlanTests 가 본다.
    /// 넘어가는 길이는 실제 시간이라 시계를 멈추고 기다린다.
    /// </summary>
    public sealed class MusicFlowTests : SoundTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string HomeRegionId = "Home";
        private const string FarmSpawn = "FromVillage";
        private const string VillageSpawn = "FromFarm";
        private const string BedSpawn = "BedSide";
        private const string TitleSong = "BGM_Title";
        private const string EveningSong = "BGM_Evening";
        private const string FestivalSong = "BGM_Festival";
        private const string DaySongPrefix = "BGM_Day_Spring_";
        private const string SpringBed = "BGM_Amb_DaySpring";
        private const string NightBed = "BGM_Amb_NightWarm";
        private const string HomeBed = "BGM_Amb_Home";
        private const string Crowd = "BGM_Amb_Festival";
        private const string Water = "BGM_Amb_Water";
        private const string MorningJingle = "SFX_Jingle_Morning_Spring";
        private const string GearName = "Settings";

        // 맑은 봄날. 쉬는 아침도 쉬는 저녁도 아니다
        private const int ClearDay = 2;

        // 저녁 곡이 나고, 그다음 날은 쉬는 아침이다
        private const int DayBeforeRest = 15;
        private const int FestivalDay = 20;
        private const int Breakfast = 480;
        private const int Noon = 720;
        private const int Evening = 1020;
        private const int BeforeNight = 1259;
        private const int Night = 1260;
        private const float Tolerance = 0.002f;
        private const float Slack = 0.4f;

        private readonly Vector2Int _field = new Vector2Int(4, 10);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);

        // 농장의 연못은 (18, 11)–(21, 13) 이다
        private readonly Vector2Int _shore = new Vector2Int(17, 12);

        private MusicSettings Music => Board.Audio.Music;

        // 아침 징글의 끝에서 그날의 곡이 시작하기까지
        private float MorningSeconds => Board.Audio.Get(SoundId.JingleMorningSpring).GetCue(0).GetClip(0).length + Music.AfterJingleSeconds;

        [TearDown]
        public void TearDown()
        {
            StopListening();
            Services.Unregister<IOtherAudio>();
        }

        [UnityTest]
        public IEnumerator Night_FadesEverything_ThenMorningJingleThenDaySong()
        {
            yield return Open(ClearDay, Evening, FarmRegionId, _field);
            yield return Wait(Music.SongInSeconds);
            AssertSong(EveningSong, Music.SongVolume, "노을");

            yield return SleepToSummary();
            yield return Wait(Music.SleepSeconds);
            AssertSilent("정산 창이 떠 있는데");

            double jingleTime = 0d;
            Sounds.Played += (cue, clip, volume, pitch) =>
            {
                if (clip.name == MorningJingle)
                {
                    jingleTime = Time.realtimeSinceStartupAsDouble;
                }
            };
            yield return DismissSummary();
            yield return PlayModeTestHelpers.WaitUntil(() => jingleTime > 0d, "아침 징글이 남");
            yield return null;
            Assert.AreEqual(HomeBed, BedName(), "아침이 보이면 환경음이 먼저다");
            Assert.IsNull(Sounds.CurrentMusic, "징글과 곡이 겹친다");
            yield return PlayModeTestHelpers.WaitUntil(() => Sounds.CurrentMusic != null, "그날의 곡이 남");
            float jingle = Board.Audio.Get(SoundId.JingleMorningSpring).GetCue(0).GetClip(0).length;
            Assert.AreEqual(
                jingle + Music.AfterJingleSeconds, (float)(Time.realtimeSinceStartupAsDouble - jingleTime), 0.15f, "징글이 끝나고 1초 뒤가 아니다");
            StringAssert.StartsWith(DaySongPrefix, Sounds.CurrentMusic.name);

            // 집 안이라 처음부터 작다
            yield return Wait(Music.SongInSeconds);
            Assert.AreEqual(Music.SongVolume * Music.IndoorSongScale, SongVolume(), Tolerance, "집 안의 곡");
            Assert.AreEqual(1, PlayingMusic().Count(), "곡이 겹쳐 남았다");
        }

        // 켜 둔 채 앱을 내렸다 돌아온 길 (AwayTests 와 같다)
        [UnityTest]
        public IEnumerator Away_FromASong_IsSilentUnderTheWindow_ThenOneJingleAndOneSong()
        {
            yield return Open(ClearDay, Evening, FarmRegionId, _field);
            yield return Wait(Music.SongInSeconds);
            AssertSong(EveningSong, Music.SongVolume, "전제: 노을");

            yield return LeaveAndReturn();
            yield return WaitForAwaySummary();
            yield return AssertQuietUnderTheWindow();
            yield return DismissSummary();
            yield return AssertOneMorning(true);
        }

        [UnityTest]
        public IEnumerator Away_IntoARestMorning_LeavesNoSongBehind()
        {
            yield return Open(DayBeforeRest, Evening, FarmRegionId, _field);
            Assert.IsTrue(IsRestMorning(DayBeforeRest + 1), "전제: 쉬는 아침");
            yield return Wait(Music.SongInSeconds);
            AssertSong(EveningSong, Music.SongVolume, "전제: 노을");

            yield return LeaveAndReturn();
            yield return WaitForAwaySummary();
            yield return AssertQuietUnderTheWindow();
            yield return DismissSummary();
            yield return AssertOneMorning(false);
        }

        [UnityTest]
        public IEnumerator Away_WhileTheSummaryIsOpen_HasOnlyOneMorning()
        {
            yield return Open(ClearDay, Evening, FarmRegionId, _field);
            yield return Wait(Slack);
            yield return SleepToSummary();
            yield return LeaveAndReturn();

            // 정산을 닫으면 곧바로 그동안이다. 그 사이의 아침은 보이지 않는다
            PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
            yield return WaitForAwaySummary();
            yield return AssertQuietUnderTheWindow();
            yield return DismissSummary();
            yield return AssertOneMorning(true);
        }

        [UnityTest]
        public IEnumerator ShortDays_RestTheMorning_AndKeepTheEvening()
        {
            yield return Open(ClearDay, Breakfast, FarmRegionId, _field);
            yield return Wait(Music.SongInSeconds);
            StringAssert.StartsWith(DaySongPrefix, Sounds.CurrentMusic.name);

            // 곡을 들은 지 몇 초 만에 다음 날이다
            Assert.IsFalse(IsRestMorning(ClearDay + 1), "전제: 날짜로는 쉬지 않는 아침");
            yield return SleepToSummary();
            yield return DismissSummary();
            yield return AssertOneMorning(false);
            Cycle.SetTime(ClearDay + 1, Evening);
            yield return Wait(Slack);
            Assert.AreEqual(EveningSong, Sounds.CurrentMusic.name, "아침을 쉰 날의 노을");
        }

        [UnityTest]
        public IEnumerator Regions_KeepTheSong_AndHomeQuietsIt()
        {
            yield return Open(ClearDay, Breakfast, FarmRegionId, _field);
            yield return Wait(Music.RegionBedSeconds);
            AudioClip song = Sounds.CurrentMusic;
            StringAssert.StartsWith(DaySongPrefix, song.name);
            AssertBed(SpringBed, Music.AmbienceVolume, "곡이 나는 바깥");
            int at = SourceOf(song).timeSamples;

            Assert.IsTrue(World.WarpTo(VillageRegionId, VillageSpawn));
            yield return Wait(Slack);
            AssertSong(song.name, Music.SongVolume, "마을");
            Assert.AreEqual(SpringBed, BedName(), "바깥끼리 옮겼는데 바탕이 바뀌었다");

            Assert.IsTrue(World.WarpTo(HomeRegionId, BedSpawn));
            yield return Wait(Music.RegionBedSeconds);
            AssertSong(song.name, Music.SongVolume * Music.IndoorSongScale, "집");
            AssertBed(HomeBed, Music.AmbienceVolume, "집");
            Assert.IsNull(Sounds.GetAmbient(MusicDirector.WaterSlot), "집에서 물소리가 난다");

            Assert.IsTrue(World.WarpTo(FarmRegionId, FarmSpawn));
            yield return Wait(Music.IndoorBedSeconds);
            AssertSong(song.name, Music.SongVolume, "다시 바깥");
            AssertBed(SpringBed, Music.AmbienceVolume, "다시 바깥");
            Assert.Greater(SourceOf(song).timeSamples, at, "곡이 처음으로 돌아갔다");
        }

        [UnityTest]
        public IEnumerator SongEnd_LeavesOnlyAmbience_ALittleLouder()
        {
            yield return Open(ClearDay, Breakfast, FarmRegionId, _field);
            yield return Wait(Music.RegionBedSeconds);
            yield return EndSong();
            yield return Wait(Music.AloneSeconds);
            Assert.IsFalse(Sounds.IsMusicPlaying, "끝난 곡이 다시 났다");
            AssertBed(SpringBed, Music.AmbienceVolume * Music.AloneScale, "곡이 없는 바깥");

            // 시계가 흘러도 그날의 곡은 한 번이다. 노을에 저녁 곡이 온다
            Cycle.SetTime(ClearDay, Breakfast + 60);
            yield return Wait(Slack);
            Assert.IsFalse(Sounds.IsMusicPlaying);
            Cycle.SetTime(ClearDay, Evening);
            yield return Wait(Music.AloneSeconds);
            AssertSong(EveningSong, Music.SongVolume, "노을");
            AssertBed(SpringBed, Music.AmbienceVolume, "저녁 곡이 나는 바깥");
        }

        [UnityTest]
        public IEnumerator Night_CrossesTheBedSlowly()
        {
            yield return Open(ClearDay, BeforeNight, FarmRegionId, _field);
            yield return Wait(Music.RegionBedSeconds);
            float alone = Music.AmbienceVolume * Music.AloneScale;
            Assert.IsNull(Sounds.CurrentMusic, "밤에 곡이 난다");
            AssertBed(SpringBed, alone, "밤이 되기 전");

            Cycle.SetTime(ClearDay, Night);
            yield return PlayModeTestHelpers.WaitForRealSeconds(1f);
            Assert.AreEqual(NightBed, BedName());
            Assert.Less(Sounds.GetAmbientVolume(MusicDirector.BedSlot), alone * 0.5f, "밤의 소리가 갑자기 커졌다");
            Assert.IsNotNull(SourceOf(ClipNamed(SpringBed)), "낮의 소리가 뚝 끊겼다");
            yield return Wait(Music.HourBedSeconds - 1f);
            AssertBed(NightBed, alone, "밤");
            Assert.IsNull(SourceOf(ClipNamed(SpringBed)), "낮의 소리가 남았다");
            yield return null;
            Assert.AreEqual(AudioDataLoadState.Unloaded, ClipNamed(SpringBed).loadState, "다 쓴 낮의 소리가 메모리에 남았다");
        }

        [UnityTest]
        public IEnumerator Festival_InTheVillage_WinsAndGivesTheEveningBack()
        {
            yield return Open(FestivalDay, Evening, FarmRegionId, _field);
            yield return Wait(Music.SongInSeconds);
            AssertSong(EveningSong, Music.SongVolume, "마을 밖의 노을");
            Assert.IsNull(Sounds.GetAmbient(MusicDirector.PlaceSlot), "마을 밖에서 웅성거린다");

            Assert.IsTrue(World.WarpTo(VillageRegionId, VillageSpawn));
            yield return Wait(Music.CrossSeconds);
            AssertSong(FestivalSong, Music.SongVolume, "축제");
            Assert.IsTrue(SourceOf(Sounds.CurrentMusic).loop, "축제 곡은 고리다");
            Assert.AreEqual(Crowd, Sounds.GetAmbient(MusicDirector.PlaceSlot).name);
            Assert.AreEqual(SpringBed, BedName(), "축제에도 바탕은 그대로다");
            Assert.AreEqual(1, PlayingMusic().Count(), "저녁 곡이 남았다");

            // 저녁 곡은 첫머리만 들었으므로 돌아온다. 축제가 다 줄어든 뒤다
            Assert.IsTrue(World.WarpTo(FarmRegionId, FarmSpawn));
            yield return PlayModeTestHelpers.WaitForRealSeconds(Music.FestivalLeaveSeconds * 0.5f);
            Assert.IsNull(Sounds.CurrentMusic, "축제가 줄기 전에 다음 곡이 왔다");
            yield return Wait(Music.FestivalLeaveSeconds * 0.5f + Music.SongInSeconds);
            AssertSong(EveningSong, Music.SongVolume, "마을을 떠난 뒤");
            Assert.IsNull(Sounds.GetAmbient(MusicDirector.PlaceSlot), "떠났는데 웅성거린다");
        }

        [UnityTest]
        public IEnumerator Festival_AfterTheDaySongEnded_DoesNotRepeatIt()
        {
            yield return Open(FestivalDay, 600, FarmRegionId, _field);
            yield return Wait(Slack);
            StringAssert.StartsWith(DaySongPrefix, Sounds.CurrentMusic.name);
            yield return EndSong();

            Assert.IsTrue(World.WarpTo(VillageRegionId, VillageSpawn));
            yield return Wait(Music.SongInSeconds);
            AssertSong(FestivalSong, Music.SongVolume, "축제");
            Assert.IsTrue(World.WarpTo(FarmRegionId, FarmSpawn));
            yield return Wait(Music.FestivalLeaveSeconds + Slack);
            Assert.IsNull(Sounds.CurrentMusic, "이미 끝까지 들은 곡이 또 났다");
        }

        [UnityTest]
        public IEnumerator Water_GetsLouderNearby()
        {
            yield return Open(ClearDay, Noon, FarmRegionId, _field);
            yield return Wait(Music.RegionBedSeconds);
            Assert.AreEqual(Water, Sounds.GetAmbient(MusicDirector.WaterSlot).name);
            Assert.AreEqual(0f, Sounds.GetAmbientVolume(MusicDirector.WaterSlot), Tolerance, "먼 밭에서 물소리가 난다");

            StandAt(_shore);
            yield return Wait(Music.RegionBedSeconds);
            Assert.AreEqual(Music.AmbienceVolume * Music.AloneScale, Sounds.GetAmbientVolume(MusicDirector.WaterSlot), Tolerance, "물가");
        }

        [UnityTest]
        public IEnumerator Window_Open_KeepsTheSongGoing()
        {
            yield return Open(ClearDay, Breakfast, FarmRegionId, _field);
            yield return Wait(Music.SongInSeconds);
            AudioClip song = Sounds.CurrentMusic;
            PlayModeTestHelpers.Click(GameObject.Find(HudCanvasName).transform, GearName);
            yield return Settle();
            Assert.IsTrue(Cycle.IsBusy, "전제: 설정 창");
            int at = SourceOf(song).timeSamples;
            yield return Wait(Slack);
            AssertSong(song.name, Music.SongVolume, "창이 떠 있는 동안");
            Assert.Greater(SourceOf(song).timeSamples, at, "창이 뜨자 곡이 멈췄다");
        }

        [UnityTest]
        public IEnumerator TitleAndBack_HandsOverWithoutLeftovers()
        {
            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, "clock", PlayModeTestHelpers.ClockJson(ClearDay, Breakfast));
            RestartSaveSystem();
            FreezeTime();
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            ListenToSounds();
            yield return Wait(Music.SongInSeconds);
            AssertSong(TitleSong, Music.SongVolume, "타이틀");
            Assert.IsTrue(SourceOf(Sounds.CurrentMusic).loop, "타이틀 곡은 고리다");
            Assert.IsNull(Sounds.GetAmbient(MusicDirector.BedSlot), "타이틀에 환경음이 있다");

            // 이어하기를 누른 순간부터 줄어든다
            Services.Get<EventBus>().Publish(new GameStarting());
            Assert.IsNull(Sounds.CurrentMusic, "시작했는데 타이틀 곡이 줄지 않는다");
            yield return LoadGame();
            yield return Wait(Music.RegionBedSeconds);
            StringAssert.StartsWith(DaySongPrefix, Sounds.CurrentMusic.name);
            Assert.AreEqual(1, PlayingMusic().Count(), "타이틀 곡이 게임에 남았다");
            Assert.IsNotNull(Sounds.GetAmbient(MusicDirector.BedSlot));

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            yield return Wait(Music.LeaveSeconds);
            AssertSong(TitleSong, Music.SongVolume, "다시 타이틀");
            Assert.AreEqual(1, PlayingMusic().Count(), "게임의 곡이 타이틀에 남았다");
            AssertNoAmbience("다시 타이틀");
        }

        [UnityTest]
        public IEnumerator OtherAppMusic_SilencesOnlyTheBackdrop()
        {
            var other = new FixedOtherAudio(false);
            Services.Unregister<IOtherAudio>();
            Services.Register<IOtherAudio>(other);
            yield return Open(ClearDay, Breakfast, FarmRegionId, _field);
            yield return Wait(Music.RegionBedSeconds);
            AudioClip song = Sounds.CurrentMusic;
            int at = SourceOf(song).timeSamples;

            other.Set(true);
            yield return PlayModeTestHelpers.WaitForRealSeconds(Music.OtherAudioSeconds * 0.4f);
            Assert.That(SongVolume(), NUnit.Framework.Is.InRange(Tolerance, Music.SongVolume - Tolerance), "1초에 걸쳐 줄지 않는다");
            yield return Wait(Music.OtherAudioSeconds);
            Assert.AreEqual(0f, SongVolume(), "다른 앱의 음악 위로 곡이 난다");
            Assert.AreEqual(0f, SourceOf(Sounds.GetAmbient(MusicDirector.BedSlot)).volume, "다른 앱의 음악 위로 환경음이 난다");
            Board.Request(SoundId.HeartPop);
            yield return Settle();
            Assert.AreEqual(Board.Audio.Get(SoundId.HeartPop).GetCue(0).Volume, PlayedVolumes.Last(), Tolerance, "효과음까지 줄었다");

            other.Set(false);
            yield return Wait(Music.OtherAudioSeconds);
            AssertSong(song.name, Music.SongVolume, "다른 앱이 멈춘 뒤");
            Assert.Greater(SourceOf(song).timeSamples, at, "곡이 처음으로 돌아갔다");
        }

        [UnityTest]
        public IEnumerator OtherAppMusic_AlreadyPlaying_KeepsTheTitleSilentFromTheStart()
        {
            Services.Unregister<IOtherAudio>();
            Services.Register<IOtherAudio>(new FixedOtherAudio(true));
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            ListenToSounds();
            Assert.AreEqual(0f, Sounds.BackdropScale);
            yield return Wait(Slack);
            Assert.AreEqual(0f, SongVolume(), "켜자마자 다른 앱의 음악을 덮었다");
        }

        [UnityTest]
        public IEnumerator Suspended_HoldsTheSong_AndDoesNotTakeItForEnded()
        {
            yield return Open(ClearDay, Breakfast, FarmRegionId, _field);
            yield return Wait(Music.RegionBedSeconds);
            AudioClip song = Sounds.CurrentMusic;
            Sounds.Suspend();

            // 섞던 토막 하나 (약 20 ms) 는 마저 나간다
            yield return Settle();
            int at = SourceOf(song).timeSamples;
            yield return Wait(Music.AloneSeconds);
            Assert.AreEqual(at, SourceOf(song).timeSamples, "뒤로 갔는데 곡이 흐른다");
            Sounds.Unsuspend();
            yield return Settle();
            AssertSong(song.name, Music.SongVolume, "돌아온 뒤");
            AssertBed(SpringBed, Music.AmbienceVolume, "돌아온 뒤");
            Assert.Greater(SourceOf(song).timeSamples, at);
        }

        [UnityTest]
        public IEnumerator SoundDeviceReset_ContinuesTheSongAndTheBed()
        {
            yield return Open(ClearDay, Breakfast, FarmRegionId, _field);
            yield return Wait(Music.RegionBedSeconds);
            AudioClip song = Sounds.CurrentMusic;
            int at = SourceOf(song).timeSamples;
            AudioSettings.Reset(AudioSettings.GetConfiguration());
            yield return Wait(Slack);
            AssertSong(song.name, Music.SongVolume, "이어폰을 바꾼 뒤");
            Assert.GreaterOrEqual(SourceOf(song).timeSamples, at, "곡이 처음으로 돌아갔다");
            Assert.IsTrue(SourceOf(Sounds.GetAmbient(MusicDirector.BedSlot)).isPlaying, "환경음이 멈췄다");
        }

        [UnityTest]
        public IEnumerator VolumePicked_WhileNoSongPlays_LetsTheSongBeHeardForAWhile()
        {
            yield return Open(ClearDay, Noon, FarmRegionId, _field);
            yield return Wait(0f);
            Assert.IsNull(Sounds.CurrentMusic, "전제: 한낮에는 곡이 쉰다");

            // 0 으로 내린 것에는 들려줄 것이 없다
            Services.Get<EventBus>().Publish(new VolumeChanged(VolumeKind.Music, 0f));
            yield return Settle();
            Assert.IsNull(Sounds.CurrentMusic);

            Services.Get<DeviceSettings>().SetMusicVolume(0.6f);
            Services.Get<EventBus>().Publish(new VolumeChanged(VolumeKind.Music, 0.6f));
            yield return Wait(Music.PreviewInSeconds);
            StringAssert.StartsWith(DaySongPrefix, Sounds.CurrentMusic.name);
            Assert.AreEqual(Music.SongVolume * 0.36f, SongVolume(), Tolerance, "고른 크기로 들린다");

            // 다 들려주면 다시 쉰다. 저녁 곡의 차례는 그대로다
            yield return Wait(Music.PreviewSeconds + Music.LeaveSeconds);
            Assert.IsEmpty(PlayingMusic(), "들려준 곡이 끝나지 않는다");
            Cycle.SetTime(ClearDay, Evening);
            yield return Wait(Music.SongInSeconds);
            AssertSong(EveningSong, Music.SongVolume * 0.36f, "저녁");

            // 곡이 나고 있으면 그 곡이 들려준다
            Services.Get<EventBus>().Publish(new VolumeChanged(VolumeKind.Music, 0.6f));
            yield return Wait(Music.PreviewSeconds + Music.LeaveSeconds);
            AssertSong(EveningSong, Music.SongVolume * 0.36f, "고른 뒤의 저녁");
        }

        [UnityTest]
        public IEnumerator Following_TheDay_DoesNotAllocate()
        {
            yield return Open(ClearDay, Breakfast, FarmRegionId, _shore);
            yield return Wait(Music.RegionBedSeconds);

            // 게임의 다른 주인들이 같은 사건에 하는 일이 섞이지 않게, 듣는 이가 이것뿐인 버스에 붙은 사본을 잰다
            var original = Object.FindAnyObjectByType<MusicDirector>();
            var shared = Services.Get<EventBus>();
            var bus = new EventBus();
            Services.Unregister<EventBus>();
            Services.Register(bus);
            var director = Object.Instantiate(original.gameObject).GetComponent<MusicDirector>();
            Services.Unregister<EventBus>();
            Services.Register(shared);
            original.gameObject.SetActive(false);
            double now = Time.realtimeSinceStartupAsDouble;
            const float frame = 1f / 60f;
            void Step<TEvent>(TEvent message) where TEvent : struct
            {
                bus.Publish(message);
                now += Music.HeardSeconds;
                director.Follow(now, frame);
            }

            var steps = new TestDelegate[]
            {
                () => Step(new RegionEntered(FarmRegionId, false)),
                () => Step(new ClockChanged(ClearDay, Noon)),
                () => Step(new VolumeChanged(VolumeKind.Music, 0.6f)),
                () => Step(new ClockChanged(ClearDay, Evening)),
                () => Step(new RegionEntered(HomeRegionId, true)),
                () => Step(new RegionEntered(FarmRegionId, false)),
                () => Step(new ClockChanged(ClearDay, Night)),
                () => Step(new SleepStarted(false)),

                // 계절의 첫날은 방금 들은 곡이 있어도 튼다: 둘째 바퀴도 곡을 시작하는 길을 지난다
                () => Step(new DayShown(DayShownKind.Slept, SeededDay, Breakfast)),
            };

            // 첫 바퀴는 몸풀기다. 사이마다 기다린다: 다 읽지 못한 소리를 내리면 엔진이 로그를 남기며 할당한다
            foreach (TestDelegate step in steps)
            {
                step();
                yield return Settle();
            }

            Assert.AreEqual(SpringBed, BedName(), "사본이 사건을 따르지 않는다");
            for (int i = 0; i < steps.Length; i++)
            {
                Assert.That(steps[i], Is.Not.AllocatingGCMemory(), i + " 번째 걸음");
                yield return Settle();
            }
        }

        private IEnumerator LeaveAndReturn()
        {
            Cycle.Advance(0f);
            Now += PlayModeTestHelpers.AwayDaySeconds;
            Cycle.Advance(0f);
            yield return null;
        }

        // 아침 징글과 그 뒤의 곡이 올 만큼 창을 띄워 둔다
        private IEnumerator AssertQuietUnderTheWindow()
        {
            yield return Wait(Music.SleepSeconds);
            AssertSilent("그동안 창이 떠 있는데");
            yield return Wait(MorningSeconds);
            AssertSilent("그동안 창을 오래 두었는데");
            Assert.IsFalse(PlayedClips.Contains(MorningJingle), "창이 닫히기 전에 아침 징글이 났다");
        }

        private IEnumerator AssertOneMorning(bool hasSong)
        {
            yield return PlayModeTestHelpers.WaitUntil(() => PlayedClips.Contains(MorningJingle), "아침 징글이 남");
            Assert.IsNull(Sounds.CurrentMusic, "징글과 곡이 겹친다");
            Assert.AreEqual(HomeBed, BedName(), "아침이 보이면 환경음이 먼저다");
            yield return Wait(MorningSeconds);
            Assert.AreEqual(1, PlayedClips.Count(clip => clip == MorningJingle), "아침 징글이 한 번이 아니다");
            Assert.AreEqual(hasSong ? 1 : 0, PlayingMusic().Count(), "아침 뒤의 곡의 수");
            if (hasSong)
            {
                StringAssert.StartsWith(DaySongPrefix, Sounds.CurrentMusic.name);
            }
        }

        private bool IsRestMorning(int day)
        {
            // 첫 계절이라 날짜가 곧 계절 안의 날이다
            return MusicPlan.IsRestMorning(day, day, Music);
        }

        private IEnumerator Open(int day, int minute, string regionId, Vector2Int cell)
        {
            yield return LoadWild(true, regionId, cell, day, minute, null);
            ListenToSounds();
        }

        // 넘어가는 길이만큼 기다린다. 뒤에서 읽는 파일이 늦게 시작하는 몫을 더한다
        private static IEnumerator Wait(float seconds)
        {
            yield return PlayModeTestHelpers.WaitForRealSeconds(seconds + Slack);
        }

        // 곡의 끝 바로 앞으로 옮겨 저절로 끝나게 한다
        private IEnumerator EndSong()
        {
            AudioSource source = SourceOf(Sounds.CurrentMusic);
            source.time = source.clip.length - 0.5f;
            yield return PlayModeTestHelpers.WaitUntil(() => !Sounds.IsMusicPlaying, "곡이 저절로 끝남");
        }

        private void AssertSong(string name, float volume, string when)
        {
            Assert.IsNotNull(Sounds.CurrentMusic, when + ": 곡이 없다");
            Assert.AreEqual(name, Sounds.CurrentMusic.name, when);
            Assert.IsTrue(Sounds.IsMusicPlaying, when + ": 곡이 멈춰 있다");
            Assert.AreEqual(volume, SongVolume(), Tolerance, when + ": 곡의 크기");
        }

        private void AssertBed(string name, float volume, string when)
        {
            Assert.AreEqual(name, BedName(), when);
            Assert.AreEqual(volume, Sounds.GetAmbientVolume(MusicDirector.BedSlot), Tolerance, when + ": 바탕의 크기");
        }

        private void AssertSilent(string when)
        {
            Assert.IsNull(Sounds.CurrentMusic, when + " 곡이 난다");
            Assert.IsEmpty(PlayingMusic(), when + " 곡이 남았다");
            AssertNoAmbience(when);
        }

        private void AssertNoAmbience(string when)
        {
            for (int slot = 0; slot < Sounds.AmbientSlots; slot++)
            {
                Assert.IsNull(Sounds.GetAmbient(slot), when + " 환경음이 난다: " + slot);
            }

            Assert.IsEmpty(Playing().Where(clip => clip.name.StartsWith("BGM_Amb_", StringComparison.Ordinal)), when + " 환경음이 남았다");
        }

        private string BedName()
        {
            AudioClip bed = Sounds.GetAmbient(MusicDirector.BedSlot);
            return bed != null ? bed.name : null;
        }

        private float SongVolume()
        {
            return SourceOf(Sounds.CurrentMusic).volume;
        }

        private IEnumerable<AudioClip> PlayingMusic()
        {
            return Playing().Where(clip =>
                clip.name.StartsWith("BGM_", StringComparison.Ordinal) && !clip.name.StartsWith("BGM_Amb_", StringComparison.Ordinal));
        }

        private IEnumerable<AudioClip> Playing()
        {
            return Sounds.GetComponents<AudioSource>().Where(source => source.isPlaying && source.clip != null).Select(source => source.clip);
        }

        private AudioClip ClipNamed(string name)
        {
            return Enumerable.Range(1, Music.AmbienceCount).Select(id => Music.GetAmbience((AmbienceId)id)).First(clip => clip.name == name);
        }

        private AudioSource SourceOf(AudioClip clip)
        {
            return Sounds.GetComponents<AudioSource>().FirstOrDefault(source => source.clip == clip);
        }
    }
}
