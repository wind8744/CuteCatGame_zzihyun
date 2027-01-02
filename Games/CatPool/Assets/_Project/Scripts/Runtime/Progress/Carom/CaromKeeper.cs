using System;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.Core.Save;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 옆 당구대의 판 하나가 나아갈 때마다 저장에 적는다 (M2 §7). 때는 밤의 판 (MatchKeeper) 과 같다: 열 때, 누가 치든 치는 순간, 사구에서 누가 앉든 앉는 순간.
    /// 치는 순간 적히는 것은 다 멎고 앞발까지 간 뒤의 판이라, 구르는 동안 앱을 꺼도 샷을 무르지 못한다. 판을 끝낸 샷은 구슬까지 한 번에 적어서 두 번 얻지 않는다.
    /// 삼구에서 겨누며 옮겨 앉는 것은 적지 않는다: 아직 친 것이 아니고, 치는 순간에 함께 적힌다.
    /// </summary>
    public sealed class CaromKeeper
    {
        private readonly SaveSystem _saves;
        private readonly CaromBook _book;
        private readonly CaromGoing _going;

        /// <param name="going">이 판이 적힐 데. 이어 하는 판이면 적혀 있던 그것이다.</param>
        public CaromKeeper(SaveSystem saves, CaromBook book, CaromGoing going)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _book = book ?? throw new ArgumentNullException(nameof(book));
            _going = going ?? throw new ArgumentNullException(nameof(going));
        }

        /// <summary>판에서 일이 일어났다. 일어난 그 자리에서 (다음 프레임이 아니라) 부른다.</summary>
        public void On(CaromPlay play, in CaromMoment moment)
        {
            switch (moment.Kind)
            {
                case CaromMomentKind.Opened:
                    play.Match.WriteTo(_going.State);
                    _book.Begin(_going);
                    break;
                case CaromMomentKind.Struck:
                    _book.WriteShot(_going, play.Match);
                    break;
                case CaromMomentKind.Seated when play.Setup.Game == CaromGame.Four:
                    _book.Write(_going, play.Match);
                    break;
                default:
                    return;
            }

            _saves.Save();
        }

        /// <summary>적어 둔 판을 이어서 띄웠다.</summary>
        public void Reopen()
        {
            _book.Reopen(_going);
            _saves.Save();
        }

        /// <summary>판을 떠난다. 끝난 판이면 치우고, 하던 판이면 이어 할 수 있게 둔다.</summary>
        public void Leave()
        {
            _book.Leave(_going);
            _saves.Save();
        }

        /// <summary>하던 판을 버린다. 세는 것은 없고, 얻은 구슬도 그대로다.</summary>
        public void Discard()
        {
            _book.Clear(_going);
            _saves.Save();
        }
    }
}
