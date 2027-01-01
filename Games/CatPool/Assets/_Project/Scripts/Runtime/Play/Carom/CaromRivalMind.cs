using System;
using System.Threading;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 옆 당구대의 상대의 머리 (포켓볼의 RivalMind 와 같은 짜임). 제 스레드 하나에서 생각해 화면을 끊지 않는다. 봇의 답은 판에서만 나오므로 언제 어디서 셈해도 같다.
    /// 물을 때 판을 베껴 가고, 새로 물으면 앞의 물음은 버린다. 만든 뒤에는 할당하지 않는다. 다 쓰면 Dispose 로 스레드를 끝낸다.
    /// </summary>
    public sealed class CaromRivalMind : IDisposable
    {
        private readonly CaromBot _bot;
        private readonly CaromMatch _asked;
        private readonly CaromMatch _working;
        private readonly object _gate = new object();
        private readonly Thread _thread;
        private readonly CaromBotShot[] _looks;
        private readonly bool[] _hasLook;
        private Question _question;
        private Question _answered;
        private int _ticket;
        private bool _isClosed;
        private Exception _fault;
        private CaromBotShot _chosen;
        private CaromShot _shot;
        private int _shotSeat;
        private int _seat;

        /// <param name="isThreaded">끄면 묻는 그 자리에서 셈한다 (시험과 많은 판을 재는 데 쓴다).</param>
        public CaromRivalMind(CaromSetup setup, CaromRival rival, CaromHand normal, bool isThreaded = true)
        {
            _bot = CaromBot.Of(rival, setup, normal);
            _asked = new CaromMatch(setup);
            _working = new CaromMatch(setup);
            _looks = new CaromBotShot[setup.Table.SeatCount];
            _hasLook = new bool[setup.Table.SeatCount];
            if (!isThreaded) return;
            _thread = new Thread(Run) { IsBackground = true, Name = nameof(CaromRivalMind) };
            _thread.Start();
        }

        private enum Question
        {
            None,
            Shot,
            Seat,
            Looks,
        }

        /// <summary>무엇을 칠지 묻는다. 상대가 칠 차례인 판이어야 한다. 삼구면 앉을 자리부터 고르고 거기서 칠 샷이다.</summary>
        public void AskShot(CaromMatch match) => Ask(Question.Shot, match);

        /// <summary>어디에 앉을지 묻는다. 상대가 자리를 고를 때여야 한다.</summary>
        public void AskSeat(CaromMatch match) => Ask(Question.Seat, match);

        /// <summary>내가 자리마다 앉으면 무엇을 칠지 묻는다. 내가 자리를 고를 때여야 한다.</summary>
        public void AskLooks(CaromMatch match) => Ask(Question.Looks, match);

        /// <summary>고른 샷과, 그것을 떨리는 손으로 칠 때 정말 나갈 샷. 아직 생각하고 있으면 false 다.</summary>
        /// <param name="seat">삼구에서 치기 전에 앉을 자리 (지금 자리일 수도 있다). 사구면 NoSeat 다.</param>
        public bool TryGetShot(out CaromBotShot chosen, out CaromShot shot, out int seat)
        {
            lock (_gate)
            {
                ThrowIfFaulted();
                chosen = _chosen;
                shot = _shot;
                seat = _shotSeat;
                return _answered == Question.Shot;
            }
        }

        public bool TryGetSeat(out int seat)
        {
            lock (_gate)
            {
                ThrowIfFaulted();
                seat = _seat;
                return _answered == Question.Seat;
            }
        }

        /// <summary>내가 그 자리에 앉으면 상대가 칠 샷.</summary>
        public bool TryGetLook(int seat, out CaromBotShot look)
        {
            lock (_gate)
            {
                ThrowIfFaulted();
                look = _looks[seat];
                return _hasLook[seat];
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                _isClosed = true;
                _ticket++;
                Monitor.PulseAll(_gate);
            }
        }

        private void Ask(Question question, CaromMatch match)
        {
            lock (_gate)
            {
                _ticket++;
                _question = question;
                _answered = Question.None;
                Array.Clear(_hasLook, 0, _hasLook.Length);
                _asked.CopyFrom(match);
                Monitor.PulseAll(_gate);
            }

            if (_thread != null) return;
            Think();
            ThrowIfFaulted();
        }

        private void Run()
        {
            while (Think())
            {
            }
        }

        // 물음 하나를 푼다. 닫혔으면 false 다.
        private bool Think()
        {
            Question question;
            int ticket;
            lock (_gate)
            {
                while (_question == Question.None && !_isClosed) Monitor.Wait(_gate);
                if (_isClosed) return false;
                question = _question;
                _question = Question.None;
                ticket = _ticket;
                _working.CopyFrom(_asked);
            }

            try
            {
                Answer(question, ticket);
            }
            catch (Exception exception)
            {
                // 다른 스레드의 예외는 아무도 모르게 사라진다. 적어 두었다가 답을 찾으러 온 화면에서 던진다.
                lock (_gate) _fault = exception;
            }

            return true;
        }

        private void Answer(Question question, int ticket)
        {
            switch (question)
            {
                case Question.Shot:
                    // 재는 코드(CaromPlayer)와 같은 차례다: 옮겨 앉은 판에서 샷을 고른다
                    int shotSeat = CaromMatch.NoSeat;
                    if (_working.Setup.Game == CaromGame.Three)
                    {
                        shotSeat = _bot.ChooseSeat(_working);
                        _working.Sit(shotSeat);
                    }

                    CaromBotShot chosen = _bot.ChooseShot(_working);
                    CaromShot shot = _bot.Tremble(_working, chosen);
                    lock (_gate)
                    {
                        if (ticket != _ticket) return;
                        _chosen = chosen;
                        _shot = shot;
                        _shotSeat = shotSeat;
                        _answered = question;
                    }

                    return;
                case Question.Seat:
                    int seat = _bot.ChooseSeat(_working);
                    lock (_gate)
                    {
                        if (ticket != _ticket) return;
                        _seat = seat;
                        _answered = question;
                    }

                    return;
                default:
                    for (int place = 0; place < _looks.Length; place++)
                    {
                        if (!_working.CanSit(place)) continue;
                        CaromBotShot look = _bot.LookIfSeated(_working, place);
                        lock (_gate)
                        {
                            if (ticket != _ticket) return;
                            _looks[place] = look;
                            _hasLook[place] = true;
                        }
                    }

                    return;
            }
        }

        private void ThrowIfFaulted()
        {
            if (_fault != null) throw new InvalidOperationException("상대가 생각하다 멈췄다", _fault);
        }
    }
}
