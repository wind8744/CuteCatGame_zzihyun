using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Proto;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 실제 Boot·Title·Game 씬을 보는 테스트의 바탕: 임시 폴더의 저장, 가짜 기기 언어, 가상 터치스크린, 뒷정리.
    /// 씬을 열기 전에 게임의 등록 경로(GameServices)를 임시 폴더로 먼저 돌려 실제 저장 폴더에 닿지 않는다.
    /// </summary>
    public abstract class GameSceneTestBase
    {
        /// <summary>테스트의 첫 경기가 받는 씨앗.</summary>
        protected const uint FirstSeed = 1u;

        // 중계 주머니의 씨앗도 앱에서는 켤 때마다 다르다. 시험은 늘 같은 줄을 본다.
        private const int FirstBagSeed = 1;
        protected const string Korean = "ko";
        protected const string English = "en";
        protected const string TitleCanvas = "UI_Title";
        protected const string ResultCanvas = "UI_Result";
        protected const string TitleMenu = TitleCanvas + "/Menu";
        protected const string StartButton = TitleMenu + "/StartButton";
        protected const string SettingsButton = TitleMenu + "/SettingsButton";
        protected const string MapPickerButton = TitleMenu + "/MapPickerButton";
        protected const string WhiffButton = TitleMenu + "/WhiffButton";
        protected const string DailyButton = TitleMenu + "/DailyButton";
        protected const string FreeButton = TitleMenu + "/FreeButton";
        protected const string StickersButton = TitleMenu + "/StickersButton";
        protected const string FurCanvas = "UI_Fur";
        protected const string BracketCanvas = "UI_Bracket";
        protected const string LeagueCanvas = "UI_League";
        protected const string DailyCanvas = "UI_Daily";
        protected const string FreeCanvas = "UI_Free";
        protected const string StickersCanvas = "UI_Stickers";
        protected const string OpeningCanvas = "UI_Opening";
        protected const string FreeCard = FreeCanvas + "/Card";
        protected const string SettingsCanvas = "UI_Settings";
        protected const string EndingCanvas = "UI_Ending";
        protected const string CreditsCanvas = "UI_Credits";
        protected const string PracticeCanvas = "UI_Practice";
        protected const string RewardCanvas = "UI_Reward";
        protected const string SettingsCard = SettingsCanvas + "/Content/Card";
        protected const string SettingsCloseButton = SettingsCard + "/CloseButton";
        protected const string LanguageButtonPrefix = SettingsCard + "/LanguageButton_";
        protected const string ResultButtons = ResultCanvas + "/Content/Card/Buttons";
        protected const string RematchButton = ResultButtons + "/RematchButton";
        protected const string ToTitleButton = ResultButtons + "/TitleButton";
        protected const string HudCanvas = "UI_Hud";
        protected const string CardsCanvas = "UI_Cards";
        protected const string PauseCanvas = "UI_Pause";
        protected const string PauseButton = HudCanvas + "/PauseButton";
        protected const string ResumeButton = PauseCanvas + "/Content/Card/ResumeButton";
        protected const string RestartButton = PauseCanvas + "/Content/Card/RestartButton";
        protected const string PauseToTitleButton = PauseCanvas + "/Content/Card/TitleButton";
        protected const string ConfirmCard = PauseCanvas + "/Confirm/Card";
        protected const string ConfirmRestartButton = ConfirmCard + "/RestartButton";
        protected const string ConfirmLeaveButton = ConfirmCard + "/LeaveButton";
        protected const string ConfirmBackButton = ConfirmCard + "/BackButton";
        protected const string ToneButtonPrefix = SettingsCard + "/Commentary/ToneButton_";
        protected const string ShoveButton = HudCanvas + "/ShoveZone";
        protected const string ItemButton = HudCanvas + "/ItemButton";
        protected const string PickButtonPrefix = CardsCanvas + "/Lineup/Card/ItemTray/Pick_";
        protected const string StickZone = HudCanvas + "/StickZone";
        protected const float FastTimeScale = 12f;
        protected const float Frame = 1f / 60f;

        private const string TouchscreenName = "MakjaTestTouchscreen";
        private const float TimeoutSeconds = 60f;
        private const int FramesPerStep = 240;
        private const int MeasuredFrames = 600;

        private string _dataRoot;
        private Touchscreen _touchscreen;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        protected static MatchRunner Match => Object.FindAnyObjectByType<MatchRunner>();
        protected static MatchDirector Director => Object.FindAnyObjectByType<MatchRunner>().Director;
        protected static string LocaleCode => LocalizationSettings.SelectedLocale.Identifier.Code;

        /// <summary>이 시험의 저장과 기기 설정이 드는 임시 폴더.</summary>
        protected string DataRoot => _dataRoot;

        /// <summary>그림을 남기는 시험인가. 그런 시험은 그림을 남기는 실행에서 화면의 시간을 프레임 수에 묶는다 (CaptureClock).</summary>
        protected virtual bool TakesPictures => false;

        [SetUp]
        public void PrepareIsolatedRun()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다.
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _touchscreen = InputSystem.AddDevice<Touchscreen>(TouchscreenName);
            Time.timeScale = 1f;
            if (TakesPictures) CaptureClock.Begin();
            _dataRoot = Path.Combine(Application.temporaryCachePath, "PlayModeTests", Guid.NewGuid().ToString("N"));
            ColdStart(SystemLanguage.English);
        }

        [UnityTearDown]
        public IEnumerator CleanUpIsolatedRun()
        {
            Time.timeScale = 1f;
            if (TakesPictures) CaptureClock.End();
            string savePath = Services.TryGet(out SaveSystem saves) ? saves.FilePath : null;
            string settingsPath = Services.TryGet(out DeviceSettings settings) ? settings.FilePath : null;
            if (Services.TryGet(out ISceneFlow flow)) yield return WaitUntil(() => !flow.IsLoading, "씬 로드의 끝");

            yield return DestroySceneObjects();
            if (_touchscreen != null) InputSystem.RemoveDevice(_touchscreen);
            _touchscreen = null;
            InputSystem.settings.backgroundBehavior = _previousBackgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
            ReleaseSoundPlayer();
            Services.Clear();
            LocalizationSettings.Instance.ResetState();
            if (Directory.Exists(_dataRoot)) Directory.Delete(_dataRoot, true);

            // 정리한 뒤에 단언한다. 여기서 실패해도 다음 테스트는 깨끗하게 시작한다.
            StringAssert.StartsWith(_dataRoot, savePath, "게임 저장이 임시 폴더 밖에 있었다");
            StringAssert.StartsWith(_dataRoot, settingsPath, "기기 설정이 임시 폴더 밖에 있었다");
        }

        /// <summary>앱을 새로 켠 상태로 만든다: 서비스를 비우고 같은 임시 폴더를 다시 읽고, 시작 언어를 다시 고르게 한다. 그다음 씬을 연다.</summary>
        protected void ColdStart(SystemLanguage deviceLanguage)
        {
            ReleaseSoundPlayer();
            Services.Clear();
            Services.Register<ISystemLanguageSource>(new FixedLanguageSource(deviceLanguage));

            // 경기의 씨앗은 켤 때마다 다르다. 테스트는 늘 같은 판을 보게 정한 값에서 시작한다.
            Services.Register(new MatchSeeds(FirstSeed));
            Services.Register(new CommentaryBags(FirstBagSeed));
            GameServices.EnsureRegistered(_dataRoot);
            LocalizationSettings.Instance.ResetState();
        }

        /// <summary>저장 없이 껐다 켠 것: 씬의 오브젝트를 지우고 새로 켠 상태로 만든다.</summary>
        protected IEnumerator Relaunch(SystemLanguage deviceLanguage)
        {
            yield return DestroySceneObjects();
            ColdStart(deviceLanguage);
        }

        /// <summary>저장도 설정도 없는 새 기기로 만든다.</summary>
        protected IEnumerator FreshInstall(SystemLanguage deviceLanguage)
        {
            yield return DestroySceneObjects();
            if (Directory.Exists(_dataRoot)) Directory.Delete(_dataRoot, true);
            ColdStart(deviceLanguage);
        }

        /// <summary>Boot 를 열고 타이틀에 닿을 때까지 기다린다.</summary>
        protected static IEnumerator BootToTitle()
        {
            CaptureClock.Freeze();
            yield return SceneManager.LoadSceneAsync(SceneNames.Boot, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.Title);
        }

        /// <summary>켜져 있는 그대로 타이틀을 다시 연다 (GameFlow.Page 의 화면에서).</summary>
        protected static IEnumerator ReopenTitle()
        {
            CaptureClock.Freeze();
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            CaptureClock.Thaw();
        }

        protected static IEnumerator WaitForScene(string sceneName)
        {
            var flow = Services.Get<ISceneFlow>();
            CaptureClock.Freeze();
            yield return WaitUntil(() => flow.CurrentScene == sceneName && !flow.IsLoading, sceneName + " 씬");

            // 새 씬의 Start 가 돌고 캔버스가 자리를 잡게 한다
            yield return null;
            yield return null;
            CaptureClock.Thaw();
        }

        /// <summary>타이틀에서 설정을 열어 언어를 바꾸고 닫는다.</summary>
        protected IEnumerator ChangeLanguage(string locale)
        {
            yield return Tap(SettingsButton);
            yield return Tap(LanguageButtonPrefix + locale);
            yield return Tap(SettingsCloseButton);
        }

        /// <summary>
        /// 타이틀의 맵 골라 보기로 자유 대전을 열어 경기가 차려질 때까지 기다린다 (엔딩 전이라 소품이 다 열려 있고 진행을 적지 않는다).
        /// 자유 대전에서 막 나왔으면 이미 고르는 화면이다.
        /// </summary>
        protected IEnumerator TouchStart()
        {
            if (!IsShown(FreeCard)) yield return Tap(MapPickerButton);
            yield return Tap(FreeCard + "/StartButton");
            yield return WaitForScene(SceneNames.Game);
            Assert.IsNotNull(Director, "경기가 차려지지 않았다");
        }

        /// <summary>배속으로 결과까지 기다린 뒤 원래 속도로 돌린다.</summary>
        protected static IEnumerator PlayToResult()
        {
            Time.timeScale = FastTimeScale;
            yield return WaitUntil(() => Director.Stage == MatchStage.Result, "경기의 결과");
            Time.timeScale = 1f;

            // 단추는 조금 뒤에 살아난다
            yield return WaitUntil(() => Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            yield return null;
        }

        /// <summary>경기가 쓰는 목록 (Game 씬이 열려 있어야 있다).</summary>
        protected static MatchMenuAsset Menu => Resources.FindObjectsOfTypeAll<MatchMenuAsset>()[0];

        /// <summary>그 코스의 자유 대전을 대진 카드부터 차린다. 화면으로 고르는 길은 FreeMatchTests 가 본다.</summary>
        protected static void ChooseCourse(string course)
        {
            var choice = new FreeChoice { Level = Menu.NormalLevel };
            while (Menu.GetCourse(choice.Course).CourseName != course) choice.Course++;
            Match.Play(MatchPlan.ForFree(Menu, choice));
            Assert.AreEqual(course, Director.World.Course.Name);
        }

        /// <summary>카드와 훑기를 넘겨 그 구간까지 간다.</summary>
        protected static IEnumerator SkipTo(MatchStage stage)
        {
            yield return WaitUntil(() =>
            {
                if (Director.Stage != stage) Match.Skip();
                return Director.Stage == stage;
            }, stage + " 구간");
        }

        /// <summary>앱이 뒤로 갔다. 배치 모드에는 이 콜백이 오지 않으므로 유니티가 iOS 에서 부르는 차례대로 우리 컴포넌트에 보낸다.</summary>
        protected static void LeaveApp()
        {
            Send("OnApplicationFocus", false);
            Send("OnApplicationPause", true);
        }

        /// <summary>앱으로 돌아왔다.</summary>
        protected static void ReturnToApp()
        {
            Send("OnApplicationPause", false);
            Send("OnApplicationFocus", true);
        }

        private static void Send(string callback, bool value)
        {
            foreach (MonoBehaviour component in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude))
            {
                string space = component.GetType().Namespace ?? string.Empty;
                if (!space.StartsWith("CatGames.", StringComparison.Ordinal)) continue;
                MethodInfo method = component.GetType().GetMethod(callback, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                method?.Invoke(component, new object[] { value });
            }
        }

        /// <summary>엔딩까지 본 사람의 저장: 모든 화면과 소품이 열려 있다.</summary>
        protected static void SeedEverythingOpen()
        {
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            Services.Get<PlayerProfile>().FinishPractice();
            foreach (string round in new[] { "Qualifier", "Main", "Semifinal", "Final" }) Services.Get<CampaignProgress>().Win(round, false);
            Services.Get<CampaignProgress>().FinishEnding();
            Services.Get<StickerBook>().FinishOpening();
        }

        /// <summary>그 UI 의 가운데를 손가락 하나로 짧게 누른다. 카드가 튀어 오르는 중이면 제자리에 설 때까지 기다린다 (0.2초 남짓).</summary>
        protected IEnumerator Tap(string path)
        {
            PopIn pop = Find(path).GetComponentInParent<PopIn>();
            if (pop != null) yield return WaitUntil(() => pop == null || pop.transform.localScale == Vector3.one, path + " 이 제자리에 서기");
            yield return WaitUntil(IsSettled, "화면이 자리 잡기");
            Vector2 point = CenterOf(path);
            Touch(1, TouchPhase.Began, point);
            yield return null;
            yield return null;
            Touch(1, TouchPhase.Ended, point);
            yield return null;
            yield return null;
        }

        // 화면이 막 바뀐 동안(0.3초)의 시작과 확인은 듣지 않는다: 두 번 두드린 손을 막는 것이고 사람의 다음 누름은 늘 그 뒤다
        protected static bool IsSettled()
        {
            var title = Object.FindAnyObjectByType<TitleScreen>();
            var pause = Object.FindAnyObjectByType<PausePanel>();
            return (title == null || title.IsSettled) && (pause == null || pause.IsSettled);
        }

        protected void Touch(int id, TouchPhase phase, Vector2 point)
        {
            InputSystem.QueueStateEvent(_touchscreen, new TouchState { touchId = id, phase = phase, position = point });
        }

        protected static Vector2 CenterOf(string path)
        {
            var rect = (RectTransform)Find(path).transform;
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        protected static GameObject Find(string path)
        {
            Assert.IsTrue(IsShown(path), "켜져 있는 오브젝트가 없다: " + path);
            return GameObject.Find(path);
        }

        /// <summary>그 오브젝트가 켜져 있는가. GameObject.Find 는 길의 끝이 꺼져 있어도 찾아 준다 (실측 6000.6).</summary>
        protected static bool IsShown(string path)
        {
            GameObject found = GameObject.Find(path);
            return found != null && found.activeInHierarchy;
        }

        /// <summary>조건이 될 때까지 기다린다 (실제 시간으로 잰다: 배치 모드의 프레임 수는 믿지 않는다).</summary>
        protected static IEnumerator WaitUntil(Func<bool> condition, string what)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!condition())
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "기다리다 시간이 넘었다: " + what);
                yield return null;
            }
        }

        /// <summary>카드는 넘기고 경기는 ScriptedPlayer 의 손으로 한 프레임 돌린다.</summary>
        protected static void Step()
        {
            if (Director.CanSkip) Match.Skip();
            Match.Advance(Frame, ScriptedPlayer.Think(Director));
        }

        /// <summary>경기를 끝까지 돌리고 결과 카드의 단추가 살아날 때까지 기다린다. hand 를 주면 ScriptedPlayer 대신 그 손이 한다.</summary>
        private protected static IEnumerator FinishMatch(GuardHand hand = null)
        {
            MatchRunner match = Match;
            match.enabled = false;
            for (int i = 0; Director.Stage != MatchStage.Result; i++)
            {
                if (hand == null)
                {
                    Step();
                }
                else
                {
                    if (Director.CanSkip) match.Skip();
                    match.Advance(Frame, hand.Think(Director));
                }

                if (i % FramesPerStep == 0) yield return null;
            }

            match.enabled = true;
            yield return WaitUntil(() => Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            yield return null;
        }

        /// <summary>경기와 우리 컴포넌트의 Update·LateUpdate 전부를 600 프레임 돌려 할당이 없는지 본다. 처음 한 번만 생기는 것은 먼저 한 바퀴 돌려 둔다.</summary>
        protected static void MeasureFrames(string what, SimInput input, int leastUpdates)
        {
            MatchRunner match = Match;
            var updates = new List<Action>();
            foreach (MonoBehaviour component in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                string space = component.GetType().Namespace ?? string.Empty;
                if (component == match || !space.StartsWith("CatGames.", StringComparison.Ordinal) || space.Contains(".Tests")) continue;
                foreach (string name in new[] { "Update", "LateUpdate" })
                {
                    MethodInfo method = component.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
                    if (method != null) updates.Add((Action)method.CreateDelegate(typeof(Action), component));
                }
            }

            TestDelegate frames = () =>
            {
                for (int i = 0; i < MeasuredFrames; i++)
                {
                    match.Advance(Frame, input);
                    for (int j = 0; j < updates.Count; j++) updates[j]();
                }
            };
            frames();
            Assert.GreaterOrEqual(updates.Count, leastUpdates, "전제: 컴포넌트들을 모았다 (" + what + ")");
            Assert.That(frames, Is.Not.AllocatingGCMemory(), what);
        }

        // 재생기는 씬을 넘어 살아 있으므로 서비스와 함께 손으로 치운다
        private static void ReleaseSoundPlayer()
        {
            if (Services.TryGet(out SoundPlayer player)) player.Release();
        }

        private static IEnumerator DestroySceneObjects()
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                // 테스트 러너의 오브젝트(DontSave)는 건드리지 않는다
                if ((root.hideFlags & HideFlags.DontSave) == HideFlags.None) Object.Destroy(root);
            }

            yield return null;
        }
    }
}
