using System;
using System.Threading;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 상대의 머리. 제 스레드 하나에서 생각해 화면을 끊지 않는다. 봇의 답은 판에서만 나오므로 언제 어디서 셈해도 같다.
    /// 물을 때 판을 베껴 가고, 새로 물으면 앞의 물음은 버린다. 만든 뒤에는 할당하지 않는다. 다 쓰면 Dispose 로 스레드를 끝낸다.
    /// </summary>
    public sealed class RivalMind : IDisposable
    {
        /// <summary>창에 비친 나. 칠 공만 들키고 어디로 보낼지는 안 보인다 (허브 §6.4).</summary>
        private const string ReflectionName = "Reflection";

        private readonly PoolBot _bot;
        private readonly PoolMatch _asked;
        private readonly PoolMatch _working;
        private readonly object _gate = new object();
        private readonly Thread _thread;
        private readonly BotShot[] _looks;
        private readonly bool[] _hasLook;
        private Question _question;
        private Question _answered;
        private int _ticket;
        private bool _isClosed;
        private Exception _fault;
        private BotShot _chosen;
        private Shot _shot;
        private int _seat;

        /// <param name="isThreaded">끄면 묻는 그 자리에서 셈한다 (시험과 많은 판을 재는 데 쓴다).</param>
        public RivalMind(MatchSetup setup, Rival rival, Hand normal, bool isThreaded = true)
        {
            _bot = new PoolBot(setup, rival.Style, normal.Times(rival.HandScale));
            ShowsPocket = rival.Cat != ReflectionName;
            _asked = new PoolMatch(setup);
            _working = new PoolMatch(setup);
            _looks = new BotShot[setup.Table.PocketCount];
            _hasLook = new bool[setup.Table.PocketCount];
            if (!isThreaded) return;
            _thread = new Thread(Run) { IsBackground = true, Name = nameof(RivalMind) };
            _thread.Start();
        }

        private enum Question
        {
            None,
            Shot,
            Seat,
            Looks,
        }

        /// <summary>눈길이 칠 공만이 아니라 노리는 구멍까지 알려 주는 상대인가.</summary>
        public bool ShowsPocket { get; }

        /// <summary>무엇을 칠지 묻는다. 상대가 칠 차례인 판이어야 한다.</summary>
        public void AskShot(PoolMatch match) => Ask(Question.Shot, match);

        /// <summary>어디에 앉을지 묻는다. 상대가 자리를 고를 때여야 한다.</summary>
        public void AskSeat(PoolMatch match) => Ask(Question.Seat, match);

        /// <summary>내가 자리마다 앉으면 무엇을 칠지 묻는다. 내가 자리를 고를 때여야 한다.</summary>
        public void AskLooks(PoolMatch match) => Ask(Question.Looks, match);

        /// <summary>고른 샷과, 그것을 떨리는 손으로 칠 때 정말 나갈 샷. 아직 생각하고 있으면 false 다.</summary>
        public bool TryGetShot(out BotShot chosen, out Shot shot)
        {
            lock (_gate)
            {
                ThrowIfFaulted();
                chosen = _chosen;
                shot = _shot;
                return _answered == Question.Shot;
            }
        }

        public bool TryGetSeat(out int pocket)
        {
            lock (_gate)
            {
                ThrowIfFaulted();
                pocket = _seat;
                return _answered == Question.Seat;
            }
        }

        /// <summary>내가 그 구멍에 앉으면 상대가 칠 샷.</summary>
        public bool TryGetLook(int pocket, out BotShot look)
        {
            lock (_gate)
            {
                ThrowIfFaulted();
                look = _looks[pocket];
                return _hasLook[pocket];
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

        private void Ask(Question question, PoolMatch match)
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
                    BotShot chosen = _bot.ChooseShot(_working);
                    Shot shot = _bot.Tremble(_working, chosen);
                    lock (_gate)
                    {
                        if (ticket != _ticket) return;
                        _chosen = chosen;
                        _shot = shot;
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
                    for (int pocket = 0; pocket < _looks.Length; pocket++)
                    {
                        if (!_working.CanSit(pocket)) continue;
                        BotShot look = _bot.LookIfSeated(_working, pocket);
                        lock (_gate)
                        {
                            if (ticket != _ticket) return;
                            _looks[pocket] = look;
                            _hasLook[pocket] = true;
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
