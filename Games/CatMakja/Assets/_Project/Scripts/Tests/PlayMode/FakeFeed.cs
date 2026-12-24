using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>시험용 MatchFeed: 가짜 경기를 듣는 쪽에 잇고, 시험이 부르는 대로 구간과 사건을 낸다. 화면의 자리는 씬의 진짜 경기가 쓰던 카메라로 잰다.</summary>
    internal sealed class FakeFeed : MatchFeed
    {
        private float _elapsed;

        public FakeMatch Match { get; set; }

        /// <summary>카메라와 느낌 값을 빌려 올 진짜 경기.</summary>
        public MatchFeed Screen { get; set; }

        public override IMatchState State => Match;
        public override IMatchCast Cast => Match;
        public override FeelSettingsAsset Feel => Screen.Feel;
        public override bool IsPractice => false;
        public override bool IsBouncy => false;
        public override float Elapsed => _elapsed;
        public override float ResumeSecondsLeft => 0f;

        public override Vector2 ViewOf(int cat)
        {
            return Screen.ToView(new Vector2(Match.DrawX(cat), Match.DrawY(cat)));
        }

        public override Vector2 ToView(Vector2 point)
        {
            return Screen.ToView(point);
        }

        public void Begin()
        {
            RaiseMatchBegan();
        }

        public void Enter(MatchStage stage)
        {
            Match.Stage = stage;
            Match.StageTime = 0f;
            RaiseStageChanged();
        }

        public void SendFeel(SimEvent e)
        {
            RaiseFeel(e);
        }

        public void SendRecord(SimEvent e)
        {
            RaiseRecord(e);
        }

        public void Advance(float deltaTime)
        {
            _elapsed += deltaTime;
            Match.StageTime += deltaTime;
            RaiseAdvanced();
        }
    }
}
