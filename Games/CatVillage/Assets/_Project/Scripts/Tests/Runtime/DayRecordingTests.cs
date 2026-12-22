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
using CatGames.CatVillage.Data;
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
    /// 스틱과 동작 버튼으로 걷고, 밭을 갈고 심고 물 주고 거두고, 낚시하고, 가게와 주민에게 들르고, 출하하고, 집에서 자고 번 것을 정산한다. 옆의 .tsv 에 난 소리와 곡·환경음의 바뀜, 반 초마다의 크기를 적는다.
    /// 11 분쯤 걸리므로 환경 변수 CATVILLAGE_DAY_WAV (적을 파일) 가 있을 때만 돈다.
    /// 하루에 나오지 않는 순간(여름 한낮, 비, 축제 전날 밤과 아침, 축제, 큰 소리의 연타, 넓은 밭의 물 주기와 거두기, 자리를 비운 사이)은 CATVILLAGE_TAKES_DIR (적을 폴더) 가 있을 때 1 분 안팎씩 따로 적는다 (S9).
    /// </summary>
    public sealed class DayRecordingTests : SoundTestBase
    {
        private const string RecordVariable = "CATVILLAGE_DAY_WAV";
        private const string TakesVariable = "CATVILLAGE_TAKES_DIR";
        private const int RecordTimeoutMilliseconds = 1500000;
        private const string HomeId = "Home";
        private const string FarmId = "Farm";
        private const string VillageId = "Village";
        private const string PortalNamePrefix = "Portal_To";
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string TitleContinue = "ContinueButton";
        private const string CatnipItemId = "Catnip";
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

        // 따로 적는 순간들
        private const int ClearSummerDay = PlayModeTestHelpers.FirstSummerDay + 1;
        private const int DayBeforeSpringEve = PlayModeTestHelpers.SpringFairEveDay - 1;
        private const int ClearSpringDay = 2;
        private const int Breakfast = 480;
        private const int RainyMorning = 560;
        private const int SummerNoon = 690;
        private const int Night = 1265;
        private const int Dusk = 1020;
        private const int Shipped = 3;
        private const int CrowdRounds = 5;
        private const int CrowdHands = 16;
        private const float QuietSeconds = 20f;
        private const float QuickSeconds = 0.6f;
        private const float CrowdGap = 0.25f;

        // 다 넓힌 밭 (10 × 4). 아래 두 줄은 마른 새싹, 위 두 줄은 다 자란 것이다
        private const int WideFarmLevel = 2;
        private const int WideLeft = 5;
        private const int WideRight = 14;
        private const int WideBottom = 9;
        private const int WideHarvestRow = 11;
        private const int WideTop = 12;
        private const int CatnipDays = 2;
        private const float BiteSeconds = 0.4f;
        private const float SongSeconds = 12f;

        // 하루의 밭: 맨 아랫줄은 갈 자리, 위의 두 줄은 다 자란 것이다
        private const int DayRipeRow = 11;
        private const int DayFieldRight = 10;

        private readonly Vector2Int _shipBinFront = new Vector2Int(24, 3);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _rowLeft = new Vector2Int(4, 10);
        private readonly Vector2Int _rowEnd = new Vector2Int(9, 10);
        private readonly Vector2Int _pondSide = new Vector2Int(17, 12);
        private readonly Vector2Int _seedStallFront = new Vector2Int(5, 12);
        private readonly Vector2Int _mochiFront = new Vector2Int(13, 16);
        // 큰 징글 셋이 반 초마다, 그 끝에 중간 소리 둘. 나머지 박에는 밭일이 이어진다
        private readonly SoundId[] _crowd =
        {
            SoundId.JingleBig, SoundId.FarmTill, SoundId.JingleFriend, SoundId.FarmTill, SoundId.JingleFestival, SoundId.DoorClose,
            SoundId.CraftDone, SoundId.FarmHarvest, SoundId.GiftLoved,
        };

        private readonly List<string> _lines = new List<string>();
        private readonly string[] _backdrop = new string[4];

        private EngineRecorder _recorder;
        private float _nextLevel;

        /// <summary>따로 적는 순간.</summary>
        public enum Take
        {
            SummerNoon,
            Rain,
            FestivalEve,
            Festival,
            Crowd,
            WideField,
            Away,
        }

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
                "inventory", PlayModeTestHelpers.InventoryJson(
                    0, PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, Seeds), PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1)),
                "economy", PlayModeTestHelpers.EconomyJson(Coins),
                "farm", PlayModeTestHelpers.FarmJson(0, Plots(DayRipeRow, WideTop, DayFieldRight, CatnipDays)));
            RestartSaveSystem();

            // 녹음하는 기계에서 나는 음악에 비켜 주지 않는다
            Services.Unregister<IOtherAudio>();
            Services.Register<IOtherAudio>(new FixedOtherAudio(false));
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            yield return Record(path, LiveDay());
        }

        [UnityTest]
        [Timeout(RecordTimeoutMilliseconds)]
        public IEnumerator Record_Take_WritesWhatTheEngineMixed([Values] Take take)
        {
            string folder = Environment.GetEnvironmentVariable(TakesVariable);
            if (string.IsNullOrEmpty(folder))
            {
                Assert.Ignore("환경 변수 " + TakesVariable + " 이 없다");
            }

            string path = Path.Combine(folder, take + ".wav");
            string seeds = PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, Seeds));
            switch (take)
            {
                case Take.SummerNoon:
                    yield return LoadWild(false, FarmId, _rowLeft, ClearSummerDay, SummerNoon, seeds);
                    AssertWeather(ClearSummerDay, Weather.Clear);
                    yield return Record(path, LiveInTheField());
                    break;
                case Take.Rain:
                    yield return LoadWild(false, FarmId, _rowLeft, PlayModeTestHelpers.FirstRainyDay, RainyMorning, seeds);
                    AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
                    yield return Record(path, LiveInTheField());
                    break;
                case Take.FestivalEve:
                    yield return LoadWild(
                        false, HomeId, _bedSide, DayBeforeSpringEve, Night, seeds,
                        "economy", PlayModeTestHelpers.EconomyJson(Coins, PlayModeTestHelpers.SlotJson(CatnipItemId, Shipped)));
                    yield return Record(path, LiveFestivalEve());
                    break;
                case Take.Festival:
                    yield return LoadFestivalAtBooth(
                        false, PlayModeTestHelpers.SpringFairDay, PlayModeTestHelpers.FairOpenMinute,
                        PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(CatnipItemId, Shipped)), null);
                    yield return Record(path, LiveFestival());
                    break;
                case Take.Crowd:
                    yield return LoadWild(false, FarmId, _rowLeft, ClearSpringDay, Breakfast, seeds);
                    yield return Record(path, LiveCrowd());
                    break;
                case Take.WideField:
                    var plots = new List<string>(Plots(WideBottom, WideHarvestRow - 1, WideRight, 0));
                    plots.AddRange(Plots(WideHarvestRow, WideTop, WideRight, CatnipDays));
                    yield return LoadWild(
                        false, FarmId, new Vector2Int(WideLeft - 1, WideBottom), ClearSpringDay, Breakfast, null,
                        "farm", PlayModeTestHelpers.FarmLevelJson(WideFarmLevel, 0, plots.ToArray()));
                    yield return Record(path, LiveWideField());
                    break;
                case Take.Away:
                    yield return LoadWild(
                        false, FarmId, _rowLeft, ClearSpringDay, Dusk, seeds,
                        "economy", PlayModeTestHelpers.EconomyJson(Coins, PlayModeTestHelpers.SlotJson(CatnipItemId, Shipped)));
                    yield return Record(path, LiveAway());
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(take), take, "녹음할 줄 모르는 순간이다");
            }
        }

        private IEnumerator Record(string path, IEnumerator live)
        {
            _lines.Clear();
            Array.Clear(_backdrop, 0, _backdrop.Length);
            _nextLevel = 0f;
            ListenToSounds();
            try
            {
                using (_recorder = new EngineRecorder(path))
                {
                    Sounds.Played += OnSoundPlayed;
                    yield return Recorded(live);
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

            Mark("밭을 갈고 심기");
            yield return Until(440);
            yield return WalkAndFace(_rowLeft, Vector2Int.right);
            HoldAct();
            yield return Walk(_rowEnd);
            yield return Rest(PauseSeconds);
            ReleaseAct();

            // 누른 순간 한 일로 잠긴다 (RepeatLock): 갈던 손을 떼고 다시 눌러야 물이다
            Mark("물 주기");
            yield return WalkAndFace(_rowLeft, Vector2Int.right);
            yield return WorkRow(_rowEnd, ActionKind.Water);
            yield return Rest(PauseSeconds);
            Mark("거두기");
            yield return WalkAndFace(new Vector2Int(_rowLeft.x, DayRipeRow), Vector2Int.right);
            yield return WorkRows(_rowLeft.x, DayFieldRight, DayRipeRow, ActionKind.Harvest);
            yield return Rest(PauseSeconds);
            Mark("밭을 거닐기");
            yield return Wander(_rowLeft, _rowEnd, 520);

            Mark("연못에서 낚시");
            yield return Fish();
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

            Mark("출하");
            yield return Walk(_shipBinFront);
            RequestShip();
            yield return Rest(PauseSeconds);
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

        // 가만히 서서 환경음을 듣고, 밭일을 하고, 집에 들어간다
        private IEnumerator LiveInTheField()
        {
            Mark("가만히 서 있기");
            yield return Rest(QuietSeconds);
            Mark("밭일");
            yield return WalkAndFace(_rowLeft, Vector2Int.right);
            HoldAct();
            yield return Walk(_rowEnd);
            yield return Rest(PauseSeconds);
            ReleaseAct();
            Mark("걷기");
            yield return Walk(_rowLeft);
            yield return Walk(_rowEnd);
            yield return Rest(PauseSeconds);
            Mark("집으로");
            yield return WalkThrough(HomeId);
            yield return Rest(WindowSeconds);
        }

        // 정산을 바로 닫고 축제 전날의 아침을 맞는다
        private IEnumerator LiveFestivalEve()
        {
            Mark("잠");
            yield return Rest(PauseSeconds);
            yield return SleepInBedToSummary();
            Mark("하루 정리");
            yield return Rest(QuickSeconds);
            yield return DismissSummary();
            Mark("축제 전날 아침");
            yield return Rest(QuietSeconds);
        }

        private IEnumerator LiveFestival()
        {
            Mark("축제");
            yield return Rest(QuietSeconds);
            yield return OpenFestival();
            yield return Rest(PauseSeconds);
            Mark("1등");
            Board.Request(SoundId.JingleFestival);
            yield return Rest(WindowSeconds);
            Mark("다른 등수");
            Board.Request(SoundId.JingleFestivalThanks);
            yield return Rest(WindowSeconds);
            yield return CloseFestival();
            yield return Rest(PauseSeconds);
        }

        // 놀아서 날 수 있는 것보다 조금 더 시끄러운 때: 곡 위에 큰 징글 셋이 겹치고 손일이 쉬지 않는다
        private IEnumerator LiveCrowd()
        {
            Mark("곡만");
            yield return Rest(QuietSeconds);
            for (int round = 0; round < CrowdRounds; round++)
            {
                Mark("큰 소리의 겹침");
                for (int i = 0; i < CrowdHands; i++)
                {
                    Board.Request(i < _crowd.Length ? _crowd[i] : SoundId.FarmTill);
                    yield return Rest(CrowdGap);
                }
            }

            yield return Rest(WindowSeconds);
        }

        // 넓은 밭에 누른 채 물을 주고, 거두고, 이어 중간 보상: 셋의 크기를 한 자리에서 견준다
        private IEnumerator LiveWideField()
        {
            Mark("곡만");
            yield return Rest(SongSeconds);
            Mark("물 주기");
            yield return WalkAndFace(new Vector2Int(WideLeft - 1, WideBottom), Vector2Int.right);
            yield return WorkRows(WideLeft - 1, WideRight, WideBottom, ActionKind.Water);
            yield return Rest(PauseSeconds);
            Mark("거두기");
            yield return WalkAndFace(new Vector2Int(WideLeft - 1, WideHarvestRow), Vector2Int.right);
            yield return WorkRows(WideLeft - 1, WideRight, WideHarvestRow, ActionKind.Harvest);
            yield return Rest(PauseSeconds);
            Mark("중간 보상");
            Board.Request(SoundId.CookDone);
            yield return Rest(PauseSeconds);
            Board.Request(SoundId.QuestDeliver);
            yield return Rest(WindowSeconds);
        }

        // 노을에 출하해 두고 앱을 내렸다가 하루 뒤에 돌아온다
        private IEnumerator LiveAway()
        {
            Mark("노을");
            yield return Rest(SongSeconds);
            Mark("앱을 내렸다 돌아옴");
            Now += PlayModeTestHelpers.AwayDaySeconds;
            yield return WaitForAwaySummary();
            Mark("그동안 창");
            yield return Rest(WindowSeconds + PauseSeconds);
            yield return DismissSummary();
            Mark("돌아온 아침");
            yield return Rest(QuietSeconds);
        }

        // 줄 하나를 누른 채 지난다
        private IEnumerator WorkRow(Vector2Int end, ActionKind kind)
        {
            Assert.AreEqual(kind, Player.Offer.Kind, "전제: 앞 칸에 그 일이 있다");
            HoldAct();
            yield return Walk(end);
            yield return Rest(BiteSeconds);
            ReleaseAct();
            yield return null;
        }

        // 아랫줄을 왼쪽에서 오른쪽으로, 윗줄을 되돌아오며 떼지 않고 지난다
        private IEnumerator WorkRows(int left, int right, int row, ActionKind kind)
        {
            Assert.AreEqual(kind, Player.Offer.Kind, "전제: 앞 칸에 그 일이 있다");
            HoldAct();
            yield return Walk(new Vector2Int(right, row));
            yield return Walk(new Vector2Int(right, row + 1));
            yield return Walk(new Vector2Int(left, row + 1));
            ReleaseAct();
            yield return null;
        }

        private IEnumerator Fish()
        {
            yield return WalkAndFace(_pondSide, Vector2Int.right);
            SelectRod();
            Assert.IsTrue(Act(), "낚싯줄을 드리우지 못했다");
            yield return Rest(PauseSeconds);
            StartBite();
            yield return Rest(BiteSeconds);
            Assert.IsTrue(Act(), "입질을 놓쳤다");
            yield return Rest(PauseSeconds);
        }

        private static string[] Plots(int bottom, int top, int right, int growthDays)
        {
            var plots = new List<string>();
            for (int y = bottom; y <= top; y++)
            {
                for (int x = WideLeft; x <= right; x++)
                {
                    plots.Add(PlayModeTestHelpers.PlotJson(FarmId, x, y, CatnipItemId, growthDays, 0));
                }
            }

            return plots.ToArray();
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
