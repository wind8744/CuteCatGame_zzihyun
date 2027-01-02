#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>무슨 소리가 언제 났는지 적으며 판을 치는 시험의 바탕.</summary>
    public abstract class SoundTestBase : MatchTestBase
    {
        private readonly SoundLog _log = new SoundLog();

        internal List<HeardSound> Sounds => _log.Sounds;
        internal static SoundSetAsset Set => SoundLog.Set;

        [TearDown]
        public void GiveGapsBack()
        {
            _log.GiveBack();
        }

        /// <summary>재생기가 내는 소리를 모두 적기 시작한다.</summary>
        protected void Listen() => _log.Listen();

        protected int CountOf(params string[] names) => Sounds.Count(sound => names.Contains(sound.Name));

        /// <summary>봇이 고른 대로 바로 정한다. 정할 것이 없으면 아무 일도 없다.</summary>
        internal void Act(PoolBot mind)
        {
            if (Play.Stage == PlayStage.Seat)
            {
                Play.Sit(mind.ChooseSeat(Play.Match));
            }
            else if (Play.Stage == PlayStage.Aim)
            {
                Shot shot = mind.Tremble(Play.Match, mind.ChooseShot(Play.Match));
                Play.Aim(shot.DirectionX, shot.DirectionY);
                Play.Shoot(shot.Speed / Play.Setup.Tuning.MaxSpeed);
            }
        }
    }
}
#endif
