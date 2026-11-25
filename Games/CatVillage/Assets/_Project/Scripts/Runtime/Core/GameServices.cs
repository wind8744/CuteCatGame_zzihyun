using System;
using System.IO;
using UnityEngine;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;

namespace CatGames.CatVillage.Core
{
    /// <summary>이 게임이 쓰는 앱 수명 서비스를 등록한다.</summary>
    public static class GameServices
    {
        /// <summary>데이터 루트(실제 앱에서는 Application.persistentDataPath) 아래의 세이브 폴더 이름.</summary>
        public const string SaveFolderName = "Save";

        /// <summary>
        /// 아직 등록되지 않은 서비스만 등록한다: ISceneFlow, EventBus, WallClock, SaveSystem.
        /// 씬마다 진입점 하나(GameBootstrap, TitleScreen, GameSession)가 Awake 에서 부른다.
        /// </summary>
        public static void EnsureRegistered()
        {
            // 이 저장소에서 Application.persistentDataPath 를 읽는 유일한 줄이다. SaveSystem 이 이미 등록돼 있으면
            // (Boot 를 거쳤거나 테스트가 임시 폴더의 것을 먼저 올렸으면) 읽지도 않는다.
            EnsureRegistered(Services.IsRegistered<SaveSystem>() ? null : Application.persistentDataPath);
        }

        /// <summary>
        /// 아직 등록되지 않은 서비스만 등록한다 (ISceneFlow, EventBus, WallClock, SaveSystem). SaveSystem 이 없으면 dataRoot 아래 SaveFolderName 폴더의 것을 등록된 WallClock 의 시각으로 만든다.
        /// SaveSystem 이 이미 있으면 dataRoot 는 쓰이지 않는다. 테스트가 임시 폴더로 같은 등록 경로를 실행할 때 쓴다.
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

            // 세이브가 먼저 올라 있어도(테스트) 시계는 따로 확인한다. 그래서 아래 분기의 밖에 둔다.
            if (!Services.IsRegistered<WallClock>())
            {
                Services.Register(new WallClock());
            }

            if (!Services.IsRegistered<SaveSystem>())
            {
                if (string.IsNullOrEmpty(dataRoot))
                {
                    throw new ArgumentException("데이터 루트 경로가 비어 있다", nameof(dataRoot));
                }

                // 저장 시각과 "지금"이 한 시계에서 나온다. 시계가 먼저 올라 있었으면 그 시계를 넘긴다.
                Services.Register(new SaveSystem(Path.Combine(dataRoot, SaveFolderName), Services.Get<WallClock>().GetUtcNowUnix));
            }
        }
    }
}
