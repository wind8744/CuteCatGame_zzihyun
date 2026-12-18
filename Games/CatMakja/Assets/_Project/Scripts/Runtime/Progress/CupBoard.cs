using System;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Progress
{
    /// <summary>대진표의 계산 (골목대장배와 매운맛 리그): 어느 판이 열렸는지, 다음은 어디인지, 어떤 소품을 얻었는지. 저장된 것은 campaign 뿐이고 나머지는 여기서 셈한다.</summary>
    public sealed class CupBoard
    {
        private readonly CupAsset _cup;
        private readonly CampaignProgress _campaign;

        public CupBoard(CupAsset cup, CampaignProgress campaign)
        {
            _cup = cup != null ? cup : throw new ArgumentNullException(nameof(cup));
            _campaign = campaign ?? throw new ArgumentNullException(nameof(campaign));
        }

        public CupAsset Cup => _cup;

        /// <summary>모든 판을 다 이겼는가.</summary>
        public bool IsChampion => Next == _cup.RoundCount;

        /// <summary>아직 못 이긴 첫 판의 번호. 다 이겼으면 판의 수다.</summary>
        public int Next
        {
            get
            {
                int next = 0;
                while (next < _cup.RoundCount && IsWon(next)) next++;
                return next;
            }
        }

        /// <summary>가지고 있지 않은 소품들 (ItemKind 의 번호가 비트의 자리).</summary>
        public int LockedItems
        {
            get
            {
                int locked = 0;
                for (int i = 0; i < _cup.RoundCount; i++)
                {
                    if (!IsWon(i)) locked |= 1 << (int)_cup.GetRound(i).Reward;
                }

                return locked & ~(1 << (int)ItemKind.None);
            }
        }

        /// <summary>해 볼 수 있는 판인가: 앞의 판들을 다 이겼거나 차례가 없는 대회다.</summary>
        public bool IsOpen(int round)
        {
            return (_cup.IsFreeOrder || round <= Next) && round < _cup.RoundCount;
        }

        public bool IsWon(int round)
        {
            return _campaign.IsWon(_cup.GetRound(round).RoundName);
        }

        /// <summary>모든 판을 순한 맛 없이 이겼는가.</summary>
        public bool IsCleanSweep
        {
            get
            {
                for (int i = 0; i < _cup.RoundCount; i++)
                {
                    if (!IsWon(i) || IsGentleWin(i)) return false;
                }

                return true;
            }
        }

        public bool IsGentleWin(int round)
        {
            return _campaign.IsGentleWin(_cup.GetRound(round).RoundName);
        }

        /// <summary>그 판에 "순한 맛으로 다시" 를 함께 보일 때인가. 진 경기와 하던 경기를 다시 한 횟수로 센다: 3판 2선승도 두 경기를 지면 권한다.</summary>
        public bool OffersGentle(int round)
        {
            return _cup.LossesBeforeGentle > 0 && _campaign.StumblesIn(_cup.GetRound(round).RoundName) >= _cup.LossesBeforeGentle;
        }

        /// <summary>그 소품을 쓸 수 있으면 그것, 아니면 털실.</summary>
        public ItemKind Allowed(ItemKind item)
        {
            return item == ItemKind.None || (LockedItems & (1 << (int)item)) != 0 ? ItemKind.Yarn : item;
        }
    }
}
