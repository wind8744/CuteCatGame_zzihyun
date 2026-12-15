namespace CatGames.CatMakja.Sim.Ai
{
    /// <summary>고양이 하나의 판단 수치 (허브 §10.2). SO_Persona_* 에서 복사해 온다. 능력은 여기 없다.</summary>
    public sealed class AiPersona
    {
        public string Name { get; set; }
        public CatSpec Spec { get; set; }

        /// <summary>반응 시간 (초). 이만큼 지난 세계를 본다.</summary>
        public float React { get; set; }

        /// <summary>본 것이 옛것임을 어림해 메우는 정도 (0..1). 제 반응 시간에만 듣고, 난이도가 더한 늦음은 메우지 못한다.</summary>
        public float Predict { get; set; }

        /// <summary>조준 오차 (라디안의 표준편차).</summary>
        public float AimSigma { get; set; }

        /// <summary>성급함. 밀치기를 거는 거리에 곱한다.</summary>
        public float Eager { get; set; }

        /// <summary>달릴 때 속임 동작을 쓰는 정도 (0..1).</summary>
        public float Juke { get; set; }

        /// <summary>달릴 때 길을 막은 상대를 먼저 밀치는 정도 (0..1). 낮으면 걸어 들어가다 맞는다.</summary>
        public float Strike { get; set; }

        /// <summary>실수 빈도 (0..1).</summary>
        public float Mistake { get; set; }

        /// <summary>틈 안에 서서 몸으로 막는가.</summary>
        public bool Plug { get; set; }

        /// <summary>상대의 헛손질을 기다리는 정도 (0..1).</summary>
        public float Patience { get; set; }
        public Formation Formation { get; set; }

        /// <summary>사람과 짝일 때의 대형. 성급한 나비는 사람과는 번갈아 앞지른다 (같은 길목에 몰리면 사람의 몫이 준다).</summary>
        public Formation FormationWithHuman { get; set; }

        /// <summary>모아 치기를 쓰는 정도 (0..1).</summary>
        public float ChargeLike { get; set; }

        /// <summary>구르는 깃발 고양이를 따라가 한 대 더 치는 정도 (0..1).</summary>
        public float FollowLike { get; set; }

        /// <summary>근성 두 칸에서 다음 길목으로 물러나는 정도 (0..1).</summary>
        public float RetreatLike { get; set; }

        /// <summary>대표 소품. 대진이 따로 정하지 않으면 이것을 가져온다 (허브 §10.2).</summary>
        public ItemKind Item { get; set; }

        /// <summary>쓰기 좋은 때를 볼 때마다 소품을 쓰는 정도 (0..1).</summary>
        public float ItemLike { get; set; }

        /// <summary>굴러오는 털실을 비키지 않고 되돌려 치는 정도 (0..1).</summary>
        public float YarnReturn { get; set; }

        /// <summary>버릇: 구르는 털실을 쫓는 시간 (초). 0 이면 쫓지 않는다.</summary>
        public float YarnChase { get; set; }

        /// <summary>버릇: 청소기(탄 것도 순찰도)가 이만큼 가까우면 물러난다 (u). 0 이면 길에서 비키기만 한다.</summary>
        public float VacuumShy { get; set; }

        /// <summary>버릇: 장화가 이만큼 가까우면 비켜 틈을 내준다 (u). 0 이면 부딪치지 않을 만큼만 비킨다.</summary>
        public float BootShy { get; set; }

        /// <summary>버릇: 젖은 바닥이 깔린 틈을 꺼리는 정도 (틈을 고르는 셈에서 뺀다).</summary>
        public float WetShy { get; set; }

        /// <summary>버릇: 생선 좌판 앞에서 한눈을 파는 시간 (초).</summary>
        public float StallGaze { get; set; }

        /// <summary>버릇: 깃발 고양이가 이보다 멀면 존다 (u). 조는 난이도에서만 듣는다.</summary>
        public float DozeRange { get; set; }

        /// <summary>실수 주머니의 가중치 (허브 §10.3). 사람 흉내 두뇌는 쓰지 않는다: 늘 늦은 반응이다.</summary>
        public float LateWeight { get; set; }
        public float WhiffWeight { get; set; }
        public float FooledWeight { get; set; }
        public float OwnItemWeight { get; set; }
        public float OwnGoalWeight { get; set; }
        public float HabitWeight { get; set; }

        /// <summary>사람 자리인가. 짝꿍이 첫 맞붙음을 양보하고, 난이도가 붙지 않는다.</summary>
        public bool IsHuman { get; set; }
    }
}
