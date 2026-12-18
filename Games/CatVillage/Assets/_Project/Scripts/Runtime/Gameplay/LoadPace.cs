namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 공방의 설비에 넣기의 박자 (M11b S18). 두 가지를 잰다.
    /// 이어 넣기: 넣기로 시작한 누름을 쥐고 있으면 같은 설비에 일정한 간격으로 하나씩 더 넣는다. 손을 떼거나 그 설비의 넣기가 더는 제안이 아니면 그친다.
    /// 꺼낸 뒤의 틈: 설비에서 꺼낸 누름은 넣기로 이어지지 않는다. 손을 뗀 뒤 정해진 시간이 지나야 그 설비의 넣기가 제안이 된다
    /// (다 된 것을 연달아 눌러 꺼내던 손이 방금 꺼낸 재료를 도로 넣지 않게).
    /// 대상은 참조로만 견준다. 상태는 값 몇 개뿐이라 할당이 없다.
    /// </summary>
    public sealed class LoadPace
    {
        // 방금 꺼낸 설비. 틈이 지나면 null.
        private object _collected;

        // 꺼낸 누름을 아직 쥐고 있다 (떼어야 틈을 재기 시작한다).
        private bool _waitsRelease;
        private float _sinceRelease;

        // 누른 채 이어 넣는 설비. 그치면 null.
        private object _loading;
        private float _sinceLoad;

        /// <summary>누른 채 이어 넣는 중이면 true.</summary>
        public bool IsRepeating => _loading != null;

        /// <summary>그 설비에서 방금 꺼냈다. 그 설비의 넣기를 막고, 이어 넣던 것도 그친다. null 이면 아무 일도 없다.</summary>
        public void NoteCollected(object target)
        {
            if (target == null)
            {
                return;
            }

            _collected = target;
            _waitsRelease = true;
            _sinceRelease = 0f;
            _loading = null;
        }

        /// <summary>누른 순간 그 설비에 하나를 넣었고 아직 쥐고 있다. 이어 넣기를 시작한다. null 이면 아무 일도 없다.</summary>
        public void BeginRepeat(object target)
        {
            _loading = target;
            _sinceLoad = 0f;
        }

        /// <summary>이어 넣기를 그친다 (더 넣을 수 없다). 꺼낸 뒤의 틈은 그대로다.</summary>
        public void StopRepeat()
        {
            _loading = null;
        }

        /// <summary>전부 버린다 (조작이 잠겼다).</summary>
        public void Cancel()
        {
            _collected = null;
            _waitsRelease = false;
            _loading = null;
        }

        /// <summary>그 설비의 넣기가 아직 막혀 있으면 true (방금 거기서 꺼냈다). null 은 false.</summary>
        public bool Blocks(object target)
        {
            return target != null && ReferenceEquals(_collected, target);
        }

        /// <summary>
        /// 한 프레임을 흘린다. isHeld 는 동작 버튼을 쥐고 있는가, offered 는 지금 제안이 넣기일 때 그 설비 (아니면 null),
        /// seconds 는 흐른 시간, repeatSeconds 는 이어 넣는 간격, guardSeconds 는 꺼낸 뒤 손을 떼고 기다리는 시간이다.
        /// 이번 프레임에 하나를 더 넣을 때면 true (부르는 쪽이 넣는다).
        /// </summary>
        public bool Advance(bool isHeld, object offered, float seconds, float repeatSeconds, float guardSeconds)
        {
            if (_collected != null)
            {
                if (_waitsRelease)
                {
                    _waitsRelease = isHeld;
                }
                else
                {
                    _sinceRelease += seconds;
                    if (_sinceRelease >= guardSeconds)
                    {
                        _collected = null;
                    }
                }
            }

            if (_loading == null)
            {
                return false;
            }

            if (!isHeld || !ReferenceEquals(_loading, offered))
            {
                _loading = null;
                return false;
            }

            _sinceLoad += seconds;
            if (_sinceLoad < repeatSeconds)
            {
                return false;
            }

            _sinceLoad = 0f;
            return true;
        }
    }
}
