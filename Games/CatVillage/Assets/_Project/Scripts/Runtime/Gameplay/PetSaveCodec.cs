using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>애완동물의 장부와 "pets" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.</summary>
    public static class PetSaveCodec
    {
        /// <summary>장부를 DTO 로 옮긴다. 진행이 1 이상이거나 친구인 종만, 장부의 순서로 적는다. 함께 다니는 것이 없으면 빈 글자다.</summary>
        public static PetsSaveData Capture(PetRoster roster)
        {
            if (roster == null)
            {
                throw new ArgumentNullException(nameof(roster));
            }

            int count = roster.Count;
            var pets = new List<PetSaveData>(count);
            for (int i = 0; i < count; i++)
            {
                // 손대지 않은 종은 적지 않는다.
                if (roster.GetTameCount(i) < 1 && !roster.IsFriend(i))
                {
                    continue;
                }

                pets.Add(new PetSaveData(
                    roster.GetId(i),
                    roster.GetTameCount(i),
                    roster.GetFriendDay(i),
                    roster.GetBond(i),
                    roster.GetLastFedDay(i)));
            }

            int companion = roster.CompanionIndex;
            return new PetsSaveData(companion == PetRoster.NoPet ? string.Empty : roster.GetId(companion), pets);
        }

        /// <summary>
        /// target 은 방금 만든 것이다 (이 빌드의 종이 전부 등록돼 있고 비어 있다). 검증을 통과한 값만 넣고, 건너뛰거나 고친 곳의 수를 돌려준다.
        /// 던졌다면 target 을 건드리지 않은 것이다.
        /// </summary>
        public static int Restore(PetsSaveData data, PetRoster target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            Validate(data);

            List<PetSaveData> pets = data.Pets;
            int adjusted = 0;
            for (int i = 0; i < pets.Count; i++)
            {
                PetSaveData saved = pets[i];

                // 빠진 종의 항목은 건너뛴다. 저장에 없는 종은 손대지 않은 채로 남는다.
                int index = target.IndexOf(saved.PetId);
                if (index == PetRoster.NoPet)
                {
                    adjusted++;
                    continue;
                }

                bool isFriend = saved.FriendDay > PetRoster.NoDay;

                // 필요한 수가 줄면 정상 저장도 벗어난다. 던지지 않고 잘라 넣는다.
                int tameCount = saved.TameCount;
                if (tameCount > target.TameFeeds)
                {
                    tameCount = target.TameFeeds;
                    adjusted++;
                }
                else if (isFriend && tameCount < target.TameFeeds)
                {
                    // 필요한 수가 늘었다. 친구는 야생으로 돌아가지 않는다.
                    tameCount = target.TameFeeds;
                    adjusted++;
                }

                int bond = saved.Bond;
                if (!isFriend)
                {
                    // 야생의 것에는 친밀도가 없다.
                    if (bond > 0)
                    {
                        bond = 0;
                        adjusted++;
                    }
                }
                else if (bond > target.MaxBond)
                {
                    bond = target.MaxBond;
                    adjusted++;
                }

                // 날짜의 위쪽은 보지 않는다. 오늘보다 큰 날도 그대로 둔다.
                target.Set(index, tameCount, saved.FriendDay, bond, saved.LastFedDay);
            }

            // 함께 다니는 것은 고친 뒤의 장부에서 친구여야 한다. 빈 글자는 아무도 없다는 뜻이라 세지 않는다.
            string companionId = data.CompanionId;
            if (!string.IsNullOrEmpty(companionId))
            {
                if (!target.SetCompanion(target.IndexOf(companionId)) || target.CompanionIndex == PetRoster.NoPet)
                {
                    adjusted++;
                }
            }

            return adjusted;
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 값을 찾는다. 아무것도 바꾸지 않는다.
        private static void Validate(PetsSaveData data)
        {
            if (data == null)
            {
                throw new InvalidDataException("pets 섹션이 비어 있다");
            }

            List<PetSaveData> pets = data.Pets;
            if (pets == null)
            {
                throw new InvalidDataException("pets 섹션에 목록이 없다");
            }

            for (int i = 0; i < pets.Count; i++)
            {
                PetSaveData saved = pets[i];
                if (saved == null)
                {
                    throw new InvalidDataException("pets 섹션의 " + Text(i) + "번째 항목이 비어 있다");
                }

                // 배열의 원소가 객체가 아니었으면 문자열 필드가 빈 문자열이 아니라 null 로 읽힌다. 둘을 같게 본다.
                string id = saved.PetId;
                if (string.IsNullOrEmpty(id))
                {
                    throw new InvalidDataException("pets 섹션의 " + Text(i) + "번째 항목에 id 가 없다");
                }

                if (saved.TameCount < 0)
                {
                    throw new InvalidDataException("pets 섹션의 " + id + " 의 진행이 음수다: " + Text(saved.TameCount));
                }

                if (saved.FriendDay < 0)
                {
                    throw new InvalidDataException("pets 섹션의 " + id + " 의 친해진 날이 음수다: " + Text(saved.FriendDay));
                }

                if (saved.Bond < 0)
                {
                    throw new InvalidDataException("pets 섹션의 " + id + " 의 친밀도가 음수다: " + Text(saved.Bond));
                }

                if (saved.LastFedDay < 0)
                {
                    throw new InvalidDataException("pets 섹션의 " + id + " 의 먹인 날이 음수다: " + Text(saved.LastFedDay));
                }

                // 종은 몇 가지뿐이라 앞의 항목을 다시 훑어도 된다.
                for (int j = 0; j < i; j++)
                {
                    if (string.Equals(pets[j].PetId, id, StringComparison.Ordinal))
                    {
                        throw new InvalidDataException("pets 섹션에 같은 id 가 두 번 있다: " + id);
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
