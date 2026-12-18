using UnityEngine;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 잣대의 "걷기만" 손 (허브 §14.4): 달릴 때는 걷기만 하고, 막을 때는 길목을 지키고 서서 닿을 때만 민다.
    /// 매운맛 리그처럼 가까우면 누르는 ScriptedPlayer 로는 이기기 어려운 판을 끝까지 이겨야 하는 테스트가 쓴다. 같은 세계에서는 같은 입력을 낸다.
    /// </summary>
    internal sealed class GuardHand
    {
        private AiTuning _ai;
        private MatchDirector _director;
        private IBrain _brain;

        public SimInput Think(MatchDirector director)
        {
            if (director != _director)
            {
                if (_director != null) _director.TurnStarted -= OnTurnStarted;
                _director = director;
                _director.TurnStarted += OnTurnStarted;
                _brain = null;
            }

            if (_brain == null)
            {
                // 수치 에셋은 Game 씬이 물고 있다: 경기가 열린 뒤에 찾는다
                _ai ??= Resources.FindObjectsOfTypeAll<AiTuningAsset>()[0].ToSim();
                AiPersona persona = Object.FindAnyObjectByType<MatchRunner>().Player.ToSim();
                _brain = Seat.Player(persona, Yardstick.Walk, ItemKind.None).MakeBrain(_ai, null, director.PlayerRuns);
                _brain.Reset(director.World, director.PlayerCat, director.Seed + (uint)director.Half);
            }

            return _brain.Think(director.World);
        }

        // 턴마다 달리는 쪽과 막는 쪽이 바뀐다: 그 턴의 두뇌를 새로 앉힌다
        private void OnTurnStarted()
        {
            _brain = null;
        }
    }
}
