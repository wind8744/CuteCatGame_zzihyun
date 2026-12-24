using System;
using System.Collections.Generic;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>세션이 내보낸 것을 모두 적는다: 확정 프레임마다의 해시, 기록 흐름과 느낌 흐름과 물린 사건.</summary>
    internal sealed class Recorder : ISessionSink
    {
        public List<uint> Hashes { get; } = new List<uint>();
        public List<Stamped> Confirmed { get; } = new List<Stamped>();
        public List<Stamped> Felt { get; } = new List<Stamped>();
        public List<Stamped> Retracted { get; } = new List<Stamped>();

        /// <summary>확정 세계의 지금 해시. 판이 세션을 만든 뒤에 건다.</summary>
        public Func<uint> HashNow { get; set; }

        /// <summary>확정 프레임과 확정 사건이 차례대로 오는지 본다. 장부만 따로 시험할 때는 끈다.</summary>
        public bool ChecksOrder { get; set; } = true;

        public void OnConfirmedFrame(int frame)
        {
            if (frame != Hashes.Count) throw new BedException("확정 프레임이 차례대로 오지 않았다: " + frame + " (기다린 것 " + Hashes.Count + ")");
            Hashes.Add(HashNow());
        }

        public void OnConfirmedEvent(in SimEvent e, int tick, int frame)
        {
            if (ChecksOrder && frame != Hashes.Count) throw new BedException("확정 사건이 지난 프레임의 것이다: " + frame);
            Confirmed.Add(new Stamped(e, tick, frame));
        }

        public void OnFeltEvent(in SimEvent e, int tick, int frame)
        {
            Felt.Add(new Stamped(e, tick, frame));
        }

        public void OnRetractedEvent(in SimEvent e, int tick, int frame)
        {
            Retracted.Add(new Stamped(e, tick, frame));
        }
    }
}
