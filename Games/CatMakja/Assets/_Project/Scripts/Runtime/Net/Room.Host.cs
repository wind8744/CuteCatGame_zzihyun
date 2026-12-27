using CatGames.CatMakja.Sim;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    // 방장의 방: 인사를 가려 받고, 청을 검사해 넣고, 상태를 돌리고, 경기를 연다
    public sealed partial class Room
    {
        private const int TurnsPerMatch = 2;
        private const int TurnNumbers = TurnSetup.MaxTurn + 1;
        private const uint CourseStream = 0xC0u;
        private const uint OrderStream = 0x5Eu;

        private readonly bool[] _member = new bool[MaxPeers];
        private readonly RoomEnd[] _refusal = new RoomEnd[MaxPeers];
        private readonly bool[] _owesState = new bool[MaxPeers];
        private readonly bool[] _owesRefusal = new bool[MaxPeers];
        private readonly int[] _seq = new int[MaxPeers];
        private readonly RoomAnswer[] _reply = new RoomAnswer[MaxPeers];
        private readonly double[] _heard = new double[MaxPeers];
        private readonly double[] _quiet = new double[MaxPeers];

        // 손님마다 지금 받을 수 있는 청의 수 (너무 잦은 청을 가린다)
        private readonly double[] _askBudget = new double[MaxPeers];

        // 받지 않았거나 내보낸 기기를 끊기까지: 까닭이 줄을 떠난 뒤 기다린 시간, 까닭이 줄을 떠나기를 기다린 시간
        private readonly double[] _kickLinger = new double[MaxPeers];
        private readonly double[] _kickWait = new double[MaxPeers];

        // 이어져 있는데 방에 받지도 거절하지도 않은 기기가 그렇게 있은 시간 (인사를 하지 않았거나 읽을 수 없는 인사를 보냈다)
        private readonly double[] _unmet = new double[MaxPeers];

        // 여는 기한에 내보낼 손님 (GiveUpOpening 이 고리를 돌기 전에 적어 둔다)
        private readonly bool[] _late = new bool[MaxPeers];
        private int _matches;
        private int _lastFirstTeam;

        // 이어 가는 시리즈 (M2 D5): 결과에서 모두가 한 판 더를 고르면 다음 판이고, 방으로 돌아가면 버린다. 달리는 차례의 첫 사람은 시리즈의 씨앗이 정한다.
        private bool _hasSeries;
        private uint _seriesSeed;

        // 시작한 경기를 모두가 열기를 기다린 시간 (이 기기가 깨어 있던 시간으로 잰다)
        private double _opening;

        private void OpenAsHost()
        {
            State.SetHuman(0, LocalId, _setup.Fur);
            for (int seat = 1; seat < RoomState.SeatCount; seat++)
            {
                State.SetAi(seat, seat - 1);
            }

            State.Revision = 1u;
            Status = RoomStatus.Joined;
            _changed = true;
        }

        private void HostHears(int from, int kind, ref NetReader r)
        {
            if (from < 0 || from >= MaxPeers || from == LocalId)
            {
                Stats.Unwelcome++;
                return;
            }

            switch (kind)
            {
                case RoomWire.Hello:
                    HearHello(from, ref r);
                    break;
                case RoomWire.Ask:
                    HearAsk(from, ref r);
                    break;
                default:
                    Stats.Unknown++;
                    break;
            }
        }

        private void HearHello(int from, ref NetReader r)
        {
            // 규약 번호와 빌드 번호는 어느 버전에서나 맨 앞이다: 번호가 다르면 뒤는 읽지 않는다
            int version = r.Byte();
            int build = r.Int();
            if (r.IsBroken)
            {
                Stats.Broken++;
                return;
            }

            if (_member[from] || _refusal[from] != RoomEnd.None)
            {
                Stats.Unwelcome++;
                return;
            }

            if (version != RoomWire.Version)
            {
                TurnAway(from, RoomEnd.Version, build);
                return;
            }

            uint sim = r.UInt();
            uint lists = r.UInt();
            uint floats = r.UInt();
            int fur = r.Byte();
            if (r.IsBroken || r.Left != 0)
            {
                Stats.Broken++;
                return;
            }

            RoomIdentity me = _setup.Identity;
            int seat = _rules.FreeSeat(State);
            if (sim != me.SimPrint || lists != _limits.Print()) TurnAway(from, RoomEnd.Version, build);
            else if (floats != me.FloatClass) TurnAway(from, RoomEnd.DeviceClass, build);
            else if (State.Phase != RoomPhase.Lobby) TurnAway(from, RoomEnd.MatchRunning, build);
            else if (State.PeopleCount >= _rules.MaxPeople || seat == RoomState.NoSeat) TurnAway(from, RoomEnd.RoomFull, build);
            else Admit(from, seat, fur < _limits.FurCount ? fur : 0);
        }

        private void Admit(int peer, int seat, int fur)
        {
            _member[peer] = true;
            _seq[peer] = 0;
            _reply[peer] = RoomAnswer.Ok;
            _heard[peer] = _link.LastHeard(peer);
            _quiet[peer] = 0.0;
            _askBudget[peer] = _setup.AskBurst;
            State.SetHuman(seat, peer, fur);

            // 사람이 늘었다: 먼저 준비한 사람은 새 모양을 보고 다시 준비한다
            State.Restamp();
            Commit();
        }

        private void TurnAway(int peer, RoomEnd reason, int build)
        {
            Refuse(peer, reason);
            Stats.TurnedAway++;
            _turnedAway = true;
            _awayReason = reason;
            _awayBuild = build;
        }

        // 그 기기에 까닭을 알리고, 조금 뒤에 연결을 끊는다 (TickHost). 이 연결로는 다시 받지 않는다.
        private void Refuse(int peer, RoomEnd reason)
        {
            _refusal[peer] = reason;
            _kickLinger[peer] = 0.0;
            _kickWait[peer] = 0.0;
            SendRefusal(peer);
        }

        // 손님을 내보낸다 (침묵, 못 연 경기): 자리를 비우고, 그 손님에게 가려던 것을 버리고, 까닭만 남긴다 (돌아오면 알 수 있게)
        private void Drop(int peer, RoomEnd reason)
        {
            Stats.Dropped++;
            Remove(peer);
            _link.DropPendingFor(peer);
            Refuse(peer, reason);
        }

        private void HearAsk(int from, ref NetReader r)
        {
            int seq = r.Byte();
            int ask = r.Byte();
            int a = r.Byte();
            int b = r.Byte();
            if (r.IsBroken || r.Left != 0)
            {
                Stats.Broken++;
                return;
            }

            if (!_member[from])
            {
                Stats.Unwelcome++;
                return;
            }

            if (ask == (int)RoomAsk.None || ask > (int)RoomAsk.Gentle)
            {
                Stats.Unknown++;
                return;
            }

            if (seq == _seq[from])
            {
                // 같은 청이 두 번 왔다 (신뢰 길에서는 없는 일이다)
                Stats.Stale++;
                return;
            }

            // 너무 잦은 청은 넣지 않는다 (받아 주면 그때마다 모두에게 상태가 돈다). 답은 그 손님에게만 가고, 줄에는 가장 새 상태 하나만 선다.
            // 몫을 쓰지 않는 청이 둘 있다 (S7d): 경기를 열었다는 말과 결과 뒤의 첫 뜻. 막히면 경기가 서거나 남들이 기다리는데, 한 경기에 한 번만
            // 상태를 바꾸는 말이라 쏟아 내도 퍼질 것이 없다 (되풀이는 그 손님에게만 답한다). 뜻을 바꾸는 것은 몫을 쓴다: 번갈아 바꾸며 쏟아 내도 몫만큼만 퍼진다.
            if (!IsFreeAsk(from, (RoomAsk)ask))
            {
                if (_askBudget[from] < 1.0)
                {
                    Stats.Throttled++;
                    _seq[from] = seq;
                    _reply[from] = RoomAnswer.Busy;
                    SendState(from);
                    return;
                }

                _askBudget[from] -= 1.0;
            }

            RoomAnswer verdict = _rules.Judge(State, _limits, from, LocalId, (RoomAsk)ask, a, b);
            _seq[from] = seq;
            _reply[from] = verdict;
            if (verdict != RoomAnswer.Ok)
            {
                Stats.Rejected++;
                SendState(from);
                return;
            }

            // 바뀐 것이 없으면 (같은 값을 다시 골랐다) 청한 손님에게만 답한다
            if (!Take(from, (RoomAsk)ask, a, b)) SendState(from);
        }

        // 청의 몫을 쓰지 않는 청인가: 경기를 열었다는 말, 결과 단계에서 아직 뜻을 내지 않은 손님의 첫 뜻
        private bool IsFreeAsk(int from, RoomAsk ask)
        {
            if (ask == RoomAsk.Loaded) return true;
            return ask == RoomAsk.Vote && State.Phase == RoomPhase.Result && State.Vote(State.SeatOf(from)) == RoomVote.None;
        }

        // 검사를 지난 일을 넣는다 (방장의 제 일도 여기로 온다). 상태가 바뀌었으면 모두에게 돌리고 참이다.
        private bool Take(int peer, RoomAsk ask, int a, int b)
        {
            if (ask == RoomAsk.EndMatch)
            {
                RoomMatch m = State.Match;
                m.SetSeries(m.Games, m.Game, m.Wins(0) + (a == 0 ? 1 : 0), m.Wins(1) + (a == 1 ? 1 : 0), a);
                State.Phase = RoomPhase.Result;
                State.ClearVotes();
                Commit();
                return true;
            }

            if (!_rules.Apply(State, peer, ask, a, b)) return false;
            Commit();
            if (ask == RoomAsk.Vote) Settle();
            return true;
        }

        // 결과 뒤의 뜻을 모은다: 하나라도 방으로면 모두 방으로, 결과를 본 사람이 모두 한 판 더면 새 경기 (그 모양으로 열 수 없으면 방으로).
        // 따르는 사람 (그 판이 제 기기에서 접혔거나 혼자 끝냈다) 은 세지 않는다: 막지도 끌지도 않고 남들이 고른 대로 간다.
        // 모두가 따르면 고를 사람이 없으니 방으로 돌아간다 (아무도 갇히지 않는다). 시리즈가 끝나지 않았으면 한 판 더가 그 시리즈의 다음 판이다.
        // 뜻이 바뀔 때와 Tick 마다 본다: 지연을 다시 재는 중이면 (한 번도 못 잰 손님) 시리즈를 버리지 않고 다음 Tick 에 다시 본다.
        private void Settle()
        {
            if (State.Phase != RoomPhase.Result) return;
            int deciding = 0;
            int waiting = 0;
            for (int seat = 0; seat < RoomState.SeatCount; seat++)
            {
                if (!State.IsHuman(seat)) continue;
                RoomVote vote = State.Vote(seat);
                if (vote == RoomVote.Lobby)
                {
                    BackToLobby();
                    return;
                }

                if (vote == RoomVote.Follow) continue;
                deciding++;
                if (vote != RoomVote.Again) waiting++;
            }

            if (deciding == 0)
            {
                BackToLobby();
                return;
            }

            if (waiting > 0) return;
            if (_rules.ShapeBlock(State) != RoomStartBlock.None) BackToLobby();
            else if (IsMeasured()) Begin();
        }

        private void BackToLobby()
        {
            _hasSeries = false;
            State.Phase = RoomPhase.Lobby;
            State.ClearVotes();
            State.ResetLoaded(false);
            State.Restamp();
            Commit();
        }

        // 시작한 경기가 흐르기 전에 거둔다: 누군가 열지 못했다. 모두 방으로 돌아가 다시 고른다.
        private void CancelMatch()
        {
            _canceled = true;
            BackToLobby();
        }

        // 경기를 연다: 지금의 방을 굳혀 조건을 만든다. 씨앗은 경기마다 새로 나오고, 달리는 차례는 판마다 바뀌고, 턴 번호는 둘씩 오른다.
        private void Begin()
        {
            RoomMatch m = State.Match;
            int number = _matches++;
            uint seed = SimRandom.Mix(_setup.Seed, (uint)number + 1u);
            if (seed == 0u) seed = 1u;
            m.Number = number;
            m.Seed = seed;
            m.Course = State.Course == RoomState.AnyCourse
                ? _limits.CourseAt((int)(SimRandom.Mix(seed, CourseStream) % (uint)_limits.CourseCount))
                : State.Course;
            // 사람끼리 겨루는 경기의 AI 는 늘 보통이다 (공정하게). 협동의 상대만 방장이 고른 수준이다.
            // 상대 편에 사람이 없는가로 본다: 협동의 시리즈 도중에 한 사람이 나가도 남은 판의 수준이 그대로다.
            bool hasNoRival = State.PeopleOn(0) == 0 || State.PeopleOn(1) == 0;
            m.Level = hasNoRival && State.IsGentle ? _limits.GentleLevel : _limits.Level;
            m.FirstTeam = number == 0 ? (int)(seed & 1u) : 1 - _lastFirstTeam;
            m.FirstTurn = (number * TurnsPerMatch) % TurnNumbers;
            m.Delay = _setup.Rollback.DelayFor(FarthestOneWay());
            if (m.Delay > RoomMatch.MaxDelay) m.Delay = RoomMatch.MaxDelay;
            for (int seat = 0; seat < RoomState.SeatCount; seat++)
            {
                bool isHuman = State.IsHuman(seat);
                m.SetSeat(seat, State.Peer(seat), State.Fur(seat), State.Mate(seat), isHuman ? _limits.StartItem : _limits.MateItem);
            }

            BeginGame(m, seed);
            _lastFirstTeam = m.FirstTeam;
            State.Phase = RoomPhase.Match;
            State.ClearVotes();
            State.ResetLoaded(_setup.LoadSeconds <= 0.0);
            _opening = 0.0;
            _started = true;
            Commit();
        }

        // 시리즈의 칸을 채운다. 끝나지 않은 시리즈가 있으면 그 다음 판이고 (접힌 판은 같은 번호로 다시 한다), 없으면 새 시리즈다:
        // 지금 어느 팀이든 사람이 둘이면 3판 2선승, 아니면 한 판. 길이는 여기서 굳는다 (도중에 누가 나가도 그대로다).
        private void BeginGame(RoomMatch m, uint seed)
        {
            if (_hasSeries && !m.IsSeriesOver)
            {
                m.SetSeries(m.Games, m.Wins(0) + m.Wins(1), m.Wins(0), m.Wins(1), RoomMatch.Undecided);
            }
            else
            {
                bool isSeries = State.PeopleOn(0) > 1 || State.PeopleOn(1) > 1;
                m.SetSeries(isSeries ? RoomMatch.SeriesGames : RoomMatch.SingleGame, 0, 0, 0, RoomMatch.Undecided);
                _seriesSeed = SimRandom.Mix(seed, OrderStream);
                _hasSeries = true;
            }

            for (int team = 0; team < RoomState.TeamCount; team++)
            {
                m.SetRunner(team, RunnerOf(team, m.Game + (int)((_seriesSeed >> team) & 1u)));
            }
        }

        // 그 팀에서 turn 째로 달릴 자리: 팀의 사람들이 자리 차례로 번갈아 달린다. 사람이 없는 팀은 AI 둘이 번갈아 달린다.
        // 지금 방에 있는 사람으로 센다: 도중에 한 사람이 나갔으면 남은 사람이 매 판 달린다.
        private int RunnerOf(int team, int turn)
        {
            int first = team * RoomState.SeatsPerTeam;
            int people = State.PeopleOn(team);
            int pick = turn % (people > 0 ? people : RoomState.SeatsPerTeam);
            for (int seat = first; seat < first + RoomState.SeatsPerTeam; seat++)
            {
                if (people > 0 && !State.IsHuman(seat)) continue;
                if (pick == 0) return seat;
                pick--;
            }

            return first;
        }

        // 가장 먼 쌍의 한쪽 지연 (초): 방장과 손님은 왕복의 반, 손님끼리는 방장을 두 번 건넌다
        private double FarthestOneWay()
        {
            double first = 0.0;
            double second = 0.0;
            for (int seat = 0; seat < RoomState.SeatCount; seat++)
            {
                int peer = State.Peer(seat);
                if (peer == RoomState.NoPeer || peer == LocalId) continue;
                double oneWay = _link.Clock(peer).Rtt * 0.5;
                if (oneWay > first)
                {
                    second = first;
                    first = oneWay;
                }
                else if (oneWay > second)
                {
                    second = oneWay;
                }
            }

            return first + second;
        }

        // 손님마다 지연을 한 번은 쟀는가
        private bool IsMeasured()
        {
            for (int seat = 0; seat < RoomState.SeatCount; seat++)
            {
                int peer = State.Peer(seat);
                if (peer != RoomState.NoPeer && peer != LocalId && !_link.Clock(peer).IsMeasured) return false;
            }

            return true;
        }

        // 손님이 방을 떠났다 (나감, 끊김, 침묵): 그 자리를 AI 로 돌린다. 경기 중이면 경기의 조건은 그대로고 감독이 그 자리를 대신한다.
        private void Remove(int peer)
        {
            _member[peer] = false;
            _owesState[peer] = false;
            int seat = State.SeatOf(peer);
            if (seat == RoomState.NoSeat) return;

            // 경기가 흐르기 전에 사람이 빠졌다: 그 경기는 열지 않는다 (남은 사람이 처음부터 AI 와 하게 두지 않는다)
            bool isOpening = IsOpening();
            int mate = _rules.FreeMate(State, _limits);
            State.SetAi(seat, mate);
            if (isOpening)
            {
                CancelMatch();
                return;
            }

            if (State.Phase == RoomPhase.Lobby) State.Restamp();
            Commit();
            Settle();
        }

        private void Forget(int peer)
        {
            _member[peer] = false;
            _refusal[peer] = RoomEnd.None;
            _owesState[peer] = false;
            _owesRefusal[peer] = false;
            _seq[peer] = 0;
            _reply[peer] = RoomAnswer.Ok;
            _quiet[peer] = 0.0;
            _askBudget[peer] = 0.0;
            _kickLinger[peer] = 0.0;
            _kickWait[peer] = 0.0;
            _unmet[peer] = 0.0;
        }

        private void Commit()
        {
            State.Revision++;
            _changed = true;
            for (int peer = 0; peer < MaxPeers; peer++)
            {
                if (_member[peer]) SendState(peer);
            }
        }

        private void SendState(int peer)
        {
            NetWriter w = _link.BeginRoom(RoomWire.State);
            w.Byte(_seq[peer]);
            w.Byte((int)_reply[peer]);
            State.Write(ref w);

            // 상태는 통째로 간다: 그 손님에게 아직 못 보낸 옛 상태는 버리고 이것 하나만 줄에 둔다
            _owesState[peer] = !_link.SendRoomLatest(peer, w);
            if (!_owesState[peer]) Stats.StatesSent++;
        }

        private void SendRefusal(int peer)
        {
            NetWriter w = _link.BeginRoom(RoomWire.Refuse);
            w.Byte((int)_refusal[peer]);
            w.Int(_setup.Identity.Build);
            _owesRefusal[peer] = !_link.SendRoom(peer, w);
        }

        private void TickHost(double step)
        {
            if (IsOpening())
            {
                _opening += step;
                if (_opening >= _setup.LoadSeconds) GiveUpOpening();
            }

            for (int peer = 0; peer < MaxPeers; peer++)
            {
                if (_owesRefusal[peer]) SendRefusal(peer);
                if (_refusal[peer] != RoomEnd.None) TickKick(peer, step);
                if (!_member[peer])
                {
                    if (_refusal[peer] == RoomEnd.None) TickStranger(peer, step);
                    continue;
                }

                if (_owesState[peer]) SendState(peer);
                if (_askBudget[peer] < _setup.AskBurst)
                {
                    _askBudget[peer] += step * _setup.AskRefillPerSecond;
                    if (_askBudget[peer] > _setup.AskBurst) _askBudget[peer] = _setup.AskBurst;
                }

                // 씬을 읽는 기기는 말이 없다: 아직 열지 못한 손님의 침묵은 여는 기한이 가른다.
                // 여는 중인지는 손님마다 다시 묻는다: 이 고리가 앞 번호를 내보내면 경기를 거두거나 (모두의 "열었다" 가 지워진다) 새 경기가 열린다.
                if (IsOpening() && !State.IsLoaded(State.SeatOf(peer)))
                {
                    _heard[peer] = _link.LastHeard(peer);
                    _quiet[peer] = 0.0;
                    continue;
                }

                double heard = _link.LastHeard(peer);
                if (heard != _heard[peer])
                {
                    _heard[peer] = heard;
                    _quiet[peer] = 0.0;
                    continue;
                }

                _quiet[peer] += step;
                if (_quiet[peer] < _setup.SilenceSeconds) continue;

                // 오래 말이 없다: 자리를 비우고, 돌아오면 알 수 있게 까닭을 남긴다 (이 연결로는 다시 받지 않는다)
                Drop(peer, RoomEnd.Dropped);
            }

            // 지연을 재느라 미룬 한 판 더를 다시 본다
            Settle();
        }

        // 받지 않았거나 내보낸 기기의 연결을 끊는다: 까닭이 줄을 떠나고 KickSeconds 뒤에 (끊으면 가던 말이 닿는다는 보장이 없다).
        // 끊어야 번호가 빈다: 죽은 기기의 자리가 전송의 끊김 기한까지 남지 않는다. 끊으면 채널이 나감을 알리고 그때 이 기기의 것을 잊는다.
        private void TickKick(int peer, double step)
        {
            if (!_link.IsConnected(peer)) return;
            if (_owesRefusal[peer] || _link.HasPendingFor(peer))
            {
                _kickWait[peer] += step;
                if (_kickWait[peer] < _setup.KickGiveUpSeconds) return;
            }
            else
            {
                _kickLinger[peer] += step;
                if (_kickLinger[peer] < _setup.KickSeconds) return;
            }

            Stats.Kicked++;
            _kickLinger[peer] = 0.0;
            _kickWait[peer] = 0.0;
            _link.Disconnect(peer);
        }

        // 이어져 있는데 인사를 하지 않은 (또는 읽을 수 없는 인사만 보낸) 기기를 기한 뒤에 끊는다 (S7d): 방에 받지도 거절하지도 않은 연결이
        // 번호를 쥔 채 남지 않는다. 기한은 손님이 스스로 인사의 답을 기다리는 시간 (GreetSeconds) 보다 길다: 느린 망의 손님은 제 쪽에서 먼저 그만둔다.
        private void TickStranger(int peer, double step)
        {
            if (peer == LocalId || _setup.HelloSeconds <= 0.0 || !_link.IsConnected(peer))
            {
                _unmet[peer] = 0.0;
                return;
            }

            _unmet[peer] += step;
            if (_unmet[peer] < _setup.HelloSeconds) return;
            Stats.Unmet++;
            _unmet[peer] = 0.0;
            _link.Disconnect(peer);
        }

        // 시작한 경기가 아직 흐르지 않는가 (누군가 열고 있다)
        private bool IsOpening()
        {
            return State.Phase == RoomPhase.Match && !State.IsLive;
        }

        // 여는 기한이 지났다: 못 연 손님의 자리를 비우고 까닭을 알린다 (그 손님이 뒤늦게 열면 읽는다). 방장 스스로 못 열었어도 경기를 거둔다.
        // 이미 연 손님은 방에 남는다.
        private void GiveUpOpening()
        {
            // 누가 못 열었는지 먼저 적는다: 첫 손님을 내보내면 경기를 거두며 모두의 "열었다" 가 지워져, 그 뒤에 물으면 연 손님까지 못 연 것으로 보인다
            for (int peer = 0; peer < MaxPeers; peer++)
            {
                _late[peer] = _member[peer] && !State.IsLoaded(State.SeatOf(peer));
            }

            for (int peer = 0; peer < MaxPeers; peer++)
            {
                if (!_late[peer] || !_member[peer]) continue;
                Drop(peer, RoomEnd.SlowLoad);
            }

            if (IsOpening()) CancelMatch();
        }
    }
}
