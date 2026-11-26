using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>호감도 모델과 "residents" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.</summary>
    public static class ResidentSaveCodec
    {
        /// <summary>모든 주민을 0점인 주민까지 번호 순서로 담는다.</summary>
        public static ResidentsSaveData Capture(Friendship friendship)
        {
            if (friendship == null)
            {
                throw new ArgumentNullException(nameof(friendship));
            }

            int count = friendship.Count;
            var residents = new List<ResidentSaveData>(count);
            for (int i = 0; i < count; i++)
            {
                residents.Add(new ResidentSaveData(
                    friendship.GetId(i),
                    friendship.GetPoints(i),
                    friendship.GetLastTalkDay(i),
                    friendship.GetLastGiftDay(i)));
            }

            return new ResidentsSaveData(residents);
        }

        /// <summary>
        /// target 은 방금 만든 것이다 (이 빌드의 주민이 전부 0점으로 등록돼 있다). 검증을 통과한 값만 넣고, 건너뛰거나 고친 곳의 수를 돌려준다.
        /// 던졌다면 target 을 건드리지 않은 것이다.
        /// </summary>
        public static int Restore(ResidentsSaveData data, Friendship target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            Validate(data, target);

            List<ResidentSaveData> residents = data.Residents;
            int adjusted = 0;
            for (int i = 0; i < residents.Count; i++)
            {
                ResidentSaveData saved = residents[i];

                // 사라진 주민의 항목은 건너뛴다. 저장에 없는 주민은 0점으로 남는다.
                int index = target.IndexOf(saved.Id);
                if (index < 0)
                {
                    adjusted++;
                    continue;
                }

                // 상한이 줄면 정상 저장도 벗어난다. 던지지 않고 잘라 넣는다.
                int points = saved.Points;
                if (points > target.MaxPoints)
                {
                    points = target.MaxPoints;
                    adjusted++;
                }

                // 날짜의 위쪽은 보지 않는다. 오늘보다 큰 날도 그대로 둔다.
                target.Set(index, points, saved.LastTalkDay, saved.LastGiftDay);
            }

            return adjusted;
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 값을 찾는다. 아무것도 바꾸지 않는다.
        private static void Validate(ResidentsSaveData data, Friendship target)
        {
            if (data == null)
            {
                throw new InvalidDataException("residents 섹션이 비어 있다");
            }

            List<ResidentSaveData> residents = data.Residents;

            // 주민이 있는 빌드는 언제나 주민 전부를 쓴다. 목록의 타입이 어긋난 파일도 빈 목록으로 읽혀 여기서 걸린다.
            // 주민이 없는 빌드의 빈 목록은 그 빌드가 쓴 그대로이므로 받는다.
            if (residents == null || (residents.Count == 0 && target.Count > 0))
            {
                throw new InvalidDataException("residents 섹션에 주민이 없다");
            }

            for (int i = 0; i < residents.Count; i++)
            {
                ResidentSaveData saved = residents[i];
                if (saved == null)
                {
                    throw new InvalidDataException("residents 섹션의 " + Text(i) + "번째 항목이 비어 있다");
                }

                // 배열의 원소가 객체가 아니었으면 문자열 필드가 빈 문자열이 아니라 null 로 읽힌다. 둘을 같게 본다.
                string id = saved.Id;
                if (string.IsNullOrEmpty(id))
                {
                    throw new InvalidDataException("residents 섹션의 " + Text(i) + "번째 항목에 id 가 없다");
                }

                if (saved.Points < 0)
                {
                    throw new InvalidDataException("residents 섹션의 " + id + " 의 점수가 음수다: " + Text(saved.Points));
                }

                if (saved.LastTalkDay < 0)
                {
                    throw new InvalidDataException("residents 섹션의 " + id + " 의 대화 날이 음수다: " + Text(saved.LastTalkDay));
                }

                if (saved.LastGiftDay < 0)
                {
                    throw new InvalidDataException("residents 섹션의 " + id + " 의 선물 날이 음수다: " + Text(saved.LastGiftDay));
                }

                // 주민은 몇 마리뿐이라 앞의 항목을 다시 훑어도 된다.
                for (int j = 0; j < i; j++)
                {
                    if (string.Equals(residents[j].Id, id, StringComparison.Ordinal))
                    {
                        throw new InvalidDataException("residents 섹션에 같은 id 가 두 번 있다: " + id);
                    }
                }
            }
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
