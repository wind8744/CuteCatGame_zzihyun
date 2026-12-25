using System;
using System.IO;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Progress;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using CatGames.Haptics;
using CatGames.Sharing;

namespace CatGames.CatMakja.Core
{
    /// <summary>이 게임이 쓰는 앱 수명 서비스를 등록한다. 씬마다 진입점 하나(GameBootstrap, TitleScreen, GameSession)가 Awake 에서 부른다.</summary>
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
        /// 아직 등록되지 않은 서비스만 등록한다: ISceneFlow, EventBus, SaveSystem 과 섹션의 주인들(PlayerProfile, CampaignProgress, ItemLoadout, CourseRecords, StickerBook, DailyDiary), GameFlow, MapShelf, CommentaryBags, ITodaySource, ISystemLanguageSource, DeviceSettings, CommentarySettings, IHaptics.
        /// 저장은 dataRoot 아래의 두 폴더를 쓴다. SaveSystem 이 이미 있으면 dataRoot 는 비어도 되고, 그때 DeviceSettings 가 없으면 두 설정 모두 파일이 없다.
        /// </summary>
        public static void EnsureRegistered(string dataRoot)
        {
            if (!Services.IsRegistered<ISceneFlow>())
            {
                Services.Register<ISceneFlow>(new SceneFlow());
            }

            if (!Services.IsRegistered<EventBus>())
            {
                Services.Register(new EventBus());
            }

            if (!Services.IsRegistered<SaveSystem>())
            {
                if (string.IsNullOrEmpty(dataRoot))
                {
                    throw new ArgumentException("데이터 루트 경로가 비어 있다", nameof(dataRoot));
                }

                Services.Register(new SaveSystem(Path.Combine(dataRoot, SaveFolderName)));
            }

            // 섹션의 주인은 만들어지면서 저장된 값을 되찾는다. 앞의 셋은 값이 바뀔 때마다 스스로 저장하고, 뒤의 셋은 MatchLedger 가 경기마다 한 번에 저장한다.
            // 새 섹션은 여기에 한 줄씩 더한다. 주인이 없는 섹션도 SaveSystem 이 읽은 그대로 다시 쓴다.
            var saves = Services.Get<SaveSystem>();
            if (!Services.IsRegistered<PlayerProfile>()) Services.Register(new PlayerProfile(saves));
            if (!Services.IsRegistered<CampaignProgress>()) Services.Register(new CampaignProgress(saves));
            if (!Services.IsRegistered<ItemLoadout>()) Services.Register(new ItemLoadout(saves));
            if (!Services.IsRegistered<CourseRecords>()) Services.Register(new CourseRecords(saves));
            if (!Services.IsRegistered<StickerBook>()) Services.Register(new StickerBook(saves));
            if (!Services.IsRegistered<DailyDiary>()) Services.Register(new DailyDiary(saves));
            if (!Services.IsRegistered<ITodaySource>()) Services.Register<ITodaySource>(new DeviceCalendar());
            if (!Services.IsRegistered<IClipboard>()) Services.Register<IClipboard>(new DeviceClipboard());
            if (!Services.IsRegistered<IShareSheet>()) Services.Register(ShareSheetFactory.Create());
            if (!Services.IsRegistered<GameFlow>()) Services.Register(new GameFlow());
            if (!Services.IsRegistered<MapShelf>()) Services.Register(new MapShelf());
            if (!Services.IsRegistered<CommentaryBags>()) Services.Register(new CommentaryBags(Environment.TickCount));

            // 앱을 켜 둔 동안만 사는 것: 경기의 씨앗 흐름과 개발 빌드의 견줄 값. 저장하지 않는다.
            if (!Services.IsRegistered<MatchSeeds>()) Services.Register(new MatchSeeds(unchecked((uint)Environment.TickCount)));
            if (!Services.IsRegistered<DevOptions>()) Services.Register(new DevOptions());

            if (!Services.IsRegistered<ISystemLanguageSource>())
            {
                Services.Register<ISystemLanguageSource>(new DeviceLanguageSource());
            }

            // 기기 설정의 파일 하나를 두 주인이 나눠 쓴다. SaveSystem 을 둘 만들면 나중에 쓴 쪽이 앞의 것을 지운다.
            if (!Services.IsRegistered<DeviceSettings>())
            {
                SaveSystem store = string.IsNullOrEmpty(dataRoot) ? null : new SaveSystem(Path.Combine(dataRoot, SettingsFolderName));
                Services.Register(store == null ? DeviceSettings.CreateVolatile() : new DeviceSettings(store));
                if (!Services.IsRegistered<CommentarySettings>()) Services.Register(new CommentarySettings(store));
            }

            if (!Services.IsRegistered<CommentarySettings>()) Services.Register(new CommentarySettings(null));

            if (!Services.IsRegistered<IHaptics>())
            {
                Services.Register(HapticsFactory.Create());
            }
        }

        /// <summary>
        /// 언어의 초기화를 지금 끝낸다 (동기). 시작 언어 선택기가 DeviceSettings 와 ISystemLanguageSource 를 읽으므로 EnsureRegistered 다음에 부른다.
        /// </summary>
        public static void EnsureLanguage()
        {
            AsyncOperationHandle<LocalizationSettings> initialization = LocalizationSettings.InitializationOperation;
            if (!initialization.IsDone)
            {
                initialization.WaitForCompletion();
            }
        }
    }
}
