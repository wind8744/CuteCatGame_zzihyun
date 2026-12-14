namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 비싼 요리를 먹기 전의 확인. 처음 먹으려 하면 먹지 않고 그 요리를 기억하고, 정해진 시간 안에 같은 요리로 다시 먹으려 하면 먹게 한다.
    /// 시각은 부르는 쪽이 넘긴다 (배속과 정지에 상관없는 실제 시간). Unity 를 모르는 순수 로직이고 저장하지 않는다.
    /// </summary>
    public sealed class EatConfirm
    {
        private string _dishId = string.Empty;
        private float _expiresAt;
        private float _requestedAt;

        /// <summary>확인을 기다리는 요리의 id. 기다리는 것이 없으면 빈 문자열 (시간이 지났는지는 보지 않는다).</summary>
        public string PendingDishId => _dishId;

        /// <summary>그 시각에 그 요리의 확인이 살아 있으면 true. 살아 있는 시간의 끝 시각부터는 false 다.</summary>
        public bool IsPending(string dishId, float now)
        {
            return _dishId.Length > 0 && _dishId == dishId && now < _expiresAt;
        }

        /// <summary>
        /// 그 요리를 먹으려 한다. 지금 먹어도 되면 true 를 돌려주고 기다리던 것을 지운다: 확인이 필요 없는 요리거나, 같은 요리의 확인이 살아 있을 때다.
        /// 아니면 그 요리를 holdSeconds 동안 기다리는 것으로 기억하고 false 를 돌려준다 (다른 요리를 기다리던 것은 이 요리로 바뀐다).
        /// 첫 요청 뒤 minGapSeconds 안의 같은 요리의 요청은 확인으로 받지 않고 false 다 (연타의 둘째 누름이 답이 되지 않게). 기다림은 처음 그대로 남는다.
        /// </summary>
        public bool Request(string dishId, bool needsConfirm, float now, float holdSeconds, float minGapSeconds = 0f)
        {
            if (!needsConfirm)
            {
                Clear();
                return true;
            }

            if (IsPending(dishId, now))
            {
                if (now - _requestedAt < minGapSeconds)
                {
                    return false;
                }

                Clear();
                return true;
            }

            _dishId = dishId ?? string.Empty;
            _expiresAt = now + holdSeconds;
            _requestedAt = now;
            return false;
        }

        /// <summary>기다리던 것을 지운다. 먹었을 때와 날이 바뀌었을 때 부른다.</summary>
        public void Clear()
        {
            _dishId = string.Empty;
            _expiresAt = 0f;
            _requestedAt = 0f;
        }
    }
}
