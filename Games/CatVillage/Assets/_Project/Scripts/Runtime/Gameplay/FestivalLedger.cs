using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>축제의 표와 마지막 출품의 기록. 엔진을 모른다.</summary>
    public sealed class FestivalLedger
    {
        /// <summary>출품한 적이 없다는 날.</summary>
        public const int NoEntryDay = 0;

        private readonly Wallet _tickets;

        private int _entryDay = NoEntryDay;
        private int _entryScore;

        public FestivalLedger(int maxTickets)
        {
            if (maxTickets < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxTickets));
            }

            _tickets = new Wallet(maxTickets);
        }

        /// <summary>가진 표.</summary>
        public int Tickets => _tickets.Coins;

        /// <summary>표의 상한.</summary>
        public int MaxTickets => _tickets.MaxCoins;

        /// <summary>마지막으로 출품한 날. 없으면 NoEntryDay.</summary>
        public int EntryDay => _entryDay;

        /// <summary>그 출품의 점수.</summary>
        public int EntryScore => _entryScore;

        /// <summary>그 날에 이미 출품했으면 true. day 가 1 보다 작으면 false.</summary>
        public bool HasEntered(int day)
        {
            return day >= 1 && _entryDay == day;
        }

        /// <summary>출품을 적고 표를 넣는다. 실제로 넣은 표의 수를 돌려준다 (상한에서 잘린다).</summary>
        public int Enter(int day, int score, int tickets)
        {
            if (day < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }

            if (score < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(score));
            }

            if (tickets < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tickets));
            }

            // 주인이 먼저 막는다. 여기는 마지막 방어다.
            if (HasEntered(day))
            {
                throw new InvalidOperationException("그 날에는 이미 출품했다");
            }

            _entryDay = day;
            _entryScore = score;
            return _tickets.Add(tickets);
        }

        /// <summary>표가 cost 이상이면 빼고 true.</summary>
        public bool TrySpend(int cost)
        {
            if (cost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cost));
            }

            return _tickets.TrySpend(cost);
        }

        /// <summary>저장에서 읽은 값을 그대로 놓는다. 표는 0 이상 상한 이하로 잘라 놓고, 잘랐으면 true.</summary>
        public bool Restore(int tickets, int entryDay, int entryScore)
        {
            if (tickets < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tickets));
            }

            if (entryDay < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(entryDay));
            }

            if (entryScore < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(entryScore));
            }

            int kept = Math.Min(tickets, _tickets.MaxCoins);
            _tickets.Set(kept);

            // 미래의 날은 그대로 둔다. 그날이 오기 전까지 HasEntered 가 false 다.
            _entryDay = entryDay;
            _entryScore = entryScore;
            return kept != tickets;
        }
    }
}
