using UnityEngine;

namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 고양이가 목장의 동물에 손을 댔다 (M10e S3). 동작 버튼으로 동물을 누른 한 번에 한 번 온다 (돌봄과 만짐이 한 사건이다).
    /// 이미 돌본 동물을 또 눌러도 온다 (둘 다 false). 일꾼의 돌봄은 오지 않는다.
    /// </summary>
    public readonly struct AnimalTouched
    {
        public AnimalTouched(string animalId, Vector3 position, bool isTendedNow, bool isFirstTouch)
        {
            AnimalId = animalId;
            Position = position;
            IsTendedNow = isTendedNow;
            IsFirstTouch = isFirstTouch;
        }

        /// <summary>그 동물의 종 id (AnimalDefinition.Id).</summary>
        public string AnimalId { get; }

        /// <summary>그 동물이 선 칸의 가운데 (월드).</summary>
        public Vector3 Position { get; }

        /// <summary>이 손길로 오늘의 돌봄이 적혔으면 true (하트가 켜진다).</summary>
        public bool IsTendedNow { get; }

        /// <summary>고양이의 오늘 첫 손길이면 true (동물이 기뻐한다). 일꾼이 먼저 돌봤어도 그렇다.</summary>
        public bool IsFirstTouch { get; }
    }
}
