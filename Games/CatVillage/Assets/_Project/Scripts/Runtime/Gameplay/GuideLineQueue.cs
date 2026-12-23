using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 첫 만남의 한 줄들의 차례 (M10f S6). 줄은 표의 번호로만 안다. 한 번에 하나만 내보내고, 하나를 읽은 뒤에는 정한 시간이 지나야 다음이 나간다.
    /// 여럿이 기다리면 번호가 작은 것이 먼저다. 순수 로직이고 할당이 없다.
    /// </summary>
    public sealed class GuideLineQueue
    {
        /// <summary>담을 수 있는 줄의 수 (int 의 비트).</summary>
        public const int MaxRows = 31;

        /// <summary>나가 있는 줄이 없다.</summary>
        public const int NoRow = -1;

        private readonly float _gapSeconds;

        // 줄마다 한 비트.
        private int _wanted;
        private float _gapLeft;
        private int _given = NoRow;

        /// <summary>gapSeconds: 하나를 읽은 뒤 다음을 내보내기까지. 음수면 ArgumentOutOfRangeException.</summary>
        public GuideLineQueue(float gapSeconds)
        {
            if (!(gapSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(gapSeconds));
            }

            _gapSeconds = gapSeconds;
        }

        /// <summary>내보내고 아직 읽히지 않은 줄. 없으면 NoRow.</summary>
        public int Given => _given;

        /// <summary>그 줄 하나를 나타내는 비트.</summary>
        public static int Bit(int row)
        {
            if (row < 0 || row >= MaxRows)
            {
                throw new ArgumentOutOfRangeException(nameof(row));
            }

            return 1 << row;
        }

        /// <summary>그 줄이 기다리거나 나가 있으면 true.</summary>
        public bool IsWanted(int row)
        {
            return (_wanted & Bit(row)) != 0;
        }

        /// <summary>그 줄을 기다리게 한다. 이미 기다리면 그대로다.</summary>
        public void Want(int row)
        {
            _wanted |= Bit(row);
        }

        /// <summary>그 줄을 뺀다. 나가 있던 것이었으면 true (판에서도 거둬야 한다).</summary>
        public bool Drop(int row)
        {
            _wanted &= ~Bit(row);
            if (_given != row)
            {
                return false;
            }

            _given = NoRow;
            return true;
        }

        /// <summary>실제 시간을 흘린다. 조작이 풀린 동안만 부른다.</summary>
        public void Advance(float seconds)
        {
            if (seconds > 0f && _gapLeft > 0f)
            {
                _gapLeft -= seconds;
            }
        }

        /// <summary>내보낼 차례인 줄이 있으면 내보낸다. allowed: 지금 떠도 되는 줄들의 비트. urgent: 틈을 기다리지 않는 줄들의 비트 (때를 놓치면 뜻이 없다).</summary>
        public bool TryGive(int allowed, int urgent, out int row)
        {
            row = NoRow;
            int ready = _wanted & allowed & (_gapLeft > 0f ? urgent : allowed);
            if (_given != NoRow || ready == 0)
            {
                return false;
            }

            row = 0;
            while ((ready & Bit(row)) == 0)
            {
                row++;
            }

            _given = row;
            return true;
        }

        /// <summary>나가 있던 줄을 도로 줄에 세운다. 나가 있던 것이 있었으면 true. 틈은 재지 않는다 (읽은 것이 아니다).</summary>
        public bool TakeBack()
        {
            bool wasGiven = _given != NoRow;
            _given = NoRow;
            return wasGiven;
        }

        /// <summary>그 줄을 읽었다. 다시 나가지 않고, 다음 줄까지 틈을 잰다.</summary>
        public void NoteRead(int row)
        {
            Drop(row);
            _gapLeft = _gapSeconds;
        }

        /// <summary>기다리는 것을 모두 버린다 (안내를 껐다). 나가 있던 것이 있었으면 true.</summary>
        public bool Clear()
        {
            _wanted = 0;
            _gapLeft = 0f;
            return TakeBack();
        }
    }
}
