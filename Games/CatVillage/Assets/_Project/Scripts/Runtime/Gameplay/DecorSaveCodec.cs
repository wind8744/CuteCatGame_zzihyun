using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 집의 배치와 "decor" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증과 고침을 전부 여기서 한다.
    /// 그 단계의 빈 배치(바닥과 비워 두는 칸이 든 것)는 받은 함수가 만들어 준다 (에셋을 모른다).
    /// </summary>
    public static class DecorSaveCodec
    {
        /// <summary>단계와, 조각을 놓은 순서 그대로 담는다.</summary>
        public static DecorSaveData Capture(int homeLevel, DecorLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            int count = layout.Count;
            var pieces = new List<DecorPieceSaveData>(count);
            for (int i = 0; i < count; i++)
            {
                DecorPiece piece = layout.GetPiece(i);
                pieces.Add(new DecorPieceSaveData(piece.ItemId, piece.Cell.x, piece.Cell.y));
            }

            return new DecorSaveData(homeLevel, pieces);
        }

        /// <summary>
        /// 저장된 것으로 새 배치를 만들어 돌려준다. 단계는 maxLevel 로 자르고, 구조가 틀린 조각(모르는 id, 바닥이 아닌 칸, 비워 두는 칸, 같은 칸의 둘째)은 건너뛴다.
        /// 그래도 비워 두는 칸이 문에서 닿지 않으면 나중에 놓은 길을 막는 조각부터 뺀다. 고친 수가 adjusted 다.
        /// 섹션이 비었거나 단계가 음수면 InvalidDataException 이고, 그때는 아무것도 만들지 않는다.
        /// </summary>
        public static DecorLayout Restore(
            DecorSaveData data, int maxLevel, Func<int, DecorLayout> createLayout, out int homeLevel, out int adjusted)
        {
            if (createLayout == null)
            {
                throw new ArgumentNullException(nameof(createLayout));
            }

            if (data == null)
            {
                throw new InvalidDataException("decor 섹션이 비어 있다");
            }

            if (data.HomeLevel < 0)
            {
                throw new InvalidDataException("decor 섹션의 단계가 음수다: " + Text(data.HomeLevel));
            }

            adjusted = 0;
            homeLevel = data.HomeLevel;
            if (homeLevel > maxLevel)
            {
                homeLevel = maxLevel;
                adjusted++;
            }

            DecorLayout layout = createLayout(homeLevel);

            // 목록이 없는 것은 빈 목록으로 본다. 빈 항목과 구조가 틀린 조각은 건너뛰고 센다.
            List<DecorPieceSaveData> pieces = data.Pieces;
            int count = pieces == null ? 0 : pieces.Count;
            for (int i = 0; i < count; i++)
            {
                DecorPieceSaveData saved = pieces[i];
                if (saved == null
                    || layout.Restore(saved.ItemId, new Vector2Int(saved.CellX, saved.CellY)) != DecorCheck.Ok)
                {
                    adjusted++;
                }
            }

            // 놓기의 규칙을 순서대로 다시 돌리지 않는다 (거둔 조각이 빠진 순서에서는 멀쩡한 저장도 걸린다).
            // 상태의 불변식만 본다: 비워 두는 칸이 문에서 닿는다. 가구에 둘러싸인 빈 칸은 고치지 않는다.
            while (!layout.AreKeepClearCellsReachable() && layout.RemoveLastBlocking())
            {
                adjusted++;
            }

            return layout;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
