using System;
using UnityEngine;

namespace CatGames.CatPool.Play
{
    /// <summary>사람이 친 샷 하나의 기록 (M1 S3). 손의 오차(허브 §6.5)를 진짜 손으로 다시 재는 데 쓴다. 각도는 위에서 시계 방향으로 잰 도다. 값이라서 칠 때 할당하지 않는다.</summary>
    [Serializable]
    public struct ShotNote
    {
        public const int NoSeat = -1;

        // JSON 의 이름이다. 바꾸면 앞의 기록을 못 읽는다.
        [SerializeField] private string rival;
        [SerializeField] private int shot;
        [SerializeField] private float aim;
        [SerializeField] private float power;
        [SerializeField] private float cueDistance;
        [SerializeField] private int ball;
        [SerializeField] private float ballWent;
        [SerializeField] private int pocket;
        [SerializeField] private float offBy;
        [SerializeField] private float seconds;
        [SerializeField] private int seat;

        public ShotNote(string rival, int shot, float aim, float power, float cueDistance, int ball, float ballWent, int pocket, float offBy, float seconds)
        {
            this.rival = rival;
            this.shot = shot;
            this.aim = aim;
            this.power = power;
            this.cueDistance = cueDistance;
            this.ball = ball;
            this.ballWent = ballWent;
            this.pocket = pocket;
            this.offBy = offBy;
            this.seconds = seconds;
            seat = NoSeat;
        }

        public string Rival => rival;
        public int Shot => shot;
        public float Aim => aim;
        public float Power => power;

        /// <summary>흰 공에서 첫 공에 닿을 때까지 간 거리.</summary>
        public float CueDistance => cueDistance;

        /// <summary>처음 맞은 공. 없으면 -1 이고 아래의 셋은 뜻이 없다.</summary>
        public int Ball => ball;
        public float BallWent => ballWent;

        /// <summary>맞은 공이 간 쪽에 가장 가까운 구멍. 노린 구멍으로 본다.</summary>
        public int Pocket => pocket;

        /// <summary>그 구멍 한가운데에서 벗어난 각도. 시계 방향이 양수다.</summary>
        public float OffBy => offBy;

        /// <summary>겨눌 차례가 된 뒤 칠 때까지.</summary>
        public float Seconds => seconds;

        /// <summary>그 차례의 끝에 고른 자리. 한 번 더 쳤거나 판이 끝났으면 NoSeat 다.</summary>
        public int Seat => seat;

        /// <summary>고른 자리를 적은 같은 기록.</summary>
        internal ShotNote SeatedAt(int pocket)
        {
            ShotNote note = this;
            note.seat = pocket;
            return note;
        }
    }
}
