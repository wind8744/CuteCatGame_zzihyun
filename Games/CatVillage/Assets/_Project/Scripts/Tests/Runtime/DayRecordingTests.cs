using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatVillage.Audio;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.TestSupport;
using CatGames.OtherAudio;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 봄 맑은 날 하루를 타이틀부터 다음 날 아침까지 실제 시간으로 살며 게임이 섞은 소리를 그대로 녹음한다 (M10e S6. AudioRenderer: 장치로는 나가지 않는다).
    /// 스틱과 동작 버튼으로 걷고, 밭을 갈고, 가게와 주민에게 들르고, 연못가에 서고, 집에서 잔다. 옆의 .tsv 에 난 소리와 곡·환경음의 바뀜, 반 초마다의 크기를 적는다.
    /// 11 분쯤 걸리므로 환경 변수 CATVILLAGE_DAY_WAV (적을 파일) 가 있을 때만 돈다.
    /// </summary>
    public sealed class DayRecordingTests : SoundTestBase
    {
        private const string RecordVariable = "CATVILLAGE_DAY_WAV";
        private const int RecordTimeoutMilliseconds = 1500000;
        private const string HomeId = "Home";
        private const string FarmId = "Farm";
        private const string VillageId = "Village";
        private const string PortalNamePrefix = "Portal_To";
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string TitleContinue = "ContinueButton";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const int CatnipSeedsRow = 0;
        private const int StartDay = 3;
        private const int DayStart = 360;
        private const int Coins = 100;
        private const int Seeds = 5;
        private const float TitleSeconds = 14f;
        private const float LevelSeconds = 0.5f;
        private const float WindowSeconds = 4f;
        private const float PauseSeconds = 2.5f;

        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _rowLeft = new Vector2Int(4, 10);
        private readonly Vector2Int _rowEnd = new Vector2Int(9, 10);
        private readonly Vector2Int _pondSide = new Vector2Int(17, 12);
        private readonly Vector2Int _seedStallFront = new Vector2Int(5, 12);
        private readonly Vector2Int _mochiFront = new Vector2Int(13, 16);
        private readonly List<string> _lines = new List<string>();
        private readonly string[] _backdrop = new string[4];

        private EngineRecorder _recorder;
        private float _nextLevel;

        [UnityTest]
        [Timeout(RecordTimeoutMilliseconds)]
        public IEnumerator Record_SpringDay_WritesWhatTheEngineMixed()
        {
            string path = Environment.GetEnvironmentVariable(RecordVariable);
            if (string.IsNullOrEmpty(path))
            {
                Assert.Ignore("환경 변수 " + RecordVariable + " 이 없다");
            }

            PlayModeTestHelpers.WriteSave(
                SaveDirectory,
                Now,
                "clock", PlayModeTestHelpers.ClockJson(StartDay, DayStart),
                "world", PlayModeTestHelpers.WorldJson(HomeId, _bedSide.x, _bedSide.y),
                "inventory", PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, Seeds)),
                "economy", PlayModeTestHelpers.EconomyJson(Coins));
            RestartSaveSystem();

            // 녹음하는 기계에서 나는 음악에 비켜 주지 않는다
            Services.Unregister<IOtherAudio>();
            Services.Register<IOtherAudio>(new FixedOtherAudio(false));
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            ListenToSounds();
            try
            {
                using (_recorder = new EngineRecorder(path))
                {
                    Sounds.Played += OnSoundPlayed;
                    yield return Recorded(LiveDay());
                }
            }
            finally
            {
                // 도중에 실패해도 어디까지 갔는지 남긴다
                File.WriteAllLines(path + ".tsv", _lines);
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (Sounds != null)
            {
                Sounds.Played -= OnSoundPlayed;
            }

            StopListening();
            Services.Unregister<IOtherAudio>();
        }

        private IEnumerator LiveDay()
        {
            Mark("타이틀");
            yield return Rest(TitleSeconds);
            Mark("이어하기를 누름");
            GameObject canvas = GameObject.Find(TitleCanvasName);
            Assert.IsNotNull(canvas, "타이틀 씬에 캔버스가 없다: " + TitleCanvasName);
            PlayModeTestHelpers.Click(canvas.transform, TitleContinue);
            yield return PlayModeTestHelpers.WaitUntil(() => SceneManager.GetActiveScene().name == SceneNames.Game, "게임 씬이 뜸");
            yield return null;
            yield return BindGame();
            Mark("집에서 아침");
            yield return Until(400);
            yield return WalkThrough(FarmId);

            Mark("밭을 갈고 심고 물 주기");
            yield return Until(440);
            yield return WalkAndFace(_rowLeft, Vector2Int.right);
            HoldAct();
            yield return Walk(_rowEnd);
            yield return Rest(PauseSeconds);
            yield return Walk(_rowLeft);
            yield return Rest(PauseSeconds);
            yield return Walk(_rowEnd);
            ReleaseAct();
            yield return Wander(_rowLeft, _rowEnd, 520);

            Mark("연못가에 서기");
            yield return Walk(_pondSide);
            yield return Until(590);

            Mark("마을로 걸어가기");
            yield return WalkThrough(VillageId);
            yield return Wander(_seedStallFront, _mochiFront, 640);
            Mark("씨앗 가게");
            yield return Walk(_seedStallFront);
            yield return OpenShop();
            yield return Rest(WindowSeconds);
            ClickBuy(CatnipSeedsRow);
            yield return Rest(1f);
            ClickBuy(CatnipSeedsRow);
            yield return Rest(WindowSeconds);
            yield return CloseShop();
            Mark("Mochi 와 말하기");
            yield return Walk(_mochiFront);
            RequestTalk(MochiId);
            yield return PlayModeTestHelpers.WaitUntil(() => DialoguePanel.IsOpen, "대사 창이 뜸");
            yield return Rest(WindowSeconds);
            yield return CloseDialogue();
            Mark("마을을 거닐기");
            yield return Wander(_mochiFront, _seedStallFront, 800);

            Mark("한낮의 농장");
            yield return WalkThrough(FarmId);
            yield return Wander(_rowEnd, _pondSide, 900);
            yield return Walk(_rowLeft);
            yield return Until(990);

            Mark("노을의 마을");
            yield return WalkThrough(VillageId);
            yield return Wander(_seedStallFront, _mochiFront, 1090);
            Mark("집에 잠깐 들르기");
            yield return WalkThrough(FarmId);
            yield return WalkThrough(HomeId);
            yield return Until(1170);
            Mark("밤의 농장");
            yield return WalkThrough(FarmId);
            yield return Wander(_rowLeft, _rowEnd, 1240);
            yield return Walk(_pondSide);
            yield return Until(1330);

            Mark("집에서 잠");
            yield return WalkThrough(HomeId);
            yield return Walk(_bedSide);
            yield return Rest(PauseSeconds);
            yield return SleepInBedToSummary();
            Mark("하루 정리");
            yield return Rest(WindowSeconds);
            yield return DismissSummary();
            Mark("다음 날 아침");
            yield return Until(410);
            yield return WalkThrough(FarmId);
            yield return Wander(_rowLeft, _rowEnd, 470);
            Mark("끝");
        }

        // 그 시각까지 두 칸 사이를 걷고 쉬기를 되풀이한다
        private IEnumerator Wander(Vector2Int from, Vector2Int to, int minute)
        {
            while (Cycle.MinuteOfDay < minute)
            {
                yield return Walk(from);
                yield return Rest(PauseSeconds);
                yield return Walk(to);
                yield return Rest(PauseSeconds);
            }
        }

        private IEnumerator Until(int minute)
        {
            while (Cycle.MinuteOfDay < minute)
            {
                yield return null;
            }
        }

        private static IEnumerator Rest(float seconds)
        {
            yield return PlayModeTestHelpers.WaitForRealSeconds(seconds);
        }

        private IEnumerator WalkAndFace(Vector2Int cell, Vector2Int facing)
        {
            yield return Walk(cell);
            HoldStick(facing);
            yield return null;
            yield return null;
            ReleaseStick();
            yield return null;
            yield return null;
        }

        // 이미 서 있는 칸이면 걷지 않는다 (WalkToCell 은 길이 있어야 한다)
        private IEnumerator Walk(Vector2Int cell)
        {
            if (PlayerCell != cell)
            {
                yield return WalkToCell(cell);
            }
        }

        // 마을과 집은 농장에 붙어 있다
        private IEnumerator WalkThrough(string regionId)
        {
            GameObject portal = GameObject.Find(PortalNamePrefix + regionId);
            Assert.IsNotNull(portal, World.CurrentRegion.Id + " 에 " + regionId + " 로 가는 문이 없다");
            yield return Walk(World.CurrentRegion.WorldToCell(portal.transform.position));
            Assert.AreEqual(regionId, World.CurrentRegion.Id);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy && Player.enabled, "문을 지난 뒤 걸을 수 있음");
        }

        // 행동의 프레임마다 녹음기를 돌린다. 시험이 넘기는 것은 다음 프레임(null)과 다른 단계 둘뿐이다
        private IEnumerator Recorded(IEnumerator live)
        {
            var steps = new Stack<IEnumerator>();
            steps.Push(live);
            while (steps.Count > 0)
            {
                if (!steps.Peek().MoveNext())
                {
                    steps.Pop();
                    continue;
                }

                if (steps.Peek().Current is IEnumerator inner)
                {
                    steps.Push(inner);
                    continue;
                }

                Assert.IsNull(steps.Peek().Current, "녹음이 모르는 기다림이다");
                yield return _recorder.NextFrame();
                Watch();
            }
        }

        // 곡과 환경음 셋이 바뀌면 적고, 반 초마다 크기를 적는다
        private void Watch()
        {
            Note(0, "song", Sounds.CurrentMusic);
            Note(1, "bed", Sounds.GetAmbient(MusicDirector.BedSlot));
            Note(2, "place", Sounds.GetAmbient(MusicDirector.PlaceSlot));
            Note(3, "water", Sounds.GetAmbient(MusicDirector.WaterSlot));
            if (_recorder.Seconds < _nextLevel)
            {
                return;
            }

            _nextLevel = _recorder.Seconds + LevelSeconds;
            foreach (AudioSource source in Sounds.GetComponents<AudioSource>())
            {
                if (source.isPlaying && source.clip != null && source.clip.name.StartsWith("BGM_", StringComparison.Ordinal))
                {
                    Write("level", source.clip.name, source.volume);
                }
            }
        }

        private void Note(int index, string kind, AudioClip clip)
        {
            string name = clip != null ? clip.name : "-";
            if (name != _backdrop[index])
            {
                _backdrop[index] = name;
                Write(kind, name, 0f);
            }
        }

        private void Mark(string what)
        {
            Write("mark", what, 0f);
        }

        private void OnSoundPlayed(SoundCue cue, AudioClip clip, float volume, float pitch)
        {
            Write("play", clip.name, volume);
        }

        // 녹음의 초, 날, 시각, 지역, 종류, 이름, 크기
        private void Write(string kind, string name, float volume)
        {
            bool isInGame = Cycle != null && World != null && World.CurrentRegion != null;
            string clock = isInGame
                ? Cycle.Day.ToString(CultureInfo.InvariantCulture) + "\t" + Cycle.MinuteOfDay.ToString(CultureInfo.InvariantCulture) + "\t" + World.CurrentRegion.Id
                : "-\t-\t-";
            _lines.Add(string.Join(
                "\t",
                _recorder.Seconds.ToString("F2", CultureInfo.InvariantCulture), clock, kind, name, volume.ToString("F3", CultureInfo.InvariantCulture)));
        }
    }
}
