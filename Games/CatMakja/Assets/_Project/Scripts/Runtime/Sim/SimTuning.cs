namespace CatGames.CatMakja.Sim
{
    /// <summary>몸싸움과 턴 규칙의 수치 한 벌. 값은 SO_SimTuning_Main 에서 복사해 온다 (허브 §7.2).</summary>
    public sealed class SimTuning
    {
        public const int TicksPerSecond = 60;
        public const float Dt = 1f / TicksPerSecond;

        // 고양이
        public float CatRadius { get; set; }
        public float WalkSpeed { get; set; }

        // 밀치기
        public float ShoveWindup { get; set; }
        public float ShoveLungeTime { get; set; }
        public float ShoveLungeSpeed { get; set; }

        /// <summary>헛친 뒤 굳는 시간. 맞혔을 때는 ShoveRecoverOnHit 이다: 헛손질에만 값을 매긴다.</summary>
        public float ShoveRecover { get; set; }

        /// <summary>맞힌 뒤 굳는 시간.</summary>
        public float ShoveRecoverOnHit { get; set; }

        /// <summary>
        /// 견줄 값: 개발 빌드의 "헛치기 짧게" 가 ShoveRecover 자리에 넣는다 (MatchRunner). 시뮬레이션은 읽지 않는다.
        /// 두 값 가운데 하나로 정해지면 이 줄과 전환 단추를 지운다.
        /// </summary>
        public float ShoveRecoverShort { get; set; }
        public float ShoveCooldown { get; set; }
        public float HitRange { get; set; }

        // 모아 치기
        public float ChargeMinHold { get; set; }
        public float ChargeMaxHold { get; set; }
        public float ChargeMoveScale { get; set; }
        public float ChargeLungeTime { get; set; }
        public float ChargeLungeSpeed { get; set; }
        public float ChargePowerMin { get; set; }
        public float ChargePowerMax { get; set; }
        public float ChargeRecover { get; set; }
        public float ChargeRecoverOnHit { get; set; }
        public float ChargeCooldown { get; set; }

        // 날아감
        public float LaunchSpeed { get; set; }
        public float AirTimeBase { get; set; }
        public float AirTimePerPower { get; set; }
        public float RollDecel { get; set; }
        public float RollStopSpeed { get; set; }
        public float GetUpTime { get; set; }
        public float GetUpImmunity { get; set; }
        public float WallBounce { get; set; }
        public float CounterScale { get; set; }
        public float ClashDot { get; set; }
        public float ClashPower { get; set; }
        public float BowlMinSpeed { get; set; }
        public float BowlTransfer { get; set; }
        public float BowlKeep { get; set; }

        // 근성
        public float GritPerStack { get; set; }
        public int GritMax { get; set; }
        public float ArmorSeconds { get; set; }
        public float ArmorBouncePower { get; set; }
        public int GritAfterArmor { get; set; }
        public float StuckSeconds { get; set; }
        public float StuckZone { get; set; }

        // 추격 본능
        public float ChaseBehind { get; set; }
        public float ChaseScale { get; set; }

        // 턴
        public float TimeLimit { get; set; }
        public float PrepSeconds { get; set; }
        public float RunnerStartY { get; set; }
        public float BlockerStartY { get; set; }
        public float BlockerStartSpread { get; set; }
        public float EndWallMargin { get; set; }

        // 감시 장치 (집사의 손)
        public float ProgressStep { get; set; }
        public float WatchdogSeconds { get; set; }
        public float WatchdogShift { get; set; }
        public float WatchdogZone { get; set; }
        public float WatchdogCarrySeconds { get; set; }

        // 상자 더미
        public int BoxHitsToCollapse { get; set; }
        public float BoxHitGap { get; set; }

        // 조준 보정
        public float AimAssistDegrees { get; set; }
        public float AimAssistRange { get; set; }

        /// <summary>초를 틱 수로 바꾼다 (반올림, 최소 1).</summary>
        public static int Ticks(float seconds)
        {
            int ticks = (int)(seconds * TicksPerSecond + 0.5f);
            return ticks < 1 ? 1 : ticks;
        }
    }
}
