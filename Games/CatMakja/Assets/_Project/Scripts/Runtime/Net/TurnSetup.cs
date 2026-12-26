using System;
using CatGames.CatMakja.Sim;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 턴 하나의 차림 (M2 §3.1 턴 장벽). 방장이 정해 TurnStart 로 보내고, 모든 기기가 이 값으로만 차린다 (자기가 고른 소품이 아니라 여기 실린 것).
    /// 자리는 세계 안의 고양이 번호다: 0 이 깃발 고양이, 그 뒤가 막는 고양이. 관점이 없다.
    /// </summary>
    public sealed class TurnSetup
    {
        /// <summary>자리의 최대 수.</summary>
        public const int MaxSeats = World.MaxCats;

        /// <summary>그 자리는 처음부터 AI 다.</summary>
        public const int NoOwner = -1;

        /// <summary>턴 번호의 상한. 한 바이트로 실린다: 방은 턴마다 올리고 이 값을 넘으면 0 으로 감는다.</summary>
        public const int MaxTurn = 255;

        private const int MaxDelay = 15;
        private const int MaxIndex = 255;
        private const ItemKind MaxItem = ItemKind.Vacuum;

        private readonly int[] _owner = new int[MaxSeats];
        private readonly int[] _persona = new int[MaxSeats];
        private readonly int[] _level = new int[MaxSeats];
        private readonly ItemKind[] _item = new ItemKind[MaxSeats];

        /// <summary>
        /// 턴 번호 (0..MaxTurn). 턴 안의 모든 메시지가 싣는다. 방이 턴마다 올리고 감는다: 링크가 다른 턴의 메시지를 잠깐 들고 있으니
        /// 같은 번호를 곧바로 (LinkTuning.HoldSeconds 안에) 다시 쓰지 않는다.
        /// </summary>
        public int Turn { get; set; }

        /// <summary>이 턴의 씨앗 (경기, 판, 반을 섞은 값).</summary>
        public uint Seed { get; set; }

        /// <summary>입력 지연 D (프레임). 방 전체가 같고 턴 동안 고정이다.</summary>
        public int Delay { get; set; }

        /// <summary>
        /// 확정 해시를 견주는 간격 (프레임). 방장의 수치가 정해 모든 기기가 이 값으로 적고 견준다: 기기마다 수치가 달라도 (개발 빌드와 배포 빌드)
        /// 같은 프레임의 해시가 만난다. 0 이면 방장의 세션이 턴을 열며 제 수치로 채운다 (손님이 받은 차림에서는 1 이상이다).
        /// </summary>
        public int HashEvery { get; set; }

        /// <summary>세계의 고양이 수 (깃발 고양이 하나 + 막는 고양이).</summary>
        public int SeatCount { get; set; }

        /// <summary>코스의 번호 (SimConfig.Courses).</summary>
        public int Course { get; set; }

        /// <summary>후반이면 넘어야 할 전반 기록 (방장이 확정한 값).</summary>
        public bool HasChallenge { get; set; }
        public TurnRecord Challenge { get; set; }

        /// <summary>
        /// 자리를 정한다. owner 는 그 자리에 앉은 기기의 번호 (AI 면 NoOwner). persona·level 은 SimConfig 의 번호이고,
        /// 사람 자리에서는 사람이 나갔을 때 대신 뛰는 두뇌의 것이다 (몸의 값도 그 성격에서 온다).
        /// </summary>
        public void SetSeat(int seat, int owner, int persona, int level, ItemKind item)
        {
            _owner[seat] = owner;
            _persona[seat] = persona;
            _level[seat] = level;
            _item[seat] = item;
        }

        public int Owner(int seat)
        {
            return _owner[seat];
        }

        public int Persona(int seat)
        {
            return _persona[seat];
        }

        public int Level(int seat)
        {
            return _level[seat];
        }

        public ItemKind Item(int seat)
        {
            return _item[seat];
        }

        /// <summary>이 턴에 입력을 내는 자리인가 (사람이 앉았다).</summary>
        public bool IsInputSeat(int seat)
        {
            return seat < SeatCount && _owner[seat] != NoOwner;
        }

        /// <summary>그 기기가 앉은 자리. 없으면 −1 (쉬는 사람).</summary>
        public int SeatOf(int peer)
        {
            for (int i = 0; i < SeatCount; i++)
            {
                if (_owner[i] == peer) return i;
            }

            return -1;
        }

        /// <summary>값이 규약의 범위 안인가. 방장은 보내기 전에, 손님은 받은 뒤에 본다.</summary>
        public bool IsValid()
        {
            if (Turn < 0 || Turn > MaxTurn || Delay < 0 || Delay > MaxDelay) return false;
            if (SeatCount < 1 || SeatCount > MaxSeats || Course < 0 || Course > MaxIndex) return false;
            if (HashEvery < 0) return false;
            for (int i = 0; i < SeatCount; i++)
            {
                if (_owner[i] < NoOwner || _owner[i] >= NetLimits.MaxPeers) return false;
                if (_item[i] > MaxItem) return false;
                if (_persona[i] < 0 || _persona[i] > MaxIndex || _level[i] < 0 || _level[i] > MaxIndex) return false;
                for (int k = 0; k < i; k++)
                {
                    // 기기 하나는 한 자리에만 앉는다
                    if (_owner[i] != NoOwner && _owner[i] == _owner[k]) return false;
                }
            }

            return true;
        }

        /// <summary>source 의 값을 옮겨 받는다. 세션은 받은 차림을 참조로 쥐지 않는다: 턴 중에 밖에서 고쳐도 판이 그대로다.</summary>
        public void CopyFrom(TurnSetup source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            Turn = source.Turn;
            Seed = source.Seed;
            Delay = source.Delay;
            HashEvery = source.HashEvery;
            SeatCount = source.SeatCount;
            Course = source.Course;
            HasChallenge = source.HasChallenge;
            Challenge = source.Challenge;
            Array.Copy(source._owner, _owner, MaxSeats);
            Array.Copy(source._persona, _persona, MaxSeats);
            Array.Copy(source._level, _level, MaxSeats);
            Array.Copy(source._item, _item, MaxSeats);
        }

        internal void Write(ref NetWriter w)
        {
            w.Byte(Turn);
            w.UInt(Seed);
            w.Byte(Delay);
            w.Int(HashEvery);
            w.Byte(SeatCount);
            w.Byte(Course);
            w.Bool(HasChallenge);
            w.Bool(Challenge.Finished);
            w.Int(Challenge.Ticks);
            w.Int(BitConverter.SingleToInt32Bits(Challenge.Progress));
            for (int i = 0; i < SeatCount; i++)
            {
                w.Byte(_owner[i] + 1);
                w.Byte(_persona[i]);
                w.Byte(_level[i]);
                w.Byte((int)_item[i]);
            }
        }

        internal bool Read(ref NetReader r)
        {
            Turn = r.Byte();
            Seed = r.UInt();
            Delay = r.Byte();
            HashEvery = r.Int();
            SeatCount = r.Byte();
            Course = r.Byte();
            HasChallenge = r.Bool();
            bool finished = r.Bool();
            int ticks = r.Int();
            float progress = BitConverter.Int32BitsToSingle(r.Int());
            Challenge = new TurnRecord(finished, ticks, progress);
            if (SeatCount > MaxSeats) return false;
            for (int i = 0; i < SeatCount; i++)
            {
                _owner[i] = r.Byte() - 1;
                _persona[i] = r.Byte();
                _level[i] = r.Byte();
                _item[i] = (ItemKind)r.Byte();
            }

            // 받은 차림의 간격은 방장이 채운 값이다 (0 은 0 으로 나누기가 된다)
            return !r.IsBroken && HashEvery >= 1 && IsValid();
        }
    }
}
