using System;
using System.IO;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using CatGames.Haptics;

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
        /// 아직 등록되지 않은 서비스만 등록한다: ISceneFlow, EventBus, SaveSystem, ISystemLanguageSource, DeviceSettings, IHaptics.
        /// 저장은 dataRoot 아래의 두 폴더를 쓴다. SaveSystem 이 이미 있으면 dataRoot 는 비어도 되고, 그때 DeviceSettings 가 없으면 파일 없는 설정이다.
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

            // 게임 저장의 자리. 섹션의 주인(ISaveable)은 S5 에서 온다. 그때까지 아무도 Save 를 부르지 않아 파일이 생기지 않는다.
            if (!Services.IsRegistered<SaveSystem>())
            {
                if (string.IsNullOrEmpty(dataRoot))
                {
                    throw new ArgumentException("데이터 루트 경로가 비어 있다", nameof(dataRoot));
                }

                Services.Register(new SaveSystem(Path.Combine(dataRoot, SaveFolderName)));
            }

            if (!Services.IsRegistered<ISystemLanguageSource>())
            {
                Services.Register<ISystemLanguageSource>(new DeviceLanguageSource());
            }

            if (!Services.IsRegistered<DeviceSettings>())
            {
                Services.Register(string.IsNullOrEmpty(dataRoot)
                    ? DeviceSettings.CreateVolatile()
                    : new DeviceSettings(new SaveSystem(Path.Combine(dataRoot, SettingsFolderName))));
            }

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
