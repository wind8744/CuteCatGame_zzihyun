using System;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>플레이어의 털 색과 "fur" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다. 후보는 델리게이트로 받는다 (에셋을 모른다).</summary>
    public static class PlayerFurSaveCodec
    {
        /// <summary>고른 털을 담는다.</summary>
        public static PlayerFurSaveData Capture(string furId)
        {
            if (string.IsNullOrEmpty(furId))
            {
                throw new ArgumentException("털의 id 가 비어 있다", nameof(furId));
            }

            return new PlayerFurSaveData(furId);
        }

        /// <summary>
        /// 복원할 털의 id. 후보에 없는 털(뒤에 뺀 털)이면 defaultFurId 를 돌려주고 adjusted 가 true 다.
        /// 섹션이 비었거나 id 가 없으면 InvalidDataException (이 주인은 그런 섹션을 쓰지 않는다).
        /// </summary>
        public static string Restore(PlayerFurSaveData data, Func<string, bool> isKnown, string defaultFurId, out bool adjusted)
        {
            if (isKnown == null)
            {
                throw new ArgumentNullException(nameof(isKnown));
            }

            if (string.IsNullOrEmpty(defaultFurId))
            {
                throw new ArgumentException("기본 털의 id 가 비어 있다", nameof(defaultFurId));
            }

            if (data == null)
            {
                throw new InvalidDataException("fur 섹션이 비어 있다");
            }

            // JsonUtility 는 타입이 어긋난 값을 빈 문자열이나 null 로 읽는다. 둘을 같게 본다.
            if (string.IsNullOrEmpty(data.FurId))
            {
                throw new InvalidDataException("fur 섹션에 털의 id 가 없다");
            }

            adjusted = !isKnown(data.FurId);
            return adjusted ? defaultFurId : data.FurId;
        }
    }
}
