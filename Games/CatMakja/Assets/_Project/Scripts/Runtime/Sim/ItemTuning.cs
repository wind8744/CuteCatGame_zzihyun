namespace CatGames.CatMakja.Sim
{
    /// <summary>소품 다섯의 수치 한 벌. 값은 SO_ItemTuning_Main 에서 복사해 온다 (허브 §8).</summary>
    public sealed class ItemTuning
    {
        // 함께
        public int UsesPerTurn { get; set; }

        /// <summary>청소기는 길고 센 대신 쓰는 횟수가 따로다.</summary>
        public int VacuumUsesPerTurn { get; set; }

        /// <summary>한 번 쓴 뒤 다시 쓰기까지의 시간 (초). 두 번 누름에 둘 다 나가지 않게 한다.</summary>
        public float ReuseSeconds { get; set; }

        /// <summary>구르거나 날다가 누른 소품 단추를 이만큼 기억한다 (초, 사람의 누름만).</summary>
        public float PressBufferSeconds { get; set; }

        /// <summary>상자와 청소기의 정면: 바라보는 쪽에서 좌우로 이 각까지.</summary>
        public float FrontDegrees { get; set; }

        // 털실 뭉치
        public float YarnThrowSeconds { get; set; }
        public float YarnSpeed { get; set; }
        public float YarnRadius { get; set; }
        public float YarnPower { get; set; }
        public int YarnMaxBounces { get; set; }
        public float YarnLifeSeconds { get; set; }

        /// <summary>털실의 조준 보정이 닿는 거리 (사람만).</summary>
        public float YarnAimRange { get; set; }

        // 상자
        public float BoxSeconds { get; set; }
        public float BoxMoveScale { get; set; }
        public int BoxFrontHits { get; set; }
        public float BoxBouncePower { get; set; }

        // 용수철 발판
        public float SpringPlaceSeconds { get; set; }
        public float SpringPlaceAhead { get; set; }
        public float SpringRadius { get; set; }
        public float SpringDistance { get; set; }
        public float SpringFlySeconds { get; set; }
        public float SpringLandRadius { get; set; }
        public float SpringLandPower { get; set; }
        public float SpringLandRecover { get; set; }
        public float SpringLifeSeconds { get; set; }
        public int SpringUses { get; set; }
        public float SpringRearmSeconds { get; set; }

        // 오이
        /// <summary>오이가 굴러가서 서기까지의 시간 (초). 서면 그때부터 듣는다.</summary>
        public float CucumberArmSeconds { get; set; }

        /// <summary>오이가 보는 쪽 앞으로 굴러가는 거리 (u). 벽에 닿으면 벽을 따라 선다.</summary>
        public float CucumberRollAhead { get; set; }
        public float CucumberRadius { get; set; }
        public float CucumberJump { get; set; }
        public float CucumberJumpSeconds { get; set; }
        public float CucumberStunSeconds { get; set; }
        public float CucumberLifeSeconds { get; set; }

        /// <summary>놓인 오이의 몸 크기. 털실과 청소기가 이만큼 가까우면 치운다.</summary>
        public float CucumberBody { get; set; }

        // 로봇 청소기
        public float VacuumMountSeconds { get; set; }

        /// <summary>제때 내린 뒤 비틀거리는 시간. 이때는 받아치기를 당한다.</summary>
        public float VacuumStepOffSeconds { get; set; }
        public float VacuumSeconds { get; set; }
        public float VacuumSpeed { get; set; }
        public float VacuumTurnDegrees { get; set; }
        public float VacuumRadius { get; set; }
        public float VacuumPower { get; set; }

        /// <summary>벽면과 이루는 각이 이보다 크게 박으면 내린다.</summary>
        public float VacuumCrashDegrees { get; set; }
        public float VacuumDizzySeconds { get; set; }

        /// <summary>한 턴에 그 소품을 쓰는 횟수.</summary>
        public int UsesOf(ItemKind kind)
        {
            return kind == ItemKind.Vacuum ? VacuumUsesPerTurn : UsesPerTurn;
        }
    }
}
