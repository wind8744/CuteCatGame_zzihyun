namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// "멈추면 대상" 의 기다림 (M11b S15, §9 182). 고양이가 멈춰 서서 다른 제안이 없는 시간을 재고, 다 차면 곁의 함께 다니는 애완동물을 동작 버튼의 맨 마지막 대상으로 올려도 된다 (IsReady).
    /// 걷거나 다른 제안이 생기면 처음부터 다시 잰다. 버튼을 누르고 있는 동안은 시간이 흐르지 않는다 (누르는 사이에 대상이 바뀌지 않는다). 이미 올라온 것은 눌러도 그대로다.
    /// 일을 한 자리에서 연달아 누르는 손 (설비에서 꺼내기, 수확, 마지막 요리) 은 대상이 사라진 뒤에도 몇 번 더 누른다. 그 누름이 애완동물에게 가서 든 수확물을 먹이지 않게,
    /// 일을 한 뒤의 빈 누름은 기다림을 처음으로 돌린다. 일 없이 막 멈춘 자리의 빈 누름은 돌리지 않는다 (애완동물을 누르려고 서두르는 손이 영영 기다리지 않게).
    /// 상태는 값 셋뿐이라 할당이 없다.
    /// </summary>
    public sealed class CompanionWait
    {
        private float _seconds;

        // 걷지 않은 이 자리에서 다른 일을 했다. 빈 누름이 기다림을 돌린다. 다 기다렸거나 걸으면 풀린다.
        private bool _isAfterWork;

        /// <summary>다 기다렸으면 true. 다른 제안이 없을 때 곁의 동반을 대상으로 올린다.</summary>
        public bool IsReady { get; private set; }

        /// <summary>처음부터 다시 잰다 (걷기, 잠금이 풀림, 지역 전환).</summary>
        public void Restart()
        {
            _seconds = 0f;
            _isAfterWork = false;
            IsReady = false;
        }

        /// <summary>동작 버튼을 한 번 눌렀다. didOtherWork 는 그 누름이 동반 아닌 일을 했으면 true 다 (빈 누름과 동반의 일은 false).</summary>
        public void NotePress(bool didOtherWork)
        {
            if (didOtherWork)
            {
                _seconds = 0f;
                _isAfterWork = true;
                IsReady = false;
            }
            else if (_isAfterWork)
            {
                _seconds = 0f;
            }
        }

        /// <summary>
        /// 한 프레임을 흘린다. isStanding: 걷지 않는다. hasOtherOffer: 동반 아닌 제안이 있다. isHeld: 동작 버튼을 누르고 있다. waitSeconds: 기다리는 시간.
        /// </summary>
        public void Advance(bool isStanding, bool hasOtherOffer, bool isHeld, float seconds, float waitSeconds)
        {
            if (!isStanding)
            {
                Restart();
                return;
            }

            if (hasOtherOffer)
            {
                _seconds = 0f;
                IsReady = false;
                return;
            }

            if (isHeld || IsReady)
            {
                return;
            }

            _seconds += seconds;
            if (_seconds >= waitSeconds)
            {
                IsReady = true;
                _isAfterWork = false;
            }
        }
    }
}
