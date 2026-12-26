using UnityEngine;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 한 프레임의 경기 모습. GameSession 이 프레임마다 EventBus 로 내고 HUD 와 카드가 그린다 (화면은 경기를 직접 참조하지 않는다).
    /// 값만 담은 구조체라 할당이 없다.
    /// </summary>
    public struct MatchFrame
    {
        /// <summary>화면의 어디에도 없는 자리 (그 번호의 고양이가 없다).</summary>
        public static Vector2 Nowhere => new Vector2(-1f, -1f);

        public MatchStage Stage { get; set; }

        /// <summary>연습인가. 시계와 기록과 진행 막대를 감춘다.</summary>
        public bool IsPractice { get; set; }

        /// <summary>지금 구간에 들어선 뒤의 시간 (초).</summary>
        public float StageTime { get; set; }

        /// <summary>눌러 넘길 수 있는 구간인가.</summary>
        public bool CanSkip { get; set; }

        /// <summary>0 = 전반, 1 = 후반.</summary>
        public int Half { get; set; }
        public bool PlayerRuns { get; set; }

        /// <summary>출발까지 남은 시간 (Prep 동안).</summary>
        public float PrepSecondsLeft { get; set; }

        /// <summary>시계에 적을 시간. 완주 기록에 도전하는 후반에는 그 기록에서 줄어든다.</summary>
        public float ClockSeconds { get; set; }

        /// <summary>이 턴이 끝날 때까지 남은 시간.</summary>
        public float SecondsLeft { get; set; }

        /// <summary>막판인가.</summary>
        public bool IsRush { get; set; }

        /// <summary>깃발 고양이가 간 거리 (0..1)와 지금 자리 (되밀리면 줄어든다).</summary>
        public float Progress { get; set; }
        public float RunnerPlace { get; set; }
        public float BlockerPlaceA { get; set; }
        public float BlockerPlaceB { get; set; }

        /// <summary>후반에, 전반 기록이 같은 시각에 있던 자리. 전반에는 없다.</summary>
        public bool HasGhost { get; set; }
        public float GhostPlace { get; set; }

        /// <summary>후반에 넘어야 할(지켜야 할) 거리 (0..1). 전반이 완주했으면 거리가 아니라 시계가 기록이라 없다.</summary>
        public bool HasRecordPlace { get; set; }
        public float RecordPlace { get; set; }

        /// <summary>후반이 끝난 까닭. 끝나기 전에는 None 이다.</summary>
        public RecordVerdict Verdict { get; set; }

        /// <summary>깃발 고양이가 선 자리: 화면 안의 곳 (왼쪽 아래가 0, 오른쪽 위가 1)과 내 고양이에서 본 쪽 (u).</summary>
        public Vector2 RunnerView { get; set; }
        public Vector2 RunnerAway { get; set; }

        /// <summary>막는 둘이 선 화면 안의 자리. 없으면 Nowhere 다.</summary>
        public Vector2 BlockerViewA { get; set; }
        public Vector2 BlockerViewB { get; set; }
        public TeamScore Ours { get; set; }
        public TeamScore Theirs { get; set; }

        /// <summary>내 고양이가 모은 힘 (0..1, 모으는 중이 아니면 0)과 모아 치기가 되는 문턱.</summary>
        public float Charge { get; set; }
        public float ChargeReadyAt { get; set; }

        /// <summary>밀치기의 쿨다운이 남은 몫 (0..1).</summary>
        public float Cooldown { get; set; }

        /// <summary>내 소품 (없는 경기면 None)과 이번 턴에 남은 횟수.</summary>
        public ItemKind Item { get; set; }
        public int ItemUses { get; set; }

        /// <summary>그 소품을 한 턴에 쓸 수 있는 횟수.</summary>
        public int ItemUsesFull { get; set; }

        /// <summary>지금 누르면 바로 나가는가 (준비와 카드 동안에는 거짓).</summary>
        public bool IsItemReady { get; set; }

        /// <summary>이 경기의 맵.</summary>
        public MapKind Map { get; set; }

        /// <summary>화면 밖에서 다가오는 장치가 있는가, 있으면 화면의 어디쯤인가 (왼쪽 아래가 0, 오른쪽 위가 1).</summary>
        public bool HasHazard { get; set; }
        public Vector2 HazardView { get; set; }

        /// <summary>대진 카드가 저절로 넘어가기까지 남은 시간의 몫 (0..1).</summary>
        public float CardLeft { get; set; }

        /// <summary>온라인: 지금 이모트를 보낼 수 있는 구간인가 (카드와 결과. 달리는 동안에는 아니다). 혼자 하는 경기에서는 늘 거짓이다.</summary>
        public bool CanEmote { get; set; }

        /// <summary>
        /// 온라인: 이번 턴에 내가 판에 없다 (같은 편의 다른 사람이 달린다). 조작은 감추고 응원 (이모트) 을 연다. 혼자 하는 경기에서는 늘 거짓이다.
        /// </summary>
        public bool IsResting { get; set; }

        /// <summary>온라인: 남을 기다리느라 경기가 서 있는가 (상대의 입력, 턴을 여는 방장). 혼자 하는 경기에서는 늘 거짓이다.</summary>
        public bool IsWaiting { get; set; }

        /// <summary>계속을 누른 뒤 남은 시간 (0 이면 세는 중이 아니다)과 전체 길이.</summary>
        public float ResumeSecondsLeft { get; set; }
        public float ResumeSeconds { get; set; }
    }
}
