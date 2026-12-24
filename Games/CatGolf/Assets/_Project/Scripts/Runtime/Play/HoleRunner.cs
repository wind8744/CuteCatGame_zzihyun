using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Play
{
    /// <summary>한 홀을 씬에 잇는다: 누르는 판의 손가락, 화면의 시간, 앱의 수명. 진행은 HolePlay 가 한다.</summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class HoleRunner : MonoBehaviour
    {
        // EventSystem 이 이번 프레임의 손가락을 나눠 준 뒤에 시간을 보낸다. 그래야 누름이 한 프레임 늦지 않는다.
        private const int ExecutionOrder = 100;

        [SerializeField] private ShotTuningAsset _tuning;
        [SerializeField] private FeelSettingsAsset _feel;
        [SerializeField] private AimPad _pad;

        private readonly RoomMaker _maker = new RoomMaker();
        private bool _isAutoSlowOn = true;
        private bool _isSlowerOn;
        private bool _isPullForward;
        private MomentWatch _watch;

        /// <summary>열린 홀. 열기 전에는 null 이다.</summary>
        public HolePlay Play { get; private set; }

        /// <summary>미리 만드는 방 (테스트가 들여다본다).</summary>
        internal RoomMaker Maker => _maker;

        /// <summary>함께 굴러가는 어제의 나. 없으면 null 이다.</summary>
        public GhostPlay Ghost { get; private set; }

        /// <summary>판이 끊긴 횟수: 멈춤, 다시 하기, 새 홀. 누른 때와 다르면 그 손가락은 지난 판의 것이다.</summary>
        public int Turn { get; private set; }

        /// <summary>1 mm 의 픽셀 수. 테스트와 캡처가 폰의 촘촘함으로 바꿔 끼운다.</summary>
        public float PixelsPerMillimeter { get; internal set; }

        /// <summary>저절로 느려지기 (설정). 다음 홀에도 이어진다.</summary>
        public bool IsAutoSlowOn
        {
            get => _isAutoSlowOn;
            set
            {
                _isAutoSlowOn = value;
                if (Play != null) Play.IsAutoSlowOn = value;
            }
        }

        /// <summary>더 느리게 (설정). 다음 홀에도 이어진다.</summary>
        public bool IsSlowerOn
        {
            get => _isSlowerOn;
            set
            {
                _isSlowerOn = value;
                if (Play != null) Play.IsSlowerOn = value;
            }
        }

        /// <summary>당기는 방향 (설정). 다음 홀에도 이어진다.</summary>
        public bool IsPullForward
        {
            get => _isPullForward;
            set
            {
                _isPullForward = value;
                if (Play != null) Play.IsPullForward = value;
            }
        }

        /// <summary>이번 프레임에 일어난 일. 시간이 흐른 바로 뒤, 그리기(LateUpdate) 앞에 알린다.</summary>
        public event Action<GolfMoment> Happened;

        /// <summary>공이 들어간 뒤 판을 눌렀다.</summary>
        public event Action TouchedAfterHole;

        private void Awake()
        {
            PixelsPerMillimeter = ScreenRuler.PixelsPerMillimeter;
        }

        private void OnEnable()
        {
            _pad.Pressed += OnPadPressed;
            _pad.Moved += OnPadMoved;
            _pad.Released += OnPadReleased;
            _pad.Lost += OnPadLost;
        }

        private void OnDisable()
        {
            _pad.Pressed -= OnPadPressed;
            _pad.Moved -= OnPadMoved;
            _pad.Released -= OnPadReleased;
            _pad.Lost -= OnPadLost;
        }

        private void Update()
        {
            if (Play == null) return;
            Play.Advance(Time.deltaTime);
            _watch.Step();
            Ghost?.Follow(Play);

            // 쥔 채 공이 섰으면 그 손가락을 잊는다. 다른 손가락이 바로 겨눌 수 있다.
            if (!Play.IsHeld) _pad.Forget();
        }

        private void OnDestroy()
        {
            _maker.Forget();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) Play?.Suspend();
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Play?.Suspend();
        }

        /// <summary>그 배치의 방을 뒤에서 미리 만들기 시작한다. 하던 홀은 그대로다.</summary>
        /// <param name="text">배치의 글 (HoleAsset.Text).</param>
        public void Prepare(string text)
        {
            _maker.Prepare(text, _tuning.ToTuning());
        }

        /// <summary>미리 만들던 방을 버린다.</summary>
        public void ForgetPrepared()
        {
            _maker.Forget();
        }

        /// <summary>그 배치의 홀을 연다. 미리 만든 방이면 곧바로 열리고, 아니면 여기서 만든다.</summary>
        public void Open(string text, bool showsWholePath)
        {
            if (_maker.TryTake(text, out HoleRoom room)) Open(room, showsWholePath);
            else Open(HoleText.Parse(text), showsWholePath);
        }

        /// <summary>홀을 연다. 고양이의 길 표를 만드느라 0.2초까지 걸린다.</summary>
        public void Open(HoleData hole, bool showsWholePath)
        {
            Open(new HoleRoom(hole, _tuning.ToTuning()), showsWholePath);
        }

        /// <summary>열린 홀에 어제의 나를 붙인다. null 이면 뗀다. 기록대로 다시 굴러가지 않으면 붙이지 않고 false 다.</summary>
        public bool TryFollow(IReadOnlyList<StrokeRecord> yesterday)
        {
            Ghost = yesterday == null ? null : GhostPlay.Create(Play, yesterday);
            return yesterday == null || Ghost != null;
        }

        /// <summary>쥔 손가락을 놓는다 (일시정지). 톡도 덮치기도 나가지 않고 기회는 남는다.</summary>
        public void Drop()
        {
            Turn++;
            _pad.Forget();
            Play?.Drop();
        }

        /// <summary>첫 타로 되돌린다. 쥐고 있던 손가락은 떼었다 다시 대야 듣는다.</summary>
        public void Restart()
        {
            Turn++;
            _pad.Forget();
            Play.Restart();
        }

        private void Open(HoleRoom room, bool showsWholePath)
        {
            Turn++;
            _maker.Forget();
            _pad.Forget();
            Play = new HolePlay(room, _feel, showsWholePath) { IsAutoSlowOn = _isAutoSlowOn, IsSlowerOn = _isSlowerOn, IsPullForward = _isPullForward };
            Ghost = null;
            _watch = new MomentWatch(Play);
            _watch.Happened += OnHappened;
        }

        private void OnHappened(GolfMoment moment)
        {
            Happened?.Invoke(moment);
        }

        private void OnPadPressed(Vector2 point)
        {
            if (Play == null) return;
            if (Play.Session.IsHoled) TouchedAfterHole?.Invoke();
            else Play.Press(point / PixelsPerMillimeter, Time.realtimeSinceStartupAsDouble);
        }

        private void OnPadMoved(Vector2 point)
        {
            Play?.Move(point / PixelsPerMillimeter, Time.realtimeSinceStartupAsDouble);
        }

        private void OnPadReleased(Vector2 point)
        {
            Play?.Release(point / PixelsPerMillimeter, Time.realtimeSinceStartupAsDouble);
        }

        private void OnPadLost()
        {
            Play?.Drop();
        }
    }
}
