using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 출하 상자가 씨앗이나 가구, 의뢰에 낼 것을 팔기 전의 확인 (M10f S1 나, 결정 201). 첫 누름은 그 칸의 묶음을 기억하기만 하고, 정해진 시간 안에 같은 묶음으로 다시 누르면 판다.
    /// 먹기의 확인(EatConfirm)보다 엄하다: 칸·아이템·수가 하나라도 달라지면 처음부터 다시 묻고, 앞의 누름과 너무 가까운 누름은 연타로 보아 답으로도 물음으로도 받지 않는다.
    /// 시각은 부르는 쪽이 넘긴다 (배속과 정지에 상관없는 실제 시간). Unity 를 모르는 순수 로직이고 저장하지 않으며 할당이 없다.
    /// </summary>
    public sealed class ShipConfirm
    {
        private int _slot = Inventory.NoSelection;
        private string _itemId;
        private int _count;
        private float _expiresAt;
        private float _pressedAt = float.NegativeInfinity;

        /// <summary>물어 둔 묶음이 있으면 true (시간이 지났는지는 보지 않는다).</summary>
        public bool IsAsked => _slot != Inventory.NoSelection;

        /// <summary>그 시각에 그 칸의 그 묶음의 확인이 살아 있으면 true. 살아 있는 시간의 끝 시각부터는 false 다.</summary>
        public bool IsPending(int slot, string itemId, int count, float now)
        {
            return IsAsked && slot == _slot && count == _count && now < _expiresAt && string.Equals(itemId, _itemId, StringComparison.Ordinal);
        }

        /// <summary>
        /// 그 묶음을 팔려고 상자를 눌렀다. 물어야 하면 기억하고 Asked, 물은 것에 답했으면 지우고 Confirmed, 앞의 누름에서 minGapSeconds 가 지나지 않았으면 Ignored 다.
        /// 연타가 이어지면 틈도 이어져 저절로 답이 되지 않는다.
        /// </summary>
        public ShipConfirmResult Press(int slot, string itemId, int count, float now, float holdSeconds, float minGapSeconds)
        {
            bool isTooSoon = now - _pressedAt < minGapSeconds;
            _pressedAt = now;
            if (isTooSoon)
            {
                return ShipConfirmResult.Ignored;
            }

            if (IsPending(slot, itemId, count, now))
            {
                Clear();
                return ShipConfirmResult.Confirmed;
            }

            _slot = slot;
            _itemId = itemId;
            _count = count;
            _expiresAt = now + holdSeconds;
            return ShipConfirmResult.Asked;
        }

        /// <summary>묻지 않고 끝난 누름 (수확물을 넣었다). 물어 둔 것을 지우고, 곧바로 이어진 누름이 씨앗을 묻지 않게 때를 적는다.</summary>
        public void NotePress(float now)
        {
            Clear();
            _pressedAt = now;
        }

        /// <summary>물어 둔 것을 지운다. 다른 칸을 골랐을 때와 상자 앞을 떠났을 때 부른다.</summary>
        public void Clear()
        {
            _slot = Inventory.NoSelection;
            _itemId = null;
            _count = 0;
        }
    }
}
