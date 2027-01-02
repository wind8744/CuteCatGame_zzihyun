using System;
using System.IO;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.Core;
using CatGames.Core.Calendar;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using CatGames.Haptics;
using CatGames.OtherAudio;

namespace CatGames.CatPool.Core
{
    /// <summary>이 게임이 쓰는 앱 수명 서비스를 등록한다. 씬마다 진입점 하나(GameBootstrap, TitleScreen, GameScreen)가 Awake 에서 부른다.</summary>
    public static class GameServices
    {
        /// <summary>데이터 루트(실제 앱에서는 Application.persistentDataPath) 아래의 게임 저장 폴더 이름.</summary>
        public const string SaveFolderName = "Save";

        /// <summary>데이터 루트 아래의 기기 설정 폴더 이름. 게임 저장과 다른 SaveSystem 이 읽고 쓴다 (ADR 0003).</summary>
        public const string SettingsFolderName = "Settings";

        /// <summary>데이터 루트 아래의 샷 기록 폴더 이름. 손의 오차를 재는 자료라 게임 저장과 섞지 않는다 (M1 S3).</summary>
        public const string ShotsFolderName = "Shots";

        /// <summary>아직 등록되지 않은 서비스만 실제 저장 폴더로 등록한다.</summary>
        public static void EnsureRegistered()
        {
            // 이 게임에서 Application.persistentDataPath 를 읽는 유일한 줄이다. SaveSystem 이 이미 있으면
            // (Boot 를 거쳤거나 테스트가 임시 폴더의 것을 먼저 올렸으면) 읽지도 않는다.
            EnsureRegistered(Services.IsRegistered<SaveSystem>() ? null : Application.persistentDataPath);
        }

        /// <summary>
        /// 아직 등록되지 않은 서비스만 등록한다: ISceneFlow, EventBus, SaveSystem, 저장 섹션 일곱 (NightBook, MatchBook, OneShotBook, LooksChoice, FirstTips, DuoBook, CaromBook), DayClock, SessionNotes, ISystemLanguageSource, DeviceSettings, PoolSettings, ShotLog, IHaptics, IOtherAudio.
        /// 저장은 dataRoot 아래의 세 폴더를 쓴다. SaveSystem 이 이미 있으면 dataRoot 는 비어도 되고, 그때 DeviceSettings 나 PoolSettings 가 없으면 그 설정은 파일이 없다.
        /// </summary>
        /// <param name="utcNow">저장과 오늘의 한 수가 보는 시계 (유닉스 초). null 이면 기기의 시계다.</param>
        public static void EnsureRegistered(string dataRoot, Func<long> utcNow = null)
        {
            if (!Services.IsRegistered<ISceneFlow>()) Services.Register<ISceneFlow>(new SceneFlow());
            if (!Services.IsRegistered<EventBus>()) Services.Register(new EventBus());
            if (!Services.IsRegistered<SaveSystem>())
            {
                if (string.IsNullOrEmpty(dataRoot)) throw new ArgumentException("데이터 루트 경로가 비어 있다", nameof(dataRoot));
                Services.Register(new SaveSystem(Path.Combine(dataRoot, SaveFolderName), utcNow));
            }

            // 저장 섹션의 주인(ISaveable)은 여기에 한 줄씩 더한다. 만들어지면서 SaveSystem 에 자신을 등록해 저장된 값을 되찾는다.
            var saves = Services.Get<SaveSystem>();
            if (!Services.IsRegistered<NightBook>()) Services.Register(new NightBook(saves));
            if (!Services.IsRegistered<MatchBook>()) Services.Register(new MatchBook(saves));
            if (!Services.IsRegistered<OneShotBook>()) Services.Register(new OneShotBook(saves));
            if (!Services.IsRegistered<LooksChoice>()) Services.Register(new LooksChoice(saves));
            if (!Services.IsRegistered<FirstTips>()) Services.Register(new FirstTips(saves));
            if (!Services.IsRegistered<DuoBook>()) Services.Register(new DuoBook(saves));
            if (!Services.IsRegistered<CaromBook>()) Services.Register(new CaromBook(saves));
            if (!Services.IsRegistered<DayClock>()) Services.Register(new DayClock(utcNow ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds())));
            if (!Services.IsRegistered<SessionNotes>()) Services.Register(new SessionNotes());
            if (!Services.IsRegistered<ISystemLanguageSource>()) Services.Register<ISystemLanguageSource>(new DeviceLanguageSource());

            // 공통 설정과 이 게임의 설정은 같은 store 의 두 섹션이다. 한 파일에 SaveSystem 을 둘 만들면 나중에 쓴 쪽이 앞의 것을 지운다.
            if (!Services.IsRegistered<DeviceSettings>())
            {
                SaveSystem store = string.IsNullOrEmpty(dataRoot) ? null : new SaveSystem(Path.Combine(dataRoot, SettingsFolderName), utcNow);
                Services.Register(store == null ? DeviceSettings.CreateVolatile() : new DeviceSettings(store));
                if (!Services.IsRegistered<PoolSettings>()) Services.Register(new PoolSettings(store));
            }

            // DeviceSettings 를 먼저 올려 둔 쪽 (시험) 의 store 는 알 수 없다
            if (!Services.IsRegistered<PoolSettings>()) Services.Register(new PoolSettings(null));

            // 데이터 루트를 모르면 기록하지 않는다
            if (!Services.IsRegistered<ShotLog>() && !string.IsNullOrEmpty(dataRoot))
            {
                Services.Register(new ShotLog(new SaveSystem(Path.Combine(dataRoot, ShotsFolderName), utcNow)));
            }

            if (!Services.IsRegistered<IHaptics>()) Services.Register(HapticsFactory.Create());
            if (!Services.IsRegistered<IOtherAudio>()) Services.Register(OtherAudioFactory.Create());
        }

        /// <summary>
        /// 언어의 초기화를 지금 끝낸다 (동기). 시작 언어 선택기가 DeviceSettings 와 ISystemLanguageSource 를 읽으므로 EnsureRegistered 다음에 부른다.
        /// </summary>
        public static void EnsureLanguage()
        {
            AsyncOperationHandle<LocalizationSettings> initialization = LocalizationSettings.InitializationOperation;
            if (!initialization.IsDone) initialization.WaitForCompletion();
        }
    }
}
