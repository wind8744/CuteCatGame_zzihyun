using System;
using CatGames.CatPool.Play;
using CatGames.Core.Save;

namespace CatGames.CatPool.Progress
{
    /// <summary>
    /// 둘이서 치는 판이 나아갈 때마다 저장에 적는다. 때는 밤의 판 (MatchKeeper) 과 같다: 열 때, 치는 순간, 앉는 순간.
    /// 밤의 진행, 연패, 진심, 첫 말, 얻는 것은 하나도 모른다.
    /// </summary>
    public sealed class DuoKeeper
    {
        private readonly SaveSystem _saves;
        private readonly DuoBook _book;

        public DuoKeeper(SaveSystem saves, DuoBook book)
        {
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _book = book ?? throw new ArgumentNullException(nameof(book));
        }

        /// <summary>판에서 일이 일어났다. 일어난 그 자리에서 (다음 프레임이 아니라) 부른다.</summary>
        public void On(MatchPlay play, int hour, in PlayMoment moment)
        {
            if (moment.Kind == PlayMomentKind.Opened) _book.Begin(hour, play.Match);
            else if (moment.Kind == PlayMomentKind.Struck || moment.Kind == PlayMomentKind.Seated) _book.Write(play.Match);
            else return;
            _saves.Save();
        }

        /// <summary>적어 둔 판을 이어서 띄웠다.</summary>
        public void Reopen()
        {
            _book.Reopen();
            _saves.Save();
        }

        /// <summary>판을 떠난다. 끝난 판이면 치우고, 하던 판이면 이어 할 수 있게 둔다.</summary>
        public void Leave()
        {
            _book.Leave();
            _saves.Save();
        }

        /// <summary>하던 판을 버린다. 세는 것은 없다.</summary>
        public void Discard()
        {
            _book.Clear();
            _saves.Save();
        }
    }
}
