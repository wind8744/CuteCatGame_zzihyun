using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>처음의 길과 대회의 화면 (M1 S5): 털, 대진표, 설정, 연습, 대회의 카드, 소품을 얻는 카드, 엔딩, 크레딧.</summary>
    public sealed partial class LayoutTests
    {
        private static readonly SystemLanguage[] Languages = { SystemLanguage.Korean, SystemLanguage.English };
        private static readonly string[] RoundNames = { "Qualifier", "Main", "Semifinal", "Final" };

        [UnityTest]
        public IEnumerator FirstRunAndSettings_OnEveryDevice_Fit()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return FreshInstall(language);
                yield return BootToTitle();
                yield return Tap(StartButton);
                yield return CheckAll("fur", FurCanvas);
                yield return Tap(FurCanvas + "/Card/Fur_CheeseTabby");
                yield return CheckAll("fur_cheese", FurCanvas);

                yield return BootToTitle();
                yield return Tap(SettingsButton);
                yield return CheckAll("settings", SettingsCanvas);
                CheckRowButtons();
            }
        }

        // 줄 안에 든 단추의 그림은 줄의 테두리와 서로에게서 떨어져 있다
        private static void CheckRowButtons()
        {
            const float LeastMargin = 10f;
            foreach (string row in new[] { "Music", "Sfx", "Commentary" })
            {
                var plate = (RectTransform)Find(SettingsCard + "/" + row).transform;
                float lastRight = float.MinValue;
                foreach (Button button in plate.GetComponentsInChildren<Button>())
                {
                    var face = (RectTransform)button.targetGraphic.transform;
                    Vector2 min = plate.InverseTransformPoint(face.TransformPoint(face.rect.min));
                    Vector2 max = plate.InverseTransformPoint(face.TransformPoint(face.rect.max));
                    string name = row + "/" + button.name;
                    Assert.GreaterOrEqual(min.y - plate.rect.yMin, LeastMargin, name + " 의 아래");
                    Assert.GreaterOrEqual(plate.rect.yMax - max.y, LeastMargin, name + " 의 위");
                    Assert.GreaterOrEqual(plate.rect.xMax - max.x, LeastMargin, name + " 의 오른쪽");
                    Assert.GreaterOrEqual(min.x - lastRight, LeastMargin, name + " 의 왼쪽");
                    lastRight = max.x;
                }
            }
        }

        [UnityTest]
        public IEnumerator DamagedSave_OnEveryDevice_NoticeFits()
        {
            foreach (SystemLanguage language in Languages)
            {
                for (int problem = 0; problem < 3; problem++)
                {
                    string file = Services.Get<SaveSystem>().FilePath;
                    foreach (string old in Directory.Exists(Path.GetDirectoryName(file)) ? Directory.GetFiles(Path.GetDirectoryName(file)) : Array.Empty<string>()) File.Delete(old);
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    if (problem == 0)
                    {
                        Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
                        Services.Get<PlayerProfile>().FinishPractice();
                        Assert.IsTrue(File.Exists(file + ".bak"), "전제: 백업이 있다");
                    }

                    File.WriteAllText(file, problem == 2 ? "{\"_formatVersion\":99,\"_savedAtUnix\":1,\"_sections\":[]}" : "{");
                    LogAssert.ignoreFailingMessages = true;
                    yield return Relaunch(language);
                    LogAssert.ignoreFailingMessages = false;
                    Assert.AreEqual((SaveLoadProblem)(problem + 1), Services.Get<SaveSystem>().LoadProblem);
                    yield return BootToTitle();
                    yield return CheckAll("notice" + problem, TitleCanvas);
                }
            }
        }

        [UnityTest]
        public IEnumerator FailedSaveAndMissingMap_OnEveryDevice_NoticesFit()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return Relaunch(language);
                Services.Get<GameFlow>().IsMapMissing = true;
                yield return BootToTitle();
                yield return CheckAll("notice_map", TitleCanvas);

                // 저장 폴더의 자리에 파일이 있으면 쓸 수 없다
                string folder = Path.GetDirectoryName(Services.Get<SaveSystem>().FilePath);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                Directory.CreateDirectory(Path.GetDirectoryName(folder));
                File.WriteAllText(folder, "blocked");
                LogAssert.ignoreFailingMessages = true;
                Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
                yield return BootToTitle();
                yield return CheckAll("notice_save", TitleCanvas);
                LogAssert.ignoreFailingMessages = false;
                File.Delete(folder);
            }
        }

        [UnityTest]
        public IEnumerator Practice_OnEveryDevice_EverySceneFits()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return FreshInstall(language);
                Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
                yield return BootToTitle();
                yield return Tap(StartButton);
                yield return WaitForScene(SceneNames.Game);
                Match.enabled = false;
                var practice = Object.FindAnyObjectByType<PracticeSession>();
                for (int i = 0; i < 5; i++)
                {
                    practice.Open(i);
                    for (int frame = 0; frame < SettleFrames; frame++) Match.Advance(Frame, default);
                    yield return CheckAll("practice" + i, PracticeCanvas, HudCanvas);
                }

                var bus = Services.Get<EventBus>();
                bus.Publish(new PracticeStep(4, 5, PracticeGoal.Block, false, true));
                yield return CheckAll("practice_armored", PracticeCanvas, HudCanvas);
                bus.Publish(new PracticeStep(4, 5, PracticeGoal.Block, true, false));
                yield return CheckAll("practice_praise", PracticeCanvas, HudCanvas);
                foreach (PracticeHelp help in new[] { PracticeHelp.Wait, PracticeHelp.Now })
                {
                    bus.Publish(new PracticeStep(4, 5, PracticeGoal.Block, false, false, false, help));
                    yield return CheckAll("practice_help" + help, PracticeCanvas, HudCanvas);
                }

                bus.Publish(new PracticeStep(4, 5, PracticeGoal.Block, false, false, true));
                yield return CheckAll("practice_passed", PracticeCanvas, HudCanvas);
            }
        }

        [UnityTest]
        public IEnumerator PracticeKeys_WithoutATouchscreen_Fit()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return FreshInstall(language);
                Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
                yield return BootToTitle();
                yield return Tap(StartButton);
                yield return WaitForScene(SceneNames.Game);
                Match.enabled = false;
                InputDevice screen = Touchscreen.current;
                InputSystem.RemoveDevice(screen);
                Assert.IsNull(Touchscreen.current, "전제: 터치스크린이 없다");
                var practice = Object.FindAnyObjectByType<PracticeSession>();
                for (int i = 0; i < 5; i++)
                {
                    practice.Open(i);
                    for (int frame = 0; frame < SettleFrames; frame++) Match.Advance(Frame, default);
                    yield return CheckAll("practice_keys" + i, PracticeCanvas, HudCanvas);
                }

                InputSystem.AddDevice(screen);
            }
        }

        [UnityTest]
        public IEnumerator Bracket_OnEveryDevice_EveryStateFits()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return FreshInstall(language);
                SeedCup(0);
                for (int won = 0; won <= RoundNames.Length; won++)
                {
                    if (won > 0) Services.Get<CampaignProgress>().Win(RoundNames[won - 1], won == 2);
                    if (won == 1)
                    {
                        Services.Get<CampaignProgress>().Lose(RoundNames[1]);
                        Services.Get<CampaignProgress>().Lose(RoundNames[1]);
                    }

                    bool isEnded = won == RoundNames.Length;
                    if (isEnded)
                    {
                        Services.Get<CampaignProgress>().FinishEnding();
                        Services.Get<StickerBook>().FinishOpening();
                    }

                    yield return BootToTitle();
                    yield return Tap(StartButton);

                    // 엔딩 뒤의 큰 단추는 매운맛 리그다. 대회는 거기서 건너간다.
                    if (isEnded) yield return Tap(LeagueCanvas + "/Card/OtherButton");
                    yield return CheckAll("bracket" + won, BracketCanvas);
                }

                // 우승한 뒤에 고른 판마다 이야기가 다르다
                foreach (string round in RoundNames)
                {
                    yield return Tap(BracketCanvas + "/Card/Round_" + round);
                    yield return CheckAll("bracket_" + round, BracketCanvas);
                }
            }
        }

        [UnityTest]
        public IEnumerator EndingAndCredits_OnEveryDevice_EveryCutFits()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return FreshInstall(language);
                SeedCup(RoundNames.Length);
                yield return BootToTitle();
                yield return Tap(StartButton);
                for (int i = 0; i < 5; i++) yield return CheckCut("ending", EndingCanvas, i);
                for (int i = 0; i < 3; i++) yield return CheckCut("credits", CreditsCanvas, i);
            }
        }

        [UnityTest]
        public IEnumerator CupMatch_OnEveryDevice_CardsFit()
        {
            foreach (SystemLanguage language in Languages)
            {
                yield return FreshInstall(language);
                SeedCup(RoundNames.Length - 1);
                var bus = Services.Get<EventBus>();
                LineupReady lineup = default;
                Action<LineupReady> onLineup = message => lineup = message;
                bus.Subscribe(onLineup);
                for (int round = 0; round < RoundNames.Length; round++)
                {
                    yield return BootToTitle();
                    if (round == 0) yield return Tap(StartButton);
                    yield return Tap(BracketCanvas + "/Card/Round_" + RoundNames[round]);
                    yield return Tap(BracketCanvas + "/Card/StartButton");
                    yield return WaitForScene(SceneNames.Game);
                    Match.enabled = false;
                    while (!Director.CanSkip) Match.Advance(Frame, default);
                    yield return Settle();
                    yield return CheckAll("cup_" + RoundNames[round], CardsCanvas, HudCanvas);
                }

                // 결승의 마지막 경기: 승수가 맞섰고, 교대 카드가 "N초 안에" 를 말한다
                lineup.Game = 2;
                lineup.OurWins = 1;
                lineup.TheirWins = 1;
                lineup.IsDecider = true;
                lineup.IsGentle = true;
                lineup.PlayerRunsFirst = false;
                lineup.LockedItems = 0b111100;
                bus.Publish(lineup);
                Match.Advance(Frame, default);
                yield return CheckAll("cup_decider", CardsCanvas, HudCanvas);
                yield return Tap(PauseButton);
                yield return Settle();
                yield return CheckAll("cup_pause", PauseCanvas, HudCanvas);
                yield return Tap(RestartButton);
                yield return Settle();
                yield return CheckAll("confirm_restart", PauseCanvas, HudCanvas);
                yield return Tap(ConfirmBackButton);
                yield return Tap(PauseToTitleButton);
                yield return Settle();
                yield return CheckAll("confirm_leave", PauseCanvas, HudCanvas);
                yield return Tap(ConfirmBackButton);
                yield return Tap(PauseCanvas + "/Content/Card/SettingsButton");
                yield return Settle();
                yield return CheckAll("pause_settings", SettingsCanvas, HudCanvas);
                yield return Tap(SettingsCloseButton);
                Match.Resume();
                bus.Publish(new PauseChanged(false));
                yield return null;

                yield return CheckDeadline();
                yield return CheckCupResults(bus);
                bus.Unsubscribe(onLineup);
            }
        }

        private static IEnumerator CheckDeadline()
        {
            GameObject swap = GameObject.Find(CardsCanvas).transform.Find("Swap").gameObject;
            GameObject lineup = GameObject.Find(CardsCanvas).transform.Find("Lineup").gameObject;
            Transform run = swap.transform.Find("Card/Run");
            swap.transform.Find("Card/Block").gameObject.SetActive(false);
            run.gameObject.SetActive(true);
            run.Find("Role").gameObject.SetActive(false);
            var deadline = run.Find("Deadline").GetComponent<UnityEngine.Localization.Components.LocalizeStringEvent>();
            deadline.gameObject.SetActive(true);
            deadline.StringReference.Arguments = new object[] { "28.88" };
            deadline.RefreshString();
            lineup.SetActive(false);
            swap.SetActive(true);
            yield return CheckAll("cup_deadline", CardsCanvas, HudCanvas);
            swap.SetActive(false);
        }

        private static IEnumerator CheckCupResults(EventBus bus)
        {
            var win = new TeamScore(true, 21.37f, 1f);
            var lose = new TeamScore(true, 24.02f, 1f);
            bus.Publish(new ResultReady { Mode = MatchMode.Cup, Next = ResultNext.Again });
            yield return CheckResult("cup_lose", false, lose, win);
            bus.Publish(new ResultReady { Mode = MatchMode.Cup, Next = ResultNext.Again, OffersGentle = true });
            yield return CheckResult("cup_gentle", false, lose, win);
            bus.Publish(new ResultReady { Mode = MatchMode.Cup, Next = ResultNext.Advance });
            yield return CheckResult("cup_win", true, win, lose);
            bus.Publish(new ResultReady { Mode = MatchMode.Cup, Next = ResultNext.NextGame, IsSeries = true, OurWins = 0, TheirWins = 1 });
            yield return CheckResult("cup_next", false, lose, win);
            bus.Publish(new ResultReady { Mode = MatchMode.Cup, Next = ResultNext.Ending, IsSeries = true, OurWins = 2, TheirWins = 1 });
            yield return CheckResult("cup_trophy", true, win, lose);
            for (ItemKind kind = ItemKind.Box; kind <= ItemKind.Vacuum; kind++)
            {
                bus.Publish(new RewardShown(kind));
                yield return Settle();
                yield return CheckAll("reward_" + kind, RewardCanvas, HudCanvas);
            }
        }

        private IEnumerator CheckCut(string screen, string canvas, int index)
        {
            Assert.AreEqual(index, Find(canvas).GetComponent<UI.CutShow>().Index);
            yield return WaitUntil(() => Find(canvas + "/Hint").GetComponent<CanvasGroup>().alpha > 0f, "컷의 안내");
            yield return CheckAll(screen + index, canvas);
            if (IsShown(canvas + "/Page2/LicensesButton"))
            {
                yield return Tap(canvas + "/Page2/LicensesButton");
                yield return Settle();
                yield return CheckAll("licenses", canvas);
                yield return Tap(canvas + "/Licenses/Card/CloseButton");
            }

            yield return Tap(canvas + "/SkipArea");
        }

        private static void SeedCup(int won)
        {
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            Services.Get<PlayerProfile>().FinishPractice();
            for (int i = 0; i < won; i++) Services.Get<CampaignProgress>().Win(RoundNames[i], false);
        }
    }
}
