#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.CatGolf.UI;
using CatGames.Core.Scenes;
using TMPro;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>모든 화면이 여섯 화면비와 두 언어에서 잘리거나 겹치지 않고, 단추가 모두 눌린다. 화면마다 멈춰 여섯 크기를 차례로 대 본다.</summary>
    public sealed class ScreenLayoutTests : ScreenTourBase
    {
        private readonly List<string> _faults = new List<string>();

        [SetUp]
        public void Forget()
        {
            _faults.Clear();
        }

        [UnityTest]
        [Timeout(600_000)]
        public IEnumerator TitleScreens_OnEveryAspect_FitAndAnswer([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            yield return TourTitle(language, PhoneScreen.Sizes[1], CheckSizes);
            AssertNoFaults();
        }

        [UnityTest]
        [Timeout(600_000)]
        public IEnumerator GameScreens_OnEveryAspect_FitAndAnswer([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            yield return TourGame(language, PhoneScreen.Sizes[1], CheckSizes);
            AssertNoFaults();
        }

        /// <summary>자리의 크기는 화면비와 상관없다. 바뀌어 들어가는 글을 모두 한 번씩 넣어 본다.</summary>
        [UnityTest]
        public IEnumerator ChangingLines_InBothLanguages_FitTheirPlaces([Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            FillProgress(language);
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            yield return null;
            GameObject.Find("BookButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            var book = FindScreen<RulebookPanel>();
            book.Turn(RulebookPanel.PageCount - CreditsSheet.PageCount - 1);
            yield return null;
            TMP_Text hint = GameObject.Find("BallHint").GetComponent<TMP_Text>();
            foreach (BallKind ball in Enum.GetValues(typeof(BallKind)))
            {
                GameObject.Find("BallSlot" + ball).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                Note("공 " + ball, hint);
            }

            TMP_Text news = FindScreen<NewsTag>().GetComponentInChildren<TMP_Text>(true);
            var line = news.GetComponent<UnityEngine.Localization.Components.LocalizeStringEvent>();
            foreach (BallKind ball in Enum.GetValues(typeof(BallKind)))
            {
                LabelText.Show(line, GameText.NewsBall, UnityEngine.Localization.Settings.LocalizationSettings.StringDatabase.GetLocalizedString(GameText.TableName, GameText.Ball(ball)));
                yield return null;
                Note("소식 " + ball, news);
            }

            foreach (string key in new[] { GameText.NewsRule, GameText.NewsDaily })
            {
                LabelText.Show(line, key);
                yield return null;
                Note(key, news);
            }

            LabelText.Show(line, GameText.NewsBest, 12);
            yield return null;
            Note(GameText.NewsBest, news);
            FindScreen<DailyPanel>().Open(default);
            yield return null;
            var names = new[] { GameObject.Find("Label").GetComponent<TMP_Text>(), GameObject.Find("DailyRoom").GetComponent<TMP_Text>() };
            for (int number = HoleNumbers.First; number <= HoleNumbers.Last; number++)
            {
                foreach (TMP_Text name in names) LabelText.Show(name.GetComponent<UnityEngine.Localization.Components.LocalizeStringEvent>(), GameText.HoleName(number));
                yield return null;
                foreach (TMP_Text name in names) Note("홀 " + number, name);
            }

            TMP_Text record = GameObject.Find("DailyRecord").GetComponent<TMP_Text>();
            var recordLine = record.GetComponent<UnityEngine.Localization.Components.LocalizeStringEvent>();
            LabelText.Show(recordLine, GameText.DailyDone, 12, 123);
            yield return null;
            Note("기록", record);
            LabelText.Show(recordLine, GameText.DailyTried, 123);
            yield return null;
            Note("기록", record);
            AssertNoFaults();
        }

        // 재는 것이 정말 잡는지: 줄어든 자리, 겹친 글, 덮인 단추를 일부러 만든다
        [UnityTest]
        public IEnumerator Check_OnABrokenScreen_ReportsEachFault()
        {
            ColdStart(SystemLanguage.English);
            yield return SceneManager.LoadSceneAsync(SceneNames.Title, LoadSceneMode.Single);
            yield return null;
            yield return UsePhone(PhoneScreen.Sizes[1]);
            LayoutCheck.Run(Phone, "title", _faults);
            Assert.IsEmpty(_faults, "전제: 멀쩡한 화면이다");

            var label = (RectTransform)GameObject.Find("Label").transform;
            var book = (RectTransform)GameObject.Find("BookButton").transform;
            Vector2 size = label.sizeDelta;
            label.sizeDelta = new Vector2(12f, 8f);
            yield return null;
            AssertFinds("넘는다");
            label.sizeDelta = size;

            Vector3 place = book.position;
            book.position = GameObject.Find("SettingsButton").transform.position;
            yield return null;
            AssertFinds("겹친다");
            AssertFinds("가운데를 누르면");
            book.position = place + Vector3.down * 3f;
            yield return null;
            AssertFinds("안전 영역 밖");
            book.position = place;
            book.sizeDelta = Vector2.one * 20f;
            yield return null;
            AssertFinds("작다");
        }

        private void AssertFinds(string fault)
        {
            _faults.Clear();
            LayoutCheck.Run(Phone, "title", _faults);
            Assert.IsTrue(_faults.Exists(found => found.Contains(fault)), fault + " 을 못 잡았다:\n" + string.Join("\n", _faults));
        }

        private void Note(string what, TMP_Text text)
        {
            string fault = LayoutCheck.FaultOf(text);
            if (fault != null) _faults.Add(what + ": " + fault);
        }

        private IEnumerator CheckSizes(string screen)
        {
            foreach (Vector2Int size in PhoneScreen.Sizes)
            {
                yield return UsePhone(size);
                yield return null;
                LayoutCheck.Run(Phone, screen, _faults);
            }

            yield return UsePhone(PhoneScreen.Sizes[1]);
        }

        private void AssertNoFaults()
        {
            Assert.IsEmpty(_faults, string.Join("\n", _faults.Distinct()));
        }
    }
}
#endif
