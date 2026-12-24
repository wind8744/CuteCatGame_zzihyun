using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.CatGolf.Audio;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Progress;
using CatGames.Core;
using CatGames.Core.Audio;

namespace CatGames.CatGolf.UI
{
    /// <summary>
    /// 규칙서 (허브 §11): 코스 넉 장, 조문 넉 장과 부칙, 공 모음, 크레딧. 타이틀과 일시정지가 같은 것을 쓴다.
    /// 갈피, 앞뒤 단추, 닫기가 모두 아래쪽에 있고 책장을 옆으로 밀어도 넘어간다: 한 손 엄지로 본다.
    /// </summary>
    public sealed class RulebookPanel : MonoBehaviour
    {
        private const int FirstRules = ProgressRules.CourseCount;
        private const int BallsPage = FirstRules + BookRulesPage.PageCount;
        private const int FirstCredits = BallsPage + 1;

        /// <summary>책의 장 수.</summary>
        public const int PageCount = FirstCredits + CreditsSheet.PageCount;

        [SerializeField] private WindowMotion _window;
        [SerializeField] private SoundSetAsset _sounds;

        [Header("Turning")]
        [SerializeField] private Button _close;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private BookPageTurn _turn;
        [SerializeField] private PageSwipe _swipe;
        [SerializeField] private LocalizeStringEvent _title;
        [Tooltip("The four courses, the rules, the balls, the credits.")]
        [SerializeField] private ChoiceButton[] _tabs = Array.Empty<ChoiceButton>();
        [Tooltip("On the tab of the rules, while one is unread.")]
        [SerializeField] private GameObject _newMark;
        [Tooltip("On the tab of the balls, while one is unseen.")]
        [SerializeField] private GameObject _newBallMark;

        [Header("Pages")]
        [SerializeField] private BookCoursePage _course;
        [SerializeField] private BookRulesPage _rules;
        [SerializeField] private BookBallsPage _balls;
        [SerializeField] private CreditsSheet _credits;
        [SerializeField] private Button _replay;
        [Tooltip("On the page about the fonts.")]
        [SerializeField] private Button _openLicenses;
        [SerializeField] private LicensePages _licenses;

        private readonly PictureShelf _shelf = new PictureShelf();

        /// <summary>열린 홀을 골랐다.</summary>
        public event Action<int> HolePicked;

        /// <summary>엔딩을 다시 보겠다고 했다.</summary>
        public event Action EndingPicked;

        /// <summary>다른 공을 골랐다.</summary>
        public event Action BallChosen;
        public event Action Closed;

        public WindowMotion Window => _window;

        /// <summary>펴 놓은 장 (0 부터).</summary>
        public int Page { get; private set; }

        private static int[] TabPages => new[] { 0, 1, 2, 3, FirstRules, BallsPage, FirstCredits };

        private void OnEnable()
        {
            _close.onClick.AddListener(OnCloseClicked);
            _previous.onClick.AddListener(OnPreviousClicked);
            _next.onClick.AddListener(OnNextClicked);
            _replay.onClick.AddListener(OnReplayClicked);
            _openLicenses.onClick.AddListener(_licenses.Open);
            _swipe.Swiped += OnSwiped;
            _course.HolePicked += OnHolePicked;
            _balls.Chosen += OnBallChosen;
            foreach (ChoiceButton tab in _tabs) tab.Pressed += OnTabPressed;
        }

        private void OnDisable()
        {
            _close.onClick.RemoveListener(OnCloseClicked);
            _previous.onClick.RemoveListener(OnPreviousClicked);
            _next.onClick.RemoveListener(OnNextClicked);
            _replay.onClick.RemoveListener(OnReplayClicked);
            _openLicenses.onClick.RemoveListener(_licenses.Open);
            _swipe.Swiped -= OnSwiped;
            _course.HolePicked -= OnHolePicked;
            _balls.Chosen -= OnBallChosen;
            foreach (ChoiceButton tab in _tabs) tab.Pressed -= OnTabPressed;
            _shelf.Release();
        }

        /// <summary>그 홀이 있는 코스를 펴서 연다.</summary>
        public void Open(int holeNumber)
        {
            Page = HoleNumbers.CourseOf(holeNumber);
            _window.Open();
            ShowPage();
        }

        /// <summary>그 장을 편다.</summary>
        internal void Turn(int page)
        {
            if (page < 0 || page >= PageCount || page == Page) return;
            int side = page > Page ? 1 : -1;
            Page = page;
            ShowPage();
            _turn.Turn(side);
            Services.Get<SoundPlayer>().Play(_sounds.Get(GolfSoundId.PageTurn));
        }

        private void ShowPage()
        {
            bool isCourse = Page < FirstRules;
            bool isRules = !isCourse && Page < BallsPage;
            bool isBalls = Page == BallsPage;
            bool isCredits = Page >= FirstCredits;

            // 조문과 공의 장은 꺼질 때 새 표시를 끈다. 갈피의 표시는 그 뒤에 읽는다.
            _course.gameObject.SetActive(isCourse);
            _rules.gameObject.SetActive(isRules);
            _balls.gameObject.SetActive(isBalls);
            _credits.gameObject.SetActive(isCredits);
            if (isCourse) _course.Show(Page, _shelf.Take(PictureShelf.Card(Page)));
            else if (isRules) _rules.Show(Page - FirstRules);
            else if (isBalls) _balls.Show();
            else _credits.Show(Page - FirstCredits);
            _openLicenses.gameObject.SetActive(Page == FirstCredits + CreditsSheet.FontPage);
            _licenses.Close();
            _replay.gameObject.SetActive(Page == PageCount - 1 && Services.Get<GameFlow>().IsEndingSeen);
            ShowTurning();
        }

        private void ShowTurning()
        {
            int[] pages = TabPages;
            int chosen = 0;
            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] <= Page) chosen = i;
            }

            for (int i = 0; i < _tabs.Length; i++) _tabs[i].SetChosen(i == chosen);
            _newMark.SetActive(Services.Get<Rulebook>().HasNew);
            _newBallMark.SetActive(Services.Get<SeenNews>().HasNewBall);
            _previous.interactable = Page > 0;
            _next.interactable = Page < PageCount - 1;
            LabelText.Show(_title, TitleOf(Page));
        }

        private static string TitleOf(int page)
        {
            if (page < FirstRules) return GameText.Course(page);
            if (page < BallsPage - 1) return GameText.BookRules;
            if (page < BallsPage) return GameText.BookExtras;
            return page == BallsPage ? GameText.BookBalls : GameText.BookCredits;
        }

        private void OnTabPressed(ChoiceButton tab)
        {
            Turn(TabPages[Array.IndexOf(_tabs, tab)]);
        }

        private void OnPreviousClicked()
        {
            Turn(Page - 1);
        }

        private void OnNextClicked()
        {
            Turn(Page + 1);
        }

        private void OnSwiped(int side)
        {
            Turn(Page + side);
        }

        private void OnHolePicked(int number)
        {
            Services.Get<SoundPlayer>().Play(_sounds.Get(GolfSoundId.UiTap));
            HolePicked?.Invoke(number);
        }

        private void OnBallChosen()
        {
            BallChosen?.Invoke();
        }

        private void OnReplayClicked()
        {
            EndingPicked?.Invoke();
        }

        private void OnCloseClicked()
        {
            Closed?.Invoke();
        }
    }
}
