using System;
using System.IO;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 안내의 장부와 "guide" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.
    /// 이 빌드가 모르는 id 는 틀린 값이 아니다: 표에서 뺀 줄이거나 더 새 빌드의 줄이라 그대로 남긴다.
    /// </summary>
    public static class GuideSaveCodec
    {
        /// <summary>시작한 장부를 담는다. 시작하지 않았으면 담을 것이 없으므로 null.</summary>
        public static GuideSaveData Capture(GuideLedger ledger)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            if (!ledger.HasStarted)
            {
                return null;
            }

            var goalIds = new string[ledger.GoalCount];
            for (int i = 0; i < goalIds.Length; i++)
            {
                goalIds[i] = ledger.GetGoalId(i);
            }

            var lineIds = new string[ledger.LineCount];
            for (int i = 0; i < lineIds.Length; i++)
            {
                lineIds[i] = ledger.GetLineId(i);
            }

            return new GuideSaveData(ledger.IsOn, goalIds, lineIds);
        }

        /// <summary>새 장부에 읽는다. 섹션이 비었거나 목록이 없거나 id 가 비었거나 겹치면 InvalidDataException (이 주인은 그런 섹션을 쓰지 않는다).</summary>
        public static GuideLedger Restore(GuideSaveData data)
        {
            if (data == null)
            {
                throw new InvalidDataException("guide 섹션이 비어 있다");
            }

            if (data.GoalIds == null || data.LineIds == null)
            {
                throw new InvalidDataException("guide 섹션에 목록이 없다");
            }

            var ledger = new GuideLedger();
            ledger.Start();
            ledger.SetOn(data.IsOn);
            for (int i = 0; i < data.GoalIds.Length; i++)
            {
                if (string.IsNullOrEmpty(data.GoalIds[i]) || !ledger.MarkGoal(data.GoalIds[i]))
                {
                    throw new InvalidDataException("guide 섹션의 목표 id 가 비었거나 겹친다");
                }
            }

            for (int i = 0; i < data.LineIds.Length; i++)
            {
                if (string.IsNullOrEmpty(data.LineIds[i]) || !ledger.MarkLine(data.LineIds[i]))
                {
                    throw new InvalidDataException("guide 섹션의 한 줄 id 가 비었거나 겹친다");
                }
            }

            return ledger;
        }
    }
}
