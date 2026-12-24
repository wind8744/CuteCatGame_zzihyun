using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.Cats;
using CatGames.Core.Audio;

namespace CatGames.CatMakja.Audio
{
    /// <summary>
    /// 경기 중에 이어지는 소리: 구르는 고양이, 타고 가는 청소기, 졸고 있는 고양이, 지나다니는 장치. 프레임마다 판을 보고 켜고 끄고 크기를 맞춘다.
    /// 달리는 중이 아니면 전부 멎는다. 할당하지 않는다.
    /// </summary>
    internal sealed class MatchLoops
    {
        private readonly MatchFeed _match;
        private readonly AudioSetAsset _set;
        private readonly MatchEar _ear;
        private readonly SoundPlayer _player;
        private readonly SoundHandle[] _rolls = new SoundHandle[World.MaxCats];
        private readonly SoundHandle[] _vacuums = new SoundHandle[World.MaxCats];
        private readonly SoundHandle[] _purrs = new SoundHandle[World.MaxCats];
        private SoundHandle _patrol;
        private SoundHandle _giant;
        private float _nextBootStep;

        public MatchLoops(MatchFeed match, AudioSetAsset set, MatchEar ear, SoundPlayer player)
        {
            _match = match;
            _set = set;
            _ear = ear;
            _player = player;
        }

        public void Begin()
        {
            _nextBootStep = 0f;
        }

        public void Stop()
        {
            _player.Stop(_patrol);
            _player.Stop(_giant);
            for (int i = 0; i < _rolls.Length; i++)
            {
                _player.Stop(_rolls[i]);
                _player.Stop(_vacuums[i]);
                _player.Stop(_purrs[i]);
            }
        }

        public void Follow()
        {
            IMatchState state = _match.State;
            IMatchCast cast = _match.Cast;
            World world = state.World;
            bool isRunning = state.Stage == MatchStage.Run;
            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody cat = world.GetCat(i);
                FollowRoll(i, cat, isRunning && cat.State == CatState.Roll);
                Keep(ref _vacuums[i], _set.Get(SoundId.VacuumLoop), isRunning && cat.State == CatState.Ride ? _ear.OfCat(i) : 0f, cat.X);

                // 조는 고양이는 다가가야 들린다: 곁을 지날 때 조심하게 된다
                Keep(ref _purrs[i], cast.PersonaOf(i).Voice.Get(CatVoiceId.Purr), isRunning && state.IsDozing(i) ? _ear.Near(cat.Y) : 0f, cat.X);
            }

            FollowMovers(world, isRunning);
        }

        private void FollowRoll(int index, CatBody cat, bool isRolling)
        {
            if (!isRolling)
            {
                _player.Stop(_rolls[index], _set.RollStopSeconds);
                return;
            }

            float speed = Mathf.Sqrt(cat.Vx * cat.Vx + cat.Vy * cat.Vy);
            float power = Mathf.Clamp01(speed / _set.RollFullSpeed);
            float volume = power * _ear.OfCat(index);
            float pitch = Mathf.Lerp(_set.RollMinPitch, _set.RollMaxPitch, power);
            if (_player.IsPlaying(_rolls[index])) _player.Adjust(_rolls[index], volume, pitch);
            else _rolls[index] = _player.Play(_set.Get(SoundId.CatRoll), volume, pitch, _ear.Pan(cat.X));
        }

        // 순찰 청소기와 거대 털실은 다가올수록 크게 구르고, 장화는 걸음마다 쿵쿵거린다
        private void FollowMovers(World world, bool isRunning)
        {
            float patrol = 0f;
            float patrolX = 0f;
            float giant = 0f;
            float giantX = 0f;
            for (int i = 0; i < world.MoverCount && isRunning; i++)
            {
                Mover mover = world.GetMover(i);
                if (mover.Phase != HazardPhase.Active) continue;
                float near = _ear.Near(mover.Y);
                switch (mover.Kind)
                {
                    case MoverKind.Boot when world.ClockSeconds >= _nextBootStep:
                        _nextBootStep = world.ClockSeconds + _set.BootStepSeconds;
                        if (near > 0f) _player.Play(_set.Get(SoundId.BootStep), near, 1f, _ear.Pan(mover.X));
                        break;
                    case MoverKind.Patrol when near * _set.OthersVolume > patrol:
                        patrol = near * _set.OthersVolume;
                        patrolX = mover.X;
                        break;
                    case MoverKind.GiantYarn when near > giant:
                        giant = near;
                        giantX = mover.X;
                        break;
                }
            }

            Keep(ref _patrol, _set.Get(SoundId.VacuumLoop), patrol, patrolX);
            Keep(ref _giant, _set.Get(SoundId.GiantYarnRoll), giant, giantX);
        }

        // 음량이 있으면 이어 틀고, 0 이면 멎게 한다
        private void Keep(ref SoundHandle handle, SoundCue cue, float volume, float x)
        {
            if (volume <= 0f) _player.Stop(handle, _set.RollStopSeconds);
            else if (_player.IsPlaying(handle)) _player.Adjust(handle, volume, 1f);
            else handle = _player.Play(cue, volume, 1f, _ear.Pan(x));
        }
    }
}
