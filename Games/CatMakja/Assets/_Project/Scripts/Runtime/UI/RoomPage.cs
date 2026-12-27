using System;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.Core;
using CatGames.Sharing;
using TMPro;

namespace CatGames.CatMakja.UI
{
    /// <summary>
    /// 방 화면 (M2 §3.7, S6b): 코드와 복사, 자리 넷, 털, AI 짝꿍, 코스, 준비와 시작, 시작하지 못하는 까닭. 방의 상태는 방장이 쥐고 이 화면은 청하고 그린다.
    /// 내 편이 왼쪽이고 내 자리가 맨 위다. 칸을 누르면 다음 것으로 바뀐다: 내 자리는 털, 내가 고를 수 있는 AI 자리는 고양이.
    /// 모양 (S7b): 넷까지 모이고 "편 바꾸기" 로 팀을 고른다. 자리 밑의 판이 지금 시작하면 무엇으로 열리는지 (1:1 한 판, 2:2 먼저 2승, 함께 AI 에 맞서기)
    /// 와 그 모양의 귀띔을 보인다. 협동일 때는 귀띔의 자리가 AI 의 수준이고 방장이 눌러 바꾼다.
    /// 방 코드는 방 서비스가 준 글자 그대로라 표에서 오지 않는다 (현지화 규칙의 예외).
    /// 공유 (S6c): 초대 문장 (표의 글 + 코드) 을 기기의 공유 창에 건넨다. 공유 창이 없는 곳 (에디터 등) 에서는 단추가 없고 복사만 있다.
    /// </summary>
    public sealed class RoomPage : MonoBehaviour
    {
        private const int Places = RoomState.SeatCount;
        private const float OffAlpha = 0.5f;

        [Header("Code")]
        [SerializeField] private TMP_Text _code;
        [SerializeField] private Button _copyButton;
        [SerializeField] private Button _shareButton;
        [SerializeField] private LocalizeStringEvent _hostNote;

        [Header("Seats")]
        // 왼쪽 위, 왼쪽 아래 (내 편), 오른쪽 위, 오른쪽 아래 (상대 편)
        [SerializeField] private RoomSeat[] _seats = Array.Empty<RoomSeat>();
        [SerializeField] private Button _courseButton;
        [SerializeField] private LocalizeStringEvent _courseName;
        [SerializeField] private TMP_Text _courseNumber;
        [SerializeField] private GameObject _courseArrow;
        [SerializeField] private Button _seatButton;
        [SerializeField] private CanvasGroup _seatGroup;

        [Header("Mode")]
        [SerializeField] private Button _modeButton;
        [SerializeField] private LocalizeStringEvent _modeTitle;
        [SerializeField] private LocalizeStringEvent _modeHint;
        [SerializeField] private GameObject _modeArrow;

        [Header("Start")]
        [SerializeField] private LocalizeStringEvent _status;
        [SerializeField] private Button _mainButton;
        [SerializeField] private CanvasGroup _mainGroup;
        [SerializeField] private LocalizeStringEvent _mainLabel;
        [SerializeField] private Button _leaveButton;

        // 잠깐 알리는 한 줄이 떠 있는 시간
        [SerializeField] private float _noticeSeconds = 3f;

        [Header("Keys")]
        [SerializeField] private string _hostNoteKey;
        [SerializeField] private string _guestNoteKey;
        [SerializeField] private string _catPrefix;
        [SerializeField] private string _mapPrefix;
        [SerializeField] private string _anyCourseKey;
        [SerializeField] private string _hostTagKey;
        [SerializeField] private string _readyTagKey;
        [SerializeField] private string _pickingTagKey;
        [SerializeField] private string _aiTagKey;
        [SerializeField] private string _startKey;
        [SerializeField] private string _readyKey;
        [SerializeField] private string _unreadyKey;
        [SerializeField] private string _pressReadyKey;
        [SerializeField] private string _waitHostKey;
        [SerializeField] private string _openingKey;
        [SerializeField] private string _busyKey;

        // 앞 경기는 끝났고 결과를 본 사람이 고르는 중이다 (따르는 사람이 방 화면에서 기다릴 때. S7d)
        [SerializeField] private string _choosingKey;
        [SerializeField] private string _lockedKey;

        // 공유 창에 건네는 초대 문장 ({0} 이 코드). 받은 사람이 통째로 붙여 넣어도 코드가 찾아진다 (RoomCodeShape.Find)
        [SerializeField] private string _shareTextKey;

        // RoomShape 의 차례: 지금 모양의 이름과 형식, 그 모양의 귀띔. 협동의 귀띔 자리에는 AI 의 수준이 온다.
        [SerializeField] private string[] _modeKeys = Array.Empty<string>();
        [SerializeField] private string[] _modeHintKeys = Array.Empty<string>();
        [SerializeField] private string _normalLevelKey;
        [SerializeField] private string _gentleLevelKey;

        // RoomStartBlock 의 차례: 방장이 시작하지 못하는 까닭 (None 은 시작할 수 있다는 한 줄)
        [SerializeField] private string[] _blockKeys = Array.Empty<string>();

        // RoomNotice 의 차례 (None 의 자리는 비어 있다)
        [SerializeField] private string[] _noticeKeys = Array.Empty<string>();

        private readonly int[] _shown = new int[Places];
        private readonly Vector3[] _corners = new Vector3[4];
        private RoomDesk _desk;
        private IShareSheet _share;
        private RoomNotice _notice;
        private float _noticeLeft;
        private bool _isLockedShown;

        /// <summary>방에서 나갔다.</summary>
        public event Action Closed;

        private void OnEnable()
        {
            _desk = RoomDeskRunner.Ensure();
            _desk.Changed += Refresh;
            _desk.Noticed += OnNoticed;
            _share = Services.Get<IShareSheet>();
            _shareButton.gameObject.SetActive(_share.IsSupported);
            _copyButton.onClick.AddListener(OnCopyButtonClicked);
            _shareButton.onClick.AddListener(OnShareButtonClicked);
            _courseButton.onClick.AddListener(OnCourseButtonClicked);
            _seatButton.onClick.AddListener(OnSeatButtonClicked);
            _modeButton.onClick.AddListener(OnModeButtonClicked);
            _mainButton.onClick.AddListener(OnMainButtonClicked);
            _leaveButton.onClick.AddListener(OnLeaveButtonClicked);
            _seats[0].Button.onClick.AddListener(OnFirstSeatClicked);
            _seats[1].Button.onClick.AddListener(OnSecondSeatClicked);
            _seats[2].Button.onClick.AddListener(OnThirdSeatClicked);
            _seats[3].Button.onClick.AddListener(OnFourthSeatClicked);
            // 경기 씬에 있던 사이 난 알림 (열지 못한 경기를 거뒀다, 친구가 나갔다): 돌아온 까닭을 보인다
            _notice = _desk.TakeMissedNotice();
            _noticeLeft = _notice != RoomNotice.None ? _noticeSeconds : 0f;
            _isLockedShown = false;
            Refresh();
        }

        private void OnDisable()
        {
            _desk.Changed -= Refresh;
            _desk.Noticed -= OnNoticed;
            _copyButton.onClick.RemoveListener(OnCopyButtonClicked);
            _shareButton.onClick.RemoveListener(OnShareButtonClicked);
            _courseButton.onClick.RemoveListener(OnCourseButtonClicked);
            _seatButton.onClick.RemoveListener(OnSeatButtonClicked);
            _modeButton.onClick.RemoveListener(OnModeButtonClicked);
            _mainButton.onClick.RemoveListener(OnMainButtonClicked);
            _leaveButton.onClick.RemoveListener(OnLeaveButtonClicked);
            _seats[0].Button.onClick.RemoveListener(OnFirstSeatClicked);
            _seats[1].Button.onClick.RemoveListener(OnSecondSeatClicked);
            _seats[2].Button.onClick.RemoveListener(OnThirdSeatClicked);
            _seats[3].Button.onClick.RemoveListener(OnFourthSeatClicked);

            // 방을 떠난다 (경기가 시작했다, 방이 닫혔다, 나갔다): 떠 있는 공유 창을 그 위에 남기지 않는다
            _share.Dismiss();
        }

        private void Update()
        {
            if (_noticeLeft <= 0f) return;
            _noticeLeft -= ScreenClock.Delta;
            if (_noticeLeft <= 0f) Refresh();
        }

        private void Refresh()
        {
            if (_desk.Stage != DeskStage.Joined) return;
            Room room = _desk.Room;
            RoomState state = room.State;
            int me = room.MySeat;
            if (me == RoomState.NoSeat) return;

            _code.text = _desk.Code;
            LineText.Write(_hostNote, room.IsHost ? _hostNoteKey : _guestNoteKey);

            // 내 편이 왼쪽, 내 자리가 맨 위
            int team = RoomState.TeamOf(me);
            int first = team * RoomState.SeatsPerTeam;
            int other = (RoomState.TeamCount - 1 - team) * RoomState.SeatsPerTeam;
            _shown[0] = me;
            _shown[1] = me == first ? first + 1 : first;
            _shown[2] = other;
            _shown[3] = other + 1;
            bool isLobby = state.Phase == RoomPhase.Lobby;
            bool isReady = state.IsReady(me);
            for (int i = 0; i < Places; i++) ShowSeat(_seats[i], room, _shown[i], me, isLobby && !isReady);

            ShowCourse(room, isLobby);
            ShowMode(room, isLobby);
            bool canMove = isLobby && !isReady && OtherTeamSeat(state, me) != RoomState.NoSeat;
            _seatButton.interactable = canMove;
            _seatGroup.alpha = canMove ? 1f : OffAlpha;

            bool canPress = isLobby && (!room.IsHost || room.StartBlock == RoomStartBlock.None);
            _mainButton.interactable = canPress;
            _mainGroup.alpha = canPress ? 1f : OffAlpha;
            LineText.Write(_mainLabel, room.IsHost ? _startKey : (isReady ? _unreadyKey : _readyKey));
            LineText.Write(_status, StatusKey(room, isReady));
        }

        private void ShowSeat(RoomSeat seat, Room room, int index, int me, bool canPick)
        {
            RoomState state = room.State;
            OnlineKitAsset kit = _desk.Kit;
            if (state.IsHuman(index))
            {
                string fur = kit.Furs.GetId(state.Fur(index));
                bool isHost = index == state.SeatOf(HostOf(room));
                string tag = isHost ? _hostTagKey : (state.IsReady(index) ? _readyTagKey : _pickingTagKey);
                seat.Show(kit.Furs.GetLook(fur).Poses.GetSprite(CatPose.Stand), FurNameKey(state, index, fur), tag, index == me, index == me && canPick);
                return;
            }

            // 친구를 기다리는 동안 빈 편의 고양이들은 잔다
            PersonaAsset cat = kit.Menu.GetCat(state.Mate(index));
            bool isAsleep = state.PeopleOn(RoomState.TeamOf(index)) == 0 && state.PeopleCount < RoomRules.OpenPeople;
            seat.Show(
                cat.Look.Poses.GetSprite(isAsleep ? CatPose.Sleep : CatPose.Stand), _catPrefix + cat.PersonaName, _aiTagKey, false,
                canPick && NextMate(room, index) != RoomState.NoMate);
        }

        private void ShowCourse(Room room, bool isLobby)
        {
            RoomState state = room.State;
            bool isAny = state.Course == RoomState.AnyCourse;
            _courseNumber.gameObject.SetActive(!isAny);
            if (isAny)
            {
                LineText.Write(_courseName, _anyCourseKey);
            }
            else
            {
                CourseAsset course = _desk.Kit.Menu.GetCourse(state.Course);
                LineText.Write(_courseName, _mapPrefix + course.Map);
                _courseNumber.text = NumberText.Whole(_desk.Kit.Menu.NumberInMap(course));
            }

            bool canPick = isLobby && room.IsHost;
            _courseButton.interactable = canPick;
            _courseArrow.SetActive(canPick);
        }

        // 지금 시작하면 무엇으로 열리는가. 협동이면 둘째 줄이 AI 의 수준이고 방장에게만 화살이 있다.
        private void ShowMode(Room room, bool isLobby)
        {
            RoomState state = room.State;
            RoomShape shape = RoomPlans.ShapeOf(state);
            bool isCoop = shape == RoomShape.Coop;
            LineText.Write(_modeTitle, _modeKeys[(int)shape]);
            LineText.Write(_modeHint, isCoop ? (state.IsGentle ? _gentleLevelKey : _normalLevelKey) : _modeHintKeys[(int)shape]);
            bool canPick = isCoop && isLobby && room.IsHost;
            _modeButton.interactable = canPick;
            _modeArrow.SetActive(canPick);
        }

        // 맨 아래 한 줄: 방금 알린 일이 먼저고, 그다음이 지금 무엇을 기다리는가다
        private string StatusKey(Room room, bool isReady)
        {
            if (_noticeLeft > 0f) return _isLockedShown ? _lockedKey : _noticeKeys[(int)_notice];
            RoomState state = room.State;
            if (_desk.HasPendingMatch) return _openingKey;
            if (state.Phase == RoomPhase.Result) return _choosingKey;
            if (state.Phase != RoomPhase.Lobby) return _busyKey;
            RoomStartBlock block = room.StartBlock;
            if (room.IsHost || block == RoomStartBlock.ModeClosed) return _blockKeys[(int)block];
            return isReady ? _waitHostKey : _pressReadyKey;
        }

        // 같은 털을 고른 사람이 또 있으면 자리 차례로 번호를 붙인다 (경기의 중계가 부르는 이름과 같다: OnlineCast.NumberOf)
        private static string FurNameKey(RoomState state, int seat, string fur)
        {
            string key = CastNames.FurKeyPrefix + fur;
            int before = 0;
            int others = 0;
            for (int other = 0; other < Places; other++)
            {
                if (other == seat || !state.IsHuman(other) || state.Fur(other) != state.Fur(seat)) continue;
                others++;
                if (other < seat) before++;
            }

            return others > 0 ? key + "." + NumberText.Whole(before + 1) : key;
        }

        private static int HostOf(Room room)
        {
            return room.IsHost ? room.LocalId : room.HostId;
        }

        // 그 AI 자리에 내가 다음으로 고를 수 있는 고양이. 없으면 NoMate.
        private static int NextMate(Room room, int seat)
        {
            int count = room.Limits.MateCount;
            int now = room.State.Mate(seat);
            for (int step = 1; step < count; step++)
            {
                int mate = (now + step) % count;
                if (room.Can(RoomAsk.Mate, seat, mate) == RoomAnswer.Ok) return mate;
            }

            return RoomState.NoMate;
        }

        // 다른 편의 빈자리. 팀 안의 자리는 뜻이 없어 (누가 달릴지는 판마다 방장이 정한다) 옮긴다는 것은 편을 바꾼다는 것이다. 다 찼으면 NoSeat.
        private static int OtherTeamSeat(RoomState state, int me)
        {
            int first = (RoomState.TeamCount - 1 - RoomState.TeamOf(me)) * RoomState.SeatsPerTeam;
            for (int seat = first; seat < first + RoomState.SeatsPerTeam; seat++)
            {
                if (!state.IsHuman(seat)) return seat;
            }

            return RoomState.NoSeat;
        }

        private void Tell(RoomAnswer answer)
        {
            if (answer != RoomAnswer.Locked) return;
            _isLockedShown = true;
            _noticeLeft = _noticeSeconds;
            Refresh();
        }

        private void OnNoticed(RoomNotice notice)
        {
            _notice = notice;
            _isLockedShown = false;
            _noticeLeft = _noticeSeconds;
            Refresh();
        }

        private void OnSeatClicked(int place)
        {
            if (_desk.Stage != DeskStage.Joined) return;
            Room room = _desk.Room;
            int seat = _shown[place];
            if (seat == room.MySeat)
            {
                Tell(room.AskFur((room.State.Fur(seat) + 1) % room.Limits.FurCount));
                return;
            }

            if (room.State.IsHuman(seat)) return;
            int mate = NextMate(room, seat);
            if (mate != RoomState.NoMate) Tell(room.AskMate(seat, mate));
        }

        private void OnFirstSeatClicked()
        {
            OnSeatClicked(0);
        }

        private void OnSecondSeatClicked()
        {
            OnSeatClicked(1);
        }

        private void OnThirdSeatClicked()
        {
            OnSeatClicked(2);
        }

        private void OnFourthSeatClicked()
        {
            OnSeatClicked(3);
        }

        // 코드를 메신저에 붙여 넣을 수 있게 담는다 (공유 시트는 S6c)
        private void OnCopyButtonClicked()
        {
            if (_desk.Stage != DeskStage.Joined) return;
            Services.Get<IClipboard>().Text = _desk.Code;
            _desk.Notify(RoomNotice.CodeCopied);
        }

        // 초대 문장을 기기의 공유 창에 건넨다. 창은 단추의 자리에서 뜬다 (iPad 의 말풍선). 떠 있는 동안 또 눌러도 창은 하나다.
        // 닫힌 뒤에 할 일은 없다: 보냈는지는 알 수 없고 (그래서 보냈다고 말하지 않는다), 방은 그대로다.
        private void OnShareButtonClicked()
        {
            if (_desk.Stage != DeskStage.Joined || _share.IsOpen) return;
            ((RectTransform)_shareButton.transform).GetWorldCorners(_corners);
            Rect place = Rect.MinMaxRect(_corners[0].x, _corners[0].y, _corners[2].x, _corners[2].y);
            _share.Share(LineText.Read(_shareTextKey, _desk.Code), ShareAnchor.FromScreen(place, Screen.width, Screen.height));
        }

        // 아무 코스나 → 첫 코스 → … → 마지막 코스 → 아무 코스나
        private void OnCourseButtonClicked()
        {
            if (_desk.Stage != DeskStage.Joined) return;
            Room room = _desk.Room;
            RoomLimits limits = room.Limits;
            int at = -1;
            for (int i = 0; i < limits.CourseCount; i++)
            {
                if (limits.CourseAt(i) == room.State.Course) at = i;
            }

            room.SetCourse(at + 1 < limits.CourseCount ? limits.CourseAt(at + 1) : RoomState.AnyCourse);
        }

        private void OnSeatButtonClicked()
        {
            if (_desk.Stage != DeskStage.Joined) return;
            Room room = _desk.Room;
            int seat = OtherTeamSeat(room.State, room.MySeat);
            if (seat != RoomState.NoSeat) Tell(room.AskSeat(seat));
        }

        // 협동의 AI: 보통 ↔ 순한 맛. 방장만 바꾼다 (손님에게는 화살이 없다).
        private void OnModeButtonClicked()
        {
            if (_desk.Stage != DeskStage.Joined) return;
            Room room = _desk.Room;
            if (room.IsHost && room.State.IsCoop) room.SetGentle(!room.State.IsGentle);
        }

        private void OnMainButtonClicked()
        {
            if (_desk.Stage != DeskStage.Joined) return;
            Room room = _desk.Room;
            if (room.IsHost) room.Start();
            else room.AskReady(!room.State.IsReady(room.MySeat));
        }

        private void OnLeaveButtonClicked()
        {
            _desk.Leave();
            Closed?.Invoke();
        }
    }
}
