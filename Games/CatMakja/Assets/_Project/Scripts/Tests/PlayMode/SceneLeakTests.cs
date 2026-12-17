using System;
using System.Collections;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Progress;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Events;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using CatGames.Haptics;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>Title 과 Game 을 여러 번 오가도 구독, 서비스, 입력 기기와 액션, 실행 중에 만든 그림이 쌓이지 않는지 본다 (M1 S2).</summary>
    public sealed class SceneLeakTests : GameSceneTestBase
    {
        private const int WarmUpTrips = 2;
        private const int Trips = 6;

        // 에디터는 씬을 열 때마다 C# 메모리를 0.22 MB 쯤 쥐고 놓지 않는다 (우리 컴포넌트와 경기는 남지 않는다). 맥 플레이어에서는 쉰 번에 6.73 → 6.83 MB 였다 (2026-12-16 실측).
        private const float EditorMegabytesPerTrip = 0.25f;
        private const float EngineLimit = 5f;

        // 한 번 뛰는 것도 이보다 크면 실패다 (실측한 뜀은 8.0 MB)
        private const float EngineJumpLimit = 16f;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TitleAndGame_VisitedRepeatedly_LeaveNothingBehind()
        {
            yield return BootToTitle();
            object[] services = CurrentServices();

            // 처음 몇 번은 한 번만 생기는 것(글꼴의 아틀라스, 머티리얼)이 섞인다
            for (int i = 0; i < WarmUpTrips; i++) yield return RoundTrip();
            string before = null;
            yield return Measure(text => before = text);

            for (int i = 0; i < Trips; i++) yield return RoundTrip();
            string after = null;
            yield return Measure(text => after = text);

            Assert.AreEqual(before, after, "씬을 오가며 무언가 쌓였다");
            CollectionAssert.AreEqual(services, CurrentServices(), "서비스가 바뀌었다");
        }

        /// <summary>맵 넷을 돌아가며 타이틀과 경기를 오간다. 평소에는 여덟 번, CATMAKJA_SOAK=1 이면 쉰 번이다 (M1 §4).</summary>
        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator TitleAndEveryMap_VisitedManyTimes_KeepOnlyTheMapInUse()
        {
            int trips = SoakSettings.IsOn ? 48 : 8;
            yield return BootToTitle();
            for (int i = 0; i < 8; i++) yield return MapTrip();
            string before = null;
            yield return Measure(text => before = text);
            SoakMemory start = SoakMemory.Read();

            for (int i = 0; i < trips; i++) yield return MapTrip();
            string after = null;
            yield return Measure(text => after = text);
            SoakMemory end = SoakMemory.Read();

            TestContext.WriteLine($"{trips}번 더 오간 뒤: {after}\n{end.Since(start)}");
            Assert.AreEqual(before, after, "씬을 오가며 무언가 쌓였다");
            float editorShare = EditorMegabytesPerTrip * trips;
            if (!end.EngineGrewOver(EngineLimit, start))
            {
                end.AssertGrewLessThan(EngineLimit, start, editorShare);
                yield break;
            }

            // 에디터에서 엔진의 값은 앞서 돈 테스트에 따라 한 번에 뛴다 (실측: 전체 실행에서만 두 번 다 꼭 +8.0 MB, 이 테스트만 돌리면 +0.1 MB.
            // 우리 객체의 수와 텍스처는 그대로였다). 새는 것은 오갈 때마다 는다: 같은 만큼 더 오가서 또 느는지로 가른다.
            end.AssertGrew(start, EngineJumpLimit, EngineLimit + editorShare);
            for (int i = 0; i < trips; i++) yield return MapTrip();
            yield return Measure(text => after = text);
            SoakMemory again = SoakMemory.Read();
            TestContext.WriteLine($"엔진이 한 번 뛰어 {trips}번 더 오갔다: {again.Since(end)}");
            Assert.AreEqual(before, after, "씬을 오가며 무언가 쌓였다");
            again.AssertGrewLessThan(EngineLimit, end, editorShare);
        }

        private IEnumerator MapTrip()
        {
            if (!IsShown(FreeCard)) yield return Tap(MapPickerButton);
            yield return Tap(FreeCard + "/Map");
            yield return TouchStart();
            yield return SkipTo(MatchStage.Run);
            yield return Tap(PauseButton);
            yield return Tap(PauseToTitleButton);
            yield return Tap(ConfirmLeaveButton);
            yield return WaitForScene(SceneNames.Title);
        }

        // 고르는 판, 대회의 판, 연습, 타이틀의 화면들을 한 바퀴 돈다
        private IEnumerator RoundTrip()
        {
            yield return TouchStart();
            yield return PlayToResult();
            yield return Tap(ToTitleButton);
            yield return WaitForScene(SceneNames.Title);
            yield return Tap(FreeCard + "/BackButton");

            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            Services.Get<PlayerProfile>().FinishPractice();
            yield return Tap(StartButton);
            yield return Tap(BracketCanvas + "/Card/StartButton");
            yield return WaitForScene(SceneNames.Game);
            yield return Tap(PauseButton);
            yield return Tap(PauseCanvas + "/Content/Card/SettingsButton");
            yield return Tap(SettingsCloseButton);
            yield return Tap(PauseToTitleButton);
            yield return Tap(ConfirmLeaveButton);
            yield return WaitForScene(SceneNames.Title);

            yield return Tap(BracketCanvas + "/Card/BackButton");
            yield return Tap(SettingsButton);
            yield return Tap(SettingsCard + "/CreditsButton");
            yield return Tap(CreditsCanvas + "/SkipButton");
            yield return Tap(SettingsCard + "/PracticeButton");
            yield return WaitForScene(SceneNames.Game);
            yield return Tap(PracticeCanvas + "/Content/SkipButton");
            yield return WaitForScene(SceneNames.Title);
        }

        private static object[] CurrentServices()
        {
            return new object[]
            {
                Services.Get<ISceneFlow>(), Services.Get<EventBus>(), Services.Get<SaveSystem>(),
                Services.Get<DeviceSettings>(), Services.Get<ISystemLanguageSource>(),
                Services.Get<IHaptics>(), Services.Get<SoundPlayer>(),
                Services.Get<GameFlow>(), Services.Get<PlayerProfile>(), Services.Get<CampaignProgress>(), Services.Get<ItemLoadout>(),
                Services.Get<CourseRecords>(), Services.Get<StickerBook>(), Services.Get<DailyDiary>(), Services.Get<ITodaySource>(),
            };
        }

        private static IEnumerator Measure(Action<string> done)
        {
            yield return Resources.UnloadUnusedAssets();
            var text = new StringBuilder();
            text.Append("EventBus 구독 ").Append(BusHandlerCount());
            text.Append(", 언어 구독 ").Append(LocaleSubscriberCount());
            text.Append(", 입력 기기 ").Append(InputSystem.devices.Count);
            text.Append(", 켜진 액션 ").Append(InputSystem.ListEnabledActions().Count);
            text.Append(", 게임 오브젝트 ").Append(Count<GameObject>());
            text.Append(", 텍스처 ").Append(Count<Texture2D>());
            text.Append(", 스프라이트 ").Append(Count<Sprite>());
            text.Append(", 메시 ").Append(Count<Mesh>());
            text.Append(", 머티리얼 ").Append(Count<Material>());
            text.Append(", 소리 ").Append(Count<AudioClip>());
            text.Append(", 맵 ").Append(Count<MapAsset>());
            done(text.ToString());
        }

        private static int Count<T>() where T : UnityEngine.Object
        {
            return Resources.FindObjectsOfTypeAll<T>().Length;
        }

        private static int BusHandlerCount()
        {
            var channels = (IDictionary)typeof(EventBus).GetField("_channels", Hidden).GetValue(Services.Get<EventBus>());
            int count = 0;
            foreach (object channel in channels.Values)
            {
                count += ((ICollection)channel.GetType().GetField("_handlers", Hidden).GetValue(channel)).Count;
            }

            return count;
        }

        // 패키지의 구독 목록은 공개돼 있지 않다 (Localization 1.5.13 의 LocalizationSettings.m_SelectedLocaleChanged)
        private static int LocaleSubscriberCount()
        {
            object callbacks = typeof(LocalizationSettings).GetField("m_SelectedLocaleChanged", Hidden).GetValue(LocalizationSettings.Instance);
            return (int)callbacks.GetType().GetProperty("Length").GetValue(callbacks);
        }
    }
}
