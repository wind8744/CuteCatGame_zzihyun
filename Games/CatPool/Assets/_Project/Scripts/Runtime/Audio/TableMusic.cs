using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.View;
using CatGames.Core.Audio;

namespace CatGames.CatPool.Audio
{
    /// <summary>
    /// Game 씬의 곡과 비 (허브 §15). 벽시계에서는 다 들리고, 판에서는 작게, 구르면 가라앉고, 마지막 공이 멎는 때에 꼭 0 이 되어 툭까지 조용하다가 천천히 돌아온다.
    /// 엔딩은 밤의 곡을 거두고, 불이 켜지는 때에 아침의 곡으로 바꾼다. 비 오는 두 판의 창밖 빗소리도 같은 몫을 따른다: 정적에는 아무것도 없다.
    /// </summary>
    public sealed class TableMusic : MonoBehaviour
    {
        private const int RainSlot = 0;

        // 끝난 판의 짧은 가락이 끝날 때까지
        private const float JingleSeconds = 2.4f;
        private const float SolvedSeconds = 1.4f;

        // 다 가라앉은 뒤 공이 멎기까지의 여유 (초)
        private const float HushMargin = 0.05f;

        [SerializeField] private GameTable _table;
        [SerializeField] private SoundSetAsset _set;

        private SoundPlayer _player;
        private float _level = 1f;
        private bool _isSilentScene;

        /// <summary>곡이 가려는 크기의 몫. 0 이면 정적이다.</summary>
        public float Level => _level;

        private void Start()
        {
            _player = GameAudio.EnsureStarted();
        }

        private void LateUpdate()
        {
            if (_table.HasScene)
            {
                FollowScene();
                return;
            }

            _isSilentScene = false;
            Follow(_table.Play);
            _player.PlayMusic(_set.Night, _set.SongVolume * _level, true, _set.ChangeSeconds);
            FollowRain(_table.Play);
        }

        private void FollowScene()
        {
            if (_player.GetAmbient(RainSlot) != null) _player.StopAmbient(RainSlot, _set.ChangeSeconds);
            if (!_table.IsEnding)
            {
                Go(_set.CalmLevel, _set.ReturnSeconds);
                _player.PlayMusic(_set.Night, _set.SongVolume * _level, true, _set.ChangeSeconds);
                return;
            }

            if (_table.SceneTime >= EndingBeats.Light)
            {
                _level = 1f;
                _player.PlayMusic(_set.Morning, _set.SongVolume, true, _set.ChangeSeconds);
                return;
            }

            // 열쇠가 돌면 밤이 끝난다. 불이 켜질 때까지 조용하다.
            if (_isSilentScene) return;
            _isSilentScene = true;
            _player.StopMusic(_set.ChangeSeconds);
        }

        private void Follow(MatchPlay play)
        {
            if (play == null)
            {
                Go(1f, _set.ReturnSeconds);
                return;
            }

            switch (play.Stage)
            {
                case PlayStage.Roll:
                    // 빨리 감으면 멎는 때도 당겨진다. 한 번 가라앉기 시작했으면 손을 떼어 늦춰져도 다시 떠오르지 않는다.
                    float left = (float)(play.Record.Duration - play.StageTime) / (_table.Hand.IsHurrying ? _table.Feel.Fast : 1f) - HushMargin;
                    if (_level == 0f || left <= _set.HushSeconds) Sink(left);
                    else Go(_table.IsTeetering ? _set.TeeterLevel : _set.RollLevel, _set.SinkSeconds);
                    break;
                case PlayStage.Hush:
                case PlayStage.Tap:
                    Go(0f, HushMargin);
                    break;
                case PlayStage.Over:
                    float wait = play.Problem == null ? JingleSeconds : play.IsSolved ? SolvedSeconds : 0f;
                    if (play.WatchTime <= 0.0 || play.StageTime >= wait) Go(_set.CalmLevel, _set.ReturnSeconds);
                    break;
                default:
                    Go(_set.CalmLevel, _set.ReturnSeconds);
                    break;
            }
        }

        // 남은 때에 맞춰 프레임마다 다시 잰다: 도중에 빨리 감기 시작해도 멎기 전에 0 이 된다
        private void Sink(float left)
        {
            _level = 0f;
            _player.SetMusicVolume(0f, Mathf.Max(0f, left));
            _player.SetAmbientVolume(RainSlot, 0f, Mathf.Max(0f, left));
        }

        private void Go(float level, float seconds)
        {
            if (level == _level) return;
            _level = level;
            _player.SetMusicVolume(_set.SongVolume * level, seconds);
            _player.SetAmbientVolume(RainSlot, RainVolume * level, seconds);
        }

        private float RainVolume => _set.Get(PoolSoundId.Rain).Volume;

        private void FollowRain(MatchPlay play)
        {
            AudioClip clip = _set.Get(PoolSoundId.Rain).GetClip(0);
            bool isRaining = play != null && _table.Sky == NightSky.Rain;
            bool isHeard = _player.GetAmbient(RainSlot) == clip;
            if (isRaining && !isHeard) _player.PlayAmbient(RainSlot, clip, RainVolume * _level, _set.ChangeSeconds);
            else if (!isRaining && isHeard) _player.StopAmbient(RainSlot, _set.ChangeSeconds);
        }
    }
}
