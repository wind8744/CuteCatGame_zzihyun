using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.View;
using CatGames.Core.Audio;

namespace CatGames.CatPool.Audio
{
    /// <summary>
    /// 옆 당구대의 소리 (TableAudio 와 같은 짜임). S2 에서는 있는 소리로 낸다: 득점의 종과 셈의 음은 S5 가 더한다. 아무것도 정하지 않고, 판을 치는 동안 할당이 없다.
    /// </summary>
    public sealed class CaromAudio : MonoBehaviour
    {
        // 멎었다 돌아온 앱이 밀린 소리를 한꺼번에 내지 않게 한다 (초)
        private const float LongestFrame = 0.1f;
        private const float WidestPan = 0.3f;
        private const float JingleAfterEnd = 0.15f;

        // 쿠션을 세는 음: 한 번에 온음쯤 오른다 (S5 의 소리가 오기 전까지). 고양이 앞이면 두 음이 잇달아 난다.
        private const float SemitonesPerCushion = 2f;
        private const float SemitonesInOctave = 12f;
        private const float SecondNoteAfter = 0.07f;

        [SerializeField] private CaromScene _table;
        [SerializeField] private SoundSetAsset _set;

        private readonly HitMix _hits = new HitMix();
        private SoundQueue _later;
        private int _cell;

        private void Awake()
        {
            _later = new SoundQueue(_set);
        }

        private void Start()
        {
            SoundPlayer player = GameAudio.EnsureStarted();
            _set.Prepare(player);
            player.PlayMusic(_set.Night, _set.SongVolume * _set.CalmLevel, true, _set.ChangeSeconds);
        }

        private void OnEnable()
        {
            _table.Happened += OnHappened;
            _table.TipCentred += OnTipCentred;
        }

        private void OnDisable()
        {
            _table.Happened -= OnHappened;
            _table.TipCentred -= OnTipCentred;
        }

        // CaromScene 이 Update 에서 이 프레임의 일을 다 알린 뒤다
        private void LateUpdate()
        {
            float seconds = Mathf.Min(LongestFrame, Time.deltaTime);
            _hits.Settle();
            for (int i = 0; i < _hits.Count; i++)
            {
                ref readonly HitSound hit = ref _hits[i];
                _set.Play(hit.Id, hit.Volume, hit.Pitch, hit.Pan);
            }

            bool isHushed = _table.Play != null && _table.Play.Stage == CaromStage.Hush;
            _later.Tick(seconds, isHushed);
            int cell = _table.PullCell;
            if (cell != _cell && _table.Hand.IsPulling) _set.Play(PoolSoundId.ChalkRub);
            _cell = cell;
            _hits.Begin(seconds);
        }

        private void OnHappened(CaromMoment moment)
        {
            CaromPlay play = _table.Play;
            float pan = ((float)(moment.X / play.Setup.Table.Width) * 2f - 1f) * WidestPan;
            var strength = (float)(moment.Speed / play.Setup.Tuning.TopSpeed);
            switch (moment.Kind)
            {
                case CaromMomentKind.Opened:
                    _later.Clear();
                    break;
                case CaromMomentKind.Struck:
                    _set.Play(PoolSoundId.PawStrike, Mathf.Lerp(0.35f, 1f, strength), 1f, pan);
                    _hits.AddBall(strength, pan);
                    break;
                case CaromMomentKind.BallHit:
                    _hits.AddBall(strength, pan);
                    break;
                case CaromMomentKind.CushionHit:
                    _hits.AddCushion(strength, pan);
                    break;
                case CaromMomentKind.Scored:
                    _set.Play(PoolSoundId.ChalkMark, 1f, 1f, pan);
                    break;
                case CaromMomentKind.CushionCounted:
                    for (int i = 0; i < moment.Worth; i++) _later.Add(PoolSoundId.AimTick, i * SecondNoteAfter, 1f, pan, false, NoteOf(moment.Cushions - moment.Worth + i));
                    break;
                case CaromMomentKind.CameShort:
                case CaromMomentKind.WrongFirst:
                case CaromMomentKind.RivalTouched:
                    _set.Play(PoolSoundId.Brush, 1f, 1f, pan);
                    break;
                case CaromMomentKind.Pawed:
                    _set.Play(PoolSoundId.Tap, 1f, 1f, pan);
                    break;
                case CaromMomentKind.Seated:
                    if (moment.Other == play.Match.SeatOf(moment.Side)) break;
                    _set.Play(PoolSoundId.HopOff);
                    _later.Add(PoolSoundId.HopOn, _table.Feel.Hop * 0.5f);
                    break;
                case CaromMomentKind.Solved:
                    _later.Add(PoolSoundId.JingleSolved, JingleAfterEnd);
                    break;
                case CaromMomentKind.Won:
                    // 저장된 끝난 판을 다시 연 것이면 이미 들었다
                    if (play.WatchTime <= 0.0) break;
                    _later.Add(play.IsByHand(moment.Side) ? PoolSoundId.JingleWon : PoolSoundId.JingleLost, JingleAfterEnd);
                    break;
            }
        }

        private static float NoteOf(int step) => Mathf.Pow(2f, step * SemitonesPerCushion / SemitonesInOctave);

        private void OnTipCentred() => _set.Play(PoolSoundId.AimTick);
    }
}
