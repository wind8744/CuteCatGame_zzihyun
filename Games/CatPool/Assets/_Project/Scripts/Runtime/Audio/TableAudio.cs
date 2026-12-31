using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;

namespace CatGames.CatPool.Audio
{
    /// <summary>
    /// 당구대의 소리 (허브 §13): 판에서 일어난 일을 듣고, 겨누는 손과 앞발과 장면의 때를 보고 낸다. 아무것도 정하지 않는다.
    /// 부딪힘은 한 프레임의 것을 모아 HitMix 가 고른다. 소리의 높이는 빨리 감기와 상관없다. 판을 치는 동안 할당이 없다.
    /// </summary>
    public sealed class TableAudio : MonoBehaviour
    {
        // 멎었다 돌아온 앱이 밀린 소리를 한꺼번에 내지 않게 한다 (초)
        private const float LongestFrame = 0.1f;
        private const float WidestPan = 0.3f;

        private const float RattleAfterTap = 0.1f;
        private const float RollAfterPot = 0.14f;
        private const float CatchAfterTap = 0.32f;

        // 점수의 발자국이 칸에 닿기까지 (PipView 가 나는 때)
        private const float MarkAfterScore = 0.5f;
        private const float LineAfterNews = 0.05f;
        private const float JingleAfterEnd = 0.15f;
        private const float TickSeconds = 0.5f;
        private const float LeastTickGap = 0.2f;

        [SerializeField] private GameTable _table;
        [SerializeField] private SoundSetAsset _set;

        private readonly HitMix _hits = new HitMix();
        private SoundQueue _later;
        private SceneSounds _scene;
        private MatchPlay _play;
        private bool _isBrushed;
        private float _sinceTick;
        private int _aimed = BallSet.None;
        private double _off;
        private int _cell;

        private void Awake()
        {
            _later = new SoundQueue(_set);
            _scene = new SceneSounds(_set);
        }

        private void Start()
        {
            _set.Prepare(GameAudio.EnsureStarted());
        }

        private void OnEnable()
        {
            _table.Happened += OnHappened;
        }

        private void OnDisable()
        {
            _table.Happened -= OnHappened;
        }

        // GameTable 이 Update 에서 이 프레임의 일을 다 알린 뒤다
        private void LateUpdate()
        {
            float seconds = Mathf.Min(LongestFrame, Time.deltaTime);
            _scene.Tick(_table);
            if (_table.Play != _play) Turn(_table.Play);
            PlayHits();
            if (_play == null)
            {
                _hits.Begin(seconds);
                return;
            }

            bool isHushed = _play.Stage == PlayStage.Hush;
            _later.Tick(seconds, isHushed);
            FollowClock(seconds);
            FollowPaw();
            FollowAim();
            FollowPull();
            _hits.Begin(seconds);
        }

        // 판이 바뀌었다: 앞 판의 남은 소리를 잇지 않는다
        private void Turn(MatchPlay play)
        {
            _play = play;
            _later.Clear();
            _aimed = BallSet.None;
            _cell = 0;
            _isBrushed = false;
        }

        private void OnHappened(PlayMoment moment)
        {
            MatchPlay play = _table.Play;
            if (play != _play) Turn(play);
            float pan = PanOf(play, moment.X);
            var strength = (float)(moment.Speed / play.Setup.Tuning.MaxSpeed);
            switch (moment.Kind)
            {
                case PlayMomentKind.Struck:
                    _set.Play(PoolSoundId.PawStrike, Mathf.Lerp(0.35f, 1f, strength), 1f, pan);
                    _hits.AddBall(strength, pan);
                    break;
                case PlayMomentKind.BallHit:
                    _hits.AddBall(strength, pan);
                    break;
                case PlayMomentKind.CushionHit:
                    _hits.AddCushion(strength, pan);
                    break;
                case PlayMomentKind.SoftHit:
                    _set.Play(PoolSoundId.Belly, Mathf.Lerp(0.4f, 1f, Mathf.Sqrt(strength)), 1f, pan);
                    break;
                case PlayMomentKind.Pocketed:
                    _set.Play(PoolSoundId.Rattle, 1f, 1f, pan);
                    _later.Add(PoolSoundId.RollDown, RollAfterPot, 1f, pan, true);
                    if (moment.Ball != BallSet.Cue) _later.Add(PoolSoundId.ChalkMark, MarkAfterScore, 1f, 0f, true);
                    break;
                case PlayMomentKind.Hushed:
                    Tick(LeastTickGap);
                    break;
                case PlayMomentKind.Tapped:
                    Tap(play, moment, pan);
                    break;
                case PlayMomentKind.Again:
                case PlayMomentKind.AgainLost:
                case PlayMomentKind.TurnSpent:
                    _later.Add(PoolSoundId.ChalkLine, LineAfterNews);
                    break;
                case PlayMomentKind.Seated:
                    if (!moment.HasMoved) break;
                    _set.Play(PoolSoundId.HopOff);
                    _later.Add(PoolSoundId.HopOn, _table.Feel.Hop * 0.5f);
                    break;
                case PlayMomentKind.Solved:
                    _later.Add(PoolSoundId.JingleSolved, JingleAfterEnd);
                    break;
                case PlayMomentKind.Won:
                    // 저장된 끝난 판을 다시 연 것이면 이미 들었다
                    if (play.WatchTime <= 0.0) break;
                    _later.Add(moment.Side == MatchPlay.Me ? PoolSoundId.JingleWon : PoolSoundId.JingleLost, JingleAfterEnd);
                    break;
            }
        }

        private void Tap(MatchPlay play, in PlayMoment moment, float pan)
        {
            const float RattleVolume = 0.6f;
            _set.Play(PoolSoundId.Tap, 1f, 1f, pan);
            _later.Add(PoolSoundId.Rattle, RattleAfterTap, RattleVolume, pan);
            if (moment.Ball == BallSet.Cue) return;
            _later.Add(PoolSoundId.ChalkMark, MarkAfterScore);
            bool isCaught = moment.Side == MatchPlay.Me && play.Problem == null && play.Match.LastShot.Shooter == MatchPlay.Rival;
            if (isCaught) _later.Add(PoolSoundId.Catch, CatchAfterTap);
        }

        private void PlayHits()
        {
            _hits.Settle();
            for (int i = 0; i < _hits.Count; i++)
            {
                ref readonly HitSound hit = ref _hits[i];
                _set.Play(hit.Id, hit.Volume, hit.Pitch, hit.Pan);
            }
        }

        // 앞발 끝에 들락 말락 하는 공이 있는 동안 벽시계가 간다
        private void FollowClock(float seconds)
        {
            _sinceTick += seconds;
            if (_play.Stage == PlayStage.Roll && _table.IsTeetering) Tick(TickSeconds);
        }

        private void Tick(float leastGap)
        {
            if (_sinceTick < leastGap) return;
            _sinceTick = 0f;
            _set.Play(PoolSoundId.ClockTick);
        }

        // 허공을 젓기 시작할 때 (MatchView 의 젓기와 같은 때)
        private void FollowPaw()
        {
            bool isSwinging = _play.Stage == PlayStage.Tap && _play.IsTapInVain && _play.TapProgress >= MatchView.VainSwingFrom;
            if (isSwinging && !_isBrushed) _set.Play(PoolSoundId.Brush);
            _isBrushed = isSwinging;
        }

        // 선이 그 공의 한가운데를 지났나: 공이 선의 어느 쪽에 있는지가 바뀐 프레임이다
        private void FollowAim()
        {
            bool isAiming = _play.Stage == PlayStage.Aim && _play.Preview.Hit == ShotEventKind.Ball;
            int ball = isAiming ? _play.Preview.HitIndex : BallSet.None;
            double off = 0.0;
            if (isAiming)
            {
                _play.BallAt(BallSet.Cue, out double cueX, out double cueY);
                _play.BallAt(ball, out double x, out double y);
                off = _play.AimX * (y - cueY) - _play.AimY * (x - cueX);
                bool hasCrossed = _off * off < 0.0 || (off == 0.0 && _off != 0.0);
                if (ball == _aimed && hasCrossed) _set.Play(PoolSoundId.AimTick);
            }

            _aimed = ball;
            _off = off;
        }

        private void FollowPull()
        {
            int cell = _table.PullCell;
            if (cell != _cell && _table.Hand.IsPulling) _set.Play(PoolSoundId.ChalkRub);
            _cell = cell;
        }

        private static float PanOf(MatchPlay play, double x)
        {
            return ((float)(x / play.Setup.Table.Width) * 2f - 1f) * WidestPan;
        }
    }
}
