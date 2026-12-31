using System;
using System.Collections.Generic;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.Core.Save;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 판이 나아갈 때마다 저장에 적는다 (허브 §17): 판을 열 때, 누가 치든 치는 순간, 누가 앉든 앉는 순간. 규칙의 판이 바뀌는 때는 이 셋뿐이다.
    /// 치는 순간 적히는 것은 다 멎은 뒤의 판이라, 구르는 동안 앱을 꺼도 샷을 무르지 못한다. 판을 끝낸 샷은 그 밤의 기록까지 한 번에 적어서 두 번 세지 않는다.
    /// </summary>
    public sealed class MatchKeeper
    {
        private readonly SaveSystem _saves;
        private readonly NightBook _night;
        private readonly MatchBook _book;

        public MatchKeeper(SaveSystem saves, NightBook night, MatchBook book)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _night = night ?? throw new ArgumentNullException(nameof(night));
            _book = book ?? throw new ArgumentNullException(nameof(book));
        }

        /// <summary>판에서 일이 일어났다. 일어난 그 자리에서 (다음 프레임이 아니라) 부른다.</summary>
        /// <param name="run">내가 방금 쳤다면 흰 공까지 뛰어나간 길의 발자국.</param>
        public void On(MatchPlay play, int hour, in PlayMoment moment, IReadOnlyList<Footprint> run)
        {
            switch (moment.Kind)
            {
                case PlayMomentKind.Opened:
                    _book.Begin(hour, play.Match);
                    break;
                case PlayMomentKind.Struck:
                    _book.Write(play.Match);
                    if (moment.Side == MatchPlay.Me) _book.AddPrints(run);
                    if (play.Match.Phase == MatchPhase.Over) _night.Finish(hour, play.Match.Winner == MatchPlay.Me, _book.Prints);
                    break;
                case PlayMomentKind.Seated:
                    _book.Write(play.Match);
                    break;
                default:
                    return;
            }

            _saves.Save();
        }

        /// <summary>판을 떠난다. 끝난 판이면 치우고, 하던 판이면 이어 할 수 있게 둔다.</summary>
        public void Leave()
        {
            if (_book.HasMatch && _book.State.Phase == MatchPhase.Over) Discard();
        }

        /// <summary>하던 판을 버린다.</summary>
        public void Discard()
        {
            _book.Clear();
            _saves.Save();
        }
    }
}
