using System;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 대회나 매운맛 리그의 판 하나를 치르는 동안의 기억: 몇째 경기인지, 승수, 순한 맛인지. 판이 갈린 순간에만 진행을 적는다.
    /// 결승의 승수는 저장하지 않는다 (허브 §14.2).
    /// </summary>
    public sealed class CupRun
    {
        private readonly CupBoard _board;
        private readonly CampaignProgress _campaign;
        private readonly int _index;
        private ItemKind _reward;

        public CupRun(CupBoard board, CampaignProgress campaign, int round, bool isGentle)
        {
            _board = board ?? throw new ArgumentNullException(nameof(board));
            _campaign = campaign ?? throw new ArgumentNullException(nameof(campaign));
            if (!board.IsOpen(round)) throw new ArgumentOutOfRangeException(nameof(round), round, "아직 열리지 않은 판이다");
            _index = round;
            Round = board.Cup.GetRound(round);
            IsGentle = isGentle;
        }

        public CupRoundAsset Round { get; }
        public bool IsGentle { get; private set; }

        /// <summary>3판 2선승 같은 여러 경기짜리인가.</summary>
        public bool IsSeries => Round.Games > 1;
        public int Game { get; private set; }
        public int OurWins { get; private set; }
        public int TheirWins { get; private set; }

        /// <summary>지금 경기의 승패를 적었는가. 다음 경기를 차리면 다시 거짓이다.</summary>
        public bool IsRecorded { get; private set; }

        /// <summary>결과 카드의 큰 단추가 할 일. 승패를 적은 뒤에 뜻이 있다.</summary>
        public ResultNext Next { get; private set; }

        /// <summary>방금 진 판에 "순한 맛으로 다시" 를 함께 보일 때인가.</summary>
        public bool OffersGentle => IsRecorded && Next == ResultNext.Again && !IsGentle && _board.OffersGentle(_index);

        public MatchPlan Plan()
        {
            return MatchPlan.ForRound(Round, Game, IsGentle);
        }

        /// <summary>지금 경기의 승패가 정해졌다. 판이 갈렸으면 진행을 적고 저장한다. 같은 경기에서 두 번 불려도 한 번만 적는다.</summary>
        public void Record(bool playerWon)
        {
            if (IsRecorded) return;
            IsRecorded = true;
            if (playerWon) OurWins++;
            else TheirWins++;

            if (OurWins >= Round.WinsNeeded)
            {
                bool isFirst = !_board.IsWon(_index);
                _campaign.Win(Round.RoundName, IsGentle);

                // 우승 상품은 시상식에서 준다
                bool isCeremony = _board.Cup.HasCeremony && _index == _board.Cup.RoundCount - 1 && !_campaign.IsEndingSeen;
                _reward = isFirst && !isCeremony ? Round.Reward : ItemKind.None;
                Next = isCeremony ? ResultNext.Ending : ResultNext.Advance;
            }
            else if (TheirWins >= Round.WinsNeeded)
            {
                _campaign.Lose(Round.RoundName);
                Next = ResultNext.Again;
            }
            else
            {
                // 판은 이어지지만 진 경기는 도움을 권할 셈에 든다
                if (!playerWon) _campaign.Stumble(Round.RoundName);
                Next = ResultNext.NextGame;
            }
        }

        /// <summary>하던 경기를 처음부터 다시 한다. 패배로 적지 않고 도움을 권할 셈에만 넣는다.</summary>
        public void RestartGame()
        {
            if (IsRecorded) return;
            _campaign.Stumble(Round.RoundName);
        }

        /// <summary>새로 얻은 소품이 있으면 한 번만 꺼낸다.</summary>
        public bool TakeReward(out ItemKind reward)
        {
            reward = _reward;
            _reward = ItemKind.None;
            return reward != ItemKind.None;
        }

        public void NextGame()
        {
            Game++;
            IsRecorded = false;
        }

        /// <summary>판을 처음부터 다시 한다.</summary>
        public void StartOver(bool isGentle)
        {
            IsGentle = isGentle;
            Game = 0;
            OurWins = 0;
            TheirWins = 0;
            IsRecorded = false;
        }

        public void Describe(ref LineupReady lineup)
        {
            lineup.Round = Round;
            lineup.Game = Game;
            lineup.OurWins = OurWins;
            lineup.TheirWins = TheirWins;
            lineup.IsGentle = IsGentle;
            lineup.IsDecider = IsSeries && OurWins == Round.WinsNeeded - 1 && TheirWins == Round.WinsNeeded - 1;
        }

        public void Describe(ref ResultReady ready)
        {
            ready.Next = Next;
            ready.OffersGentle = OffersGentle;
            ready.IsSeries = IsSeries;
            ready.OurWins = OurWins;
            ready.TheirWins = TheirWins;
        }
    }
}
