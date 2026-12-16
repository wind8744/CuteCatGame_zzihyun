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
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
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
