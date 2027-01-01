using TMPro;
using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;

namespace CatGames.CatPool.UI
{
    /// <summary>
    /// 옆 당구대의 글 (M2 §5.4, §5.9): 칠판의 한 줄 (상대의 버릇, 연습이 가르치는 것, 왜 점수가 아니었나), 자리를 고르는 동안의 안내, 큰 공 옆의 한 낱말.
    /// 치는 동안 할당하지 않는다: 줄마다 글을 만들어 두고 비치기만 바꾼다 (BoardLines 와 같다).
    /// </summary>
    public sealed class CaromLines : MonoBehaviour
    {
        private const float NewsSeconds = 1.8f;

        // 까닭은 눈이 당구대에 가 있을 때 뜬다. 더 오래 둔다.
        private const float ReasonSeconds = 3f;
        private const int Words = 5;
        private const int Games = 2;

        [SerializeField] private CaromScene _table;

        [Tooltip("Every rival from the easiest: one line for Four, one for Three.")]
        [SerializeField] private TMP_Text[] _habits;

        [Tooltip("The three of Four, then the three of Three.")]
        [SerializeField] private TMP_Text[] _lessons;
        [SerializeField] private TMP_Text _threeCushions;
        [SerializeField] private TMP_Text _solved;

        [Tooltip("The lessons are over and the first match is next.")]
        [SerializeField] private TMP_Text _ready;

        [Tooltip("My miss would have scored with a little more power.")]
        [SerializeField] private TMP_Text _soft;

        [Tooltip("Said once, when a paw first pulls a ball.")]
        [SerializeField] private TMP_Text _pulled;

        [Tooltip("Mine, then the rival's. So are the rest.")]
        [SerializeField] private TMP_Text[] _points;
        [SerializeField] private TMP_Text[] _noBalls;
        [SerializeField] private TMP_Text[] _oneBalls;
        [SerializeField] private TMP_Text[] _rivalBalls;
        [SerializeField] private TMP_Text[] _heldBalls;

        [Tooltip("One, two, three short.")]
        [SerializeField] private TMP_Text[] _short;
        [SerializeField] private TMP_Text[] _rivalShort;
        [SerializeField] private TMP_Text _seatPrompt;

        [Tooltip("Centre, follow, draw, left, right.")]
        [SerializeField] private TMP_Text[] _words;

        // 소식이 없을 때의 줄: 첫 샷까지의 상대의 버릇이나, 연습이 가르치는 것
        private TMP_Text _base;

        // 삼구의 칠판은 겨누는 동안 쿠션의 알이 쓴다. 버릇의 줄은 그 앞에 잠깐 비치고 물러난다.
        private TMP_Text _waiting;
        private bool _isBaseShown;
        private TMP_Text _news;
        private bool _isOfMyShot;
        private bool _hasSaidPull;
        private float _left;
        private int _word = -1;
        private Vector2 _wordPlace;

        private void OnEnable()
        {
            _table.Happened += OnHappened;
        }

        private void OnDisable()
        {
            _table.Happened -= OnHappened;
        }

        private void LateUpdate()
        {
            _left -= Time.deltaTime;
            if (_news != null && _left <= 0f)
            {
                EndNews();
                SayWaiting();
            }

            ShowBase();
            FollowTip();
        }

        /// <summary>새 판이다. 첫 샷까지 그 상대의 버릇의 줄이 선다. 판을 열기 전에 부른다.</summary>
        public void Begin(int rival, CaromGame game)
        {
            TMP_Text habit = _habits[rival * Games + (int)game];
            Begin(game == CaromGame.Four ? habit : null);
            _waiting = game == CaromGame.Three ? habit : null;
        }

        /// <summary>그 연습이 가르치는 한 줄이 선다. 연습을 놓기 전에 부른다.</summary>
        public void BeginLesson(int lesson) => Begin(_lessons[lesson]);

        /// <summary>연습이 끝났고 이제 진짜 판이라고 말한다. 다음 판이 열릴 때까지 선다.</summary>
        public void SayReady() => Say(_ready, float.PositiveInfinity);

        private void Begin(TMP_Text line)
        {
            foreach (TMP_Text[] lines in new[] { _habits, _lessons, _points, _noBalls, _oneBalls, _rivalBalls, _heldBalls, _short, _rivalShort, _words, new[] { _threeCushions, _solved, _ready, _soft, _pulled, _seatPrompt } })
            {
                foreach (TMP_Text one in lines) Show(one, false);
            }

            _base = line;
            _waiting = null;
            _isBaseShown = false;
            _news = null;
            _word = -1;
            _table.IsBoardSpoken = false;
        }

        private void OnHappened(CaromMoment moment)
        {
            CaromPlay play = _table.Play;
            switch (moment.Kind)
            {
                case CaromMomentKind.Opened:
                    if (play.Lesson == null && play.Setup.Game == CaromGame.Three && play.Setup.Cushions > 2) Say(_threeCushions, ReasonSeconds);
                    else SayWaiting();
                    break;
                case CaromMomentKind.Struck:
                    _waiting = null;
                    if (moment.Side == CaromPlay.Me) ForgetHabit(play);

                    // 상대는 곧 친다. 읽고 있던 줄은 제 때를 다 채운다. 삼구에서는 그 자리에서 쿠션을 센다.
                    if (moment.Side == CaromPlay.Me || play.Setup.Game == CaromGame.Three) EndNews();
                    break;
                case CaromMomentKind.Scored:
                    if (play.Setup.Game == CaromGame.Four) SayPoint(play);
                    break;
                case CaromMomentKind.Hushed:
                    ForgetHabit(play);
                    if (play.Match.LastShot.Miss != CaromMiss.None) Say(ReasonOf(play), ReasonSeconds);
                    else if (play.Setup.Game == CaromGame.Three) SayPoint(play);
                    _isOfMyShot = moment.Side == CaromPlay.Me;
                    break;
                case CaromMomentKind.Solved:
                    Say(_solved, ReasonSeconds);
                    break;
                case CaromMomentKind.Pawed:
                    SayPull(play, moment.Side);
                    break;
                case CaromMomentKind.RivalAimed:
                    // 상대가 겨누는데 내 샷의 글이 서 있으면 상대의 이야기로 읽힌다
                    if (_isOfMyShot) EndNews();
                    break;
                case CaromMomentKind.SeatAsked:
                    Show(_seatPrompt, true);
                    break;
                case CaromMomentKind.Seated:
                    if (moment.Side == CaromPlay.Me) Show(_seatPrompt, false);
                    break;
            }
        }

        // 이긴 샷은 이어 치지 않는다. 연습은 됐다는 줄이 따로 있다.
        private void SayPoint(CaromPlay play)
        {
            if (play.Lesson == null && play.Match.Phase != CaromPhase.Over) Say(_points[play.Match.LastShot.Shooter], NewsSeconds);
        }

        // 버릇은 판을 열 때의 이야기다. 끝까지 서 있으면 이긴 화면에도 남는다.
        private void ForgetHabit(CaromPlay play)
        {
            if (play.Lesson != null || _base == null) return;
            Show(_base, false);
            _base = null;
        }

        private void SayWaiting()
        {
            if (_waiting == null) return;
            TMP_Text habit = _waiting;
            _waiting = null;
            Say(habit, ReasonSeconds);
        }

        // 안 끌려온 공을 잡기만 한 앞발에는 할 말이 없다
        private void SayPull(CaromPlay play, int side)
        {
            if (_hasSaidPull || play.Lesson != null || !play.Match.PullOf(side).IsMoved) return;
            _hasSaidPull = true;
            Say(_pulled, ReasonSeconds);
        }

        private TMP_Text ReasonOf(CaromPlay play)
        {
            CaromOutcome shot = play.Match.LastShot;
            if (play.WasSoft) return _soft;
            switch (shot.Miss)
            {
                case CaromMiss.NoBall: return _noBalls[shot.Shooter];
                case CaromMiss.OneBall: return _oneBalls[shot.Shooter];
                case CaromMiss.RivalBall: return _rivalBalls[shot.Shooter];
                case CaromMiss.HeldBall: return _heldBalls[shot.Shooter];
                default: return (shot.Shooter == CaromPlay.Me ? _short : _rivalShort)[play.Setup.Cushions - shot.Cushions - 1];
            }
        }

        private void Say(TMP_Text news, float seconds)
        {
            EndNews();
            _news = news;
            _isOfMyShot = false;
            _left = seconds;
            _table.IsBoardSpoken = true;
            Show(news, true);
            ShowBase();
        }

        private void EndNews()
        {
            if (_news == null) return;
            Show(_news, false);
            _news = null;
            _table.IsBoardSpoken = false;
        }

        private void ShowBase()
        {
            bool isShown = _news == null && !_table.IsBoardCounting;
            if (_base == null || isShown == _isBaseShown) return;
            _isBaseShown = isShown;
            Show(_base, isShown);
        }

        private void FollowTip()
        {
            bool isOpen = _table.Play != null && _table.Play.Stage == CaromStage.Aim && _table.IsTipOpen;
            int word = isOpen ? WordOf(_table.Tip) : -1;
            if (word != _word)
            {
                if (_word >= 0) Show(_words[_word], false);
                if (word >= 0) Show(_words[word], true);
                _word = word;
            }

            if (!isOpen) return;
            TableLayout layout = _table.Layout;
            Vector2 place = (_table.TipPlace.Word - layout.Safe.min) / layout.PixelsPerPoint;
            if (place == _wordPlace) return;
            _wordPlace = place;
            for (int i = 0; i < Words; i++) _words[i].rectTransform.anchoredPosition = place;
        }

        // 가장 많이 간 쪽의 낱말 하나
        private static int WordOf(Vector2 tip)
        {
            const int Centre = 0;
            const int Follow = 1;
            const int Draw = 2;
            const int Left = 3;
            const int Right = 4;
            if (tip == Vector2.zero) return Centre;
            if (Mathf.Abs(tip.y) >= Mathf.Abs(tip.x)) return tip.y > 0f ? Follow : Draw;
            return tip.x < 0f ? Left : Right;
        }

        private static void Show(TMP_Text text, bool isShown)
        {
            text.canvasRenderer.SetAlpha(isShown ? 1f : 0f);
        }
    }
}
