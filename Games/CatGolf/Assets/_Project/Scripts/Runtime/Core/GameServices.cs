using System;
using System.IO;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatGolf.Core
{
    /// <summary>이 게임이 쓰는 앱 수명 서비스를 등록한다. 씬마다 진입점 하나(GameBootstrap, TitleScreen, GameScreen)가 Awake 에서 부른다.</summary>
    public static class GameServices
    {
        /// <summary>데이터 루트(실제 앱에서는 Application.persistentDataPath) 아래의 게임 저장 폴더 이름.</summary>
        public const string SaveFolderName = "Save";

        /// <summary>데이터 루트 아래의 기기 설정 폴더 이름. 게임 저장과 다른 SaveSystem 이 읽고 쓴다 (ADR 0003).</summary>
        public const string SettingsFolderName = "Settings";

        /// <summary>아직 등록되지 않은 서비스만 실제 저장 폴더로 등록한다.</summary>
        public static void EnsureRegistered()
        {
            // 이 게임에서 Application.persistentDataPath 를 읽는 유일한 줄이다. SaveSystem 이 이미 있으면
            // (Boot 를 거쳤거나 테스트가 임시 폴더의 것을 먼저 올렸으면) 읽지도 않는다.
            EnsureRegistered(Services.IsRegistered<SaveSystem>() ? null : Application.persistentDataPath);
        }

        /// <summary>
        /// 아직 등록되지 않은 서비스만 등록한다: ISceneFlow, EventBus, SaveSystem 과 섹션의 주인들(CourseProgress, Rulebook, BallChoice, GhostBook, DailyDiary, SeenNews), DayClock, GameFlow, HoleShelf, HeroWardrobe, ISystemLanguageSource, DeviceSettings, GolfSettings, IHaptics.
        /// 저장은 dataRoot 아래의 두 폴더를 쓴다. SaveSystem 이 이미 있으면 dataRoot 는 비어도 되고, 그때 DeviceSettings 가 없으면 두 설정 모두 파일이 없다.
        /// </summary>
        /// <param name="utcNow">저장과 오늘의 홀이 함께 보는 시계 (유닉스 초). null 이면 기기의 시계다.</param>
        /// <param name="zone">오늘을 정하는 시간대. null 이면 기기의 것이다.</param>
        public static void EnsureRegistered(string dataRoot, Func<long> utcNow = null, Func<TimeZoneInfo> zone = null)
        {
            utcNow ??= () => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (!Services.IsRegistered<ISceneFlow>()) Services.Register<ISceneFlow>(new SceneFlow());
            if (!Services.IsRegistered<EventBus>()) Services.Register(new EventBus());
            if (!Services.IsRegistered<SaveSystem>())
            {
                if (string.IsNullOrEmpty(dataRoot)) throw new ArgumentException("데이터 루트 경로가 비어 있다", nameof(dataRoot));
                Services.Register(new SaveSystem(Path.Combine(dataRoot, SaveFolderName), utcNow));
            }

            // 섹션의 주인은 만들어지면서 저장된 값을 되찾는다. 새 섹션은 여기에 한 줄씩 더한다. 주인이 없는 섹션도 SaveSystem 이 읽은 그대로 다시 쓴다.
            var saves = Services.Get<SaveSystem>();
            if (!Services.IsRegistered<CourseProgress>()) Services.Register(new CourseProgress(saves));
            if (!Services.IsRegistered<Rulebook>()) Services.Register(new Rulebook(saves));
            if (!Services.IsRegistered<BallChoice>()) Services.Register(new BallChoice(saves, Services.Get<CourseProgress>()));
            if (!Services.IsRegistered<GhostBook>()) Services.Register(new GhostBook(saves));
            if (!Services.IsRegistered<DailyDiary>()) Services.Register(new DailyDiary(saves));
            if (!Services.IsRegistered<SeenNews>()) Services.Register(new SeenNews(saves, Services.Get<CourseProgress>()));
            if (!Services.IsRegistered<DayClock>()) Services.Register(new DayClock(utcNow, zone));
            if (!Services.IsRegistered<GameFlow>()) Services.Register(CreateFlow(saves));
            if (!Services.IsRegistered<HoleShelf>()) Services.Register(new HoleShelf());
            if (!Services.IsRegistered<HeroWardrobe>()) Services.Register(new HeroWardrobe());
            if (!Services.IsRegistered<ISystemLanguageSource>()) Services.Register<ISystemLanguageSource>(new DeviceLanguageSource());

            // 기기 설정의 파일 하나를 두 주인이 나눠 쓴다. SaveSystem 을 둘 만들면 나중에 쓴 쪽이 앞의 것을 지운다.
            if (!Services.IsRegistered<DeviceSettings>())
            {
                SaveSystem store = string.IsNullOrEmpty(dataRoot) ? null : new SaveSystem(Path.Combine(dataRoot, SettingsFolderName), utcNow);
                Services.Register(store == null ? DeviceSettings.CreateVolatile() : new DeviceSettings(store));
                if (!Services.IsRegistered<GolfSettings>()) Services.Register(new GolfSettings(store));
            }

            if (!Services.IsRegistered<GolfSettings>()) Services.Register(new GolfSettings(null));

            if (!Services.IsRegistered<IHaptics>()) Services.Register(HapticsFactory.Create());
        }

        /// <summary>
        /// 언어의 초기화를 지금 끝낸다 (동기). 시작 언어 선택기가 DeviceSettings 와 ISystemLanguageSource 를 읽으므로 EnsureRegistered 다음에 부른다.
        /// </summary>
        public static void EnsureLanguage()
        {
            AsyncOperationHandle<LocalizationSettings> initialization = LocalizationSettings.InitializationOperation;
            if (!initialization.IsDone) initialization.WaitForCompletion();
        }

        private static GameFlow CreateFlow(SaveSystem saves)
        {
            var course = Services.Get<CourseProgress>();
            var rules = Services.Get<Rulebook>();
            var ledger = new GolfLedger(saves, course, rules, Services.Get<GhostBook>(), Services.Get<DailyDiary>());
            return new GameFlow(course, rules, ledger, Services.Get<DayClock>());
        }
    }
}
