using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.View;
using CatGames.Core.Audio;

namespace CatGames.CatPool.Audio
{
    /// <summary>
    /// 옆 당구대의 곡 (TableMusic 과 같은 짜임). 구슬판에서는 다 들리고, 판에서는 작게, 구르면 가라앉고, 친 공이 둘째 공에 가장 가까워지는 때에 꼭 0 이 된다.
    /// 닿는 샷이든 비껴가는 샷이든 똑같다: 곡은 결과를 먼저 말하지 않고, 종이 울리거나 안 울린다. 샷이 끝날 때까지 조용하다가 천천히 돌아온다.
    /// </summary>
    public sealed class CaromMusic : MonoBehaviour
    {
        // 끝난 판이나 연습의 짧은 가락이 끝날 때까지
        private const float JingleSeconds = 2.4f;
        private const float SolvedSeconds = 1.4f;

        // 섞는 버퍼만큼 늦게 들리므로 그만큼 먼저 다 가라앉는다 (초)
        private const float HushMargin = 0.03f;

        [SerializeField] private CaromScene _table;
        [SerializeField] private SoundSetAsset _set;

        private SoundPlayer _player;
        private float _level = 1f;
        private double _closest;

        /// <summary>곡이 가려는 크기의 몫. 0 이면 정적이다.</summary>
        public float Level => _level;

        /// <summary>이 샷에서 곡이 다 가라앉는 때 (친 때부터의 초).</summary>
        internal double Closest => _closest;

        private void Start()
        {
            _player = GameAudio.EnsureStarted();
        }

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
            Follow(_table.Play);
            _player.PlayMusic(_set.Night, _set.SongVolume * _level, true, _set.ChangeSeconds);
        }

        private void OnHappened(CaromMoment moment)
        {
            if (moment.Kind == CaromMomentKind.Struck) _closest = ClosestApproach.TimeOf(_table.Play.Record, _table.Play.Setup);
        }

        private void Follow(CaromPlay play)
        {
            if (play == null)
            {
                Go(1f, _set.ReturnSeconds);
                return;
            }

            switch (play.Stage)
            {
                case CaromStage.Roll:
                    // 첫 공에 닿기 전에는 기다린다: 미리 가라앉으면 곧 닿을 것을 곡이 먼저 말한다
                    bool isDue = play.FirstTouched != CaromBalls.None || _closest >= play.Record.Duration;
                    float left = (float)((_closest - play.StageTime) / play.RateOf(_table.Hand.IsHurrying)) - HushMargin;
                    if (_level == 0f || (isDue && left <= _set.HushSeconds)) Sink(left);
                    else Go(_set.RollLevel, _set.SinkSeconds);
                    break;
                case CaromStage.Hush:
                    Go(0f, HushMargin);
                    break;
                case CaromStage.Over:
                    float wait = play.Lesson == null ? JingleSeconds : SolvedSeconds;
                    if (play.WatchTime <= 0.0 || play.StageTime >= wait) Go(_set.CalmLevel, _set.ReturnSeconds);
                    break;
                default:
                    Go(_set.CalmLevel, _set.ReturnSeconds);
                    break;
            }
        }

        // 남은 때에 맞춰 프레임마다 다시 잰다: 도중에 빨리 감기 시작해도 그때까지 0 이 된다
        private void Sink(float left)
        {
            _level = 0f;
            _player.SetMusicVolume(0f, Mathf.Max(0f, left));
        }

        private void Go(float level, float seconds)
        {
            if (level == _level) return;
            _level = level;
            _player.SetMusicVolume(_set.SongVolume * level, seconds);
        }
    }
}
