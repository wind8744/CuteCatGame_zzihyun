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
using CatGames.Core;
using CatGames.Core.Scenes;
using TMPro;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>모든 화면이 여섯 화면비와 두 언어에서 잘리거나 겹치지 않고, 단추가 모두 눌린다. 화면마다 멈춰 여섯 크기를 차례로 대 본다.</summary>
    public sealed class ScreenLayoutTests : ScreenTourBase
    {
        private readonly List<string> _faults = new List<string>();
        private readonly Vector3[] _corners = new Vector3[4];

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

        /// <summary>집사의 소매는 끝이 열린 그림이라, 끝이 화면이나 액자 안에 들면 잘린 팔이 떠 있다. 손이 움직이는 내내 여섯 크기에서 본다.</summary>
        [UnityTest]
        [Timeout(600_000)]
        public IEnumerator EndingHands_OnEveryAspect_NeverShowTheEndOfTheSleeve([ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size)
        {
            FillProgress(SystemLanguage.Korean);
            yield return LoadHole(1);
            yield return UsePhone(size);
            Services.Get<CourseProgress>().SeeEnding();
            Assert.IsTrue(Services.Get<GameFlow>().TryReplayEnding());
            var ending = FindScreen<EndingScreen>();
            ending.Show(true);
            yield return null;
            var pick = (RectTransform)GameObject.Find("PickHand").transform;
            var roll = (RectTransform)GameObject.Find("RollHand").transform;
            var frame = (RectTransform)pick.parent;
            var screen = (RectTransform)ending.transform;
            RectTransform stage = null;
            int seen = 0;
            while (!ending.IsOnPages || !ending.IsWaiting || ending.CreditsPage < 1)
            {
                if (ending.IsWaiting) yield return TapEnding(ending);
                if (stage == null && ending.IsOnPages) stage = (RectTransform)GameObject.Find("StageHand").transform;
                if (stage == null)
                {
                    seen += NoteSleeve(pick, frame, RectTransform.Edge.Top, size);
                    seen += NoteSleeve(roll, frame, RectTransform.Edge.Right, size);
                }
                else
                {
                    seen += NoteSleeve(stage, screen, RectTransform.Edge.Right, size);
                }

                yield return null;
            }

            Assert.Greater(seen, 100, "전제: 손이 보이는 동안 쟀다");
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

        // 손이 자리(액자나 화면) 안에 걸친 동안 열린 끝의 두 모서리가 자리 밖에 있는가. 걸쳐 있으면 1.
        private int NoteSleeve(RectTransform hand, RectTransform place, RectTransform.Edge open, Vector2Int size)
        {
            hand.GetWorldCorners(_corners);
            for (int i = 0; i < _corners.Length; i++) _corners[i] = place.InverseTransformPoint(_corners[i]);
            Rect inside = place.rect;
            if (_corners.Min(corner => corner.y) >= inside.yMax || _corners.Min(corner => corner.x) >= inside.xMax) return 0;

            // 모서리는 왼쪽 아래부터 시계 방향이다: 위 끝은 1 과 2, 오른쪽 끝은 2 와 3
            float left = open == RectTransform.Edge.Top
                ? Mathf.Min(_corners[1].y, _corners[2].y) - inside.yMax
                : Mathf.Min(_corners[2].x, _corners[3].x) - inside.xMax;
            if (left < 0f) _faults.Add(size + " " + hand.name + ": 소매의 끝이 " + -left + " pt 안에 있다");
            return 1;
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
