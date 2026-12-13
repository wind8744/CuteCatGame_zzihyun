using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 밭 모델과 "farm" 섹션의 DTO 를 오가는 순수 함수. 상태가 없고, 복원 검증을 전부 여기서 한다.
    /// 흙인지와 작물의 일수는 복원할 밭에게 묻는다 (에셋을 모른다).
    /// </summary>
    public static class FarmSaveCodec
    {
        private const int DryValue = 0;
        private const int WateredValue = 1;

        /// <summary>모든 기록을 만들어진 순서 그대로 담는다. 물 표시는 0 또는 1 이다.</summary>
        public static FarmSaveData Capture(FarmField field)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            int count = field.Count;
            var plots = new List<FarmPlotSaveData>(count);
            for (int i = 0; i < count; i++)
            {
                FarmPlot plot = field.GetPlot(i);
                int watered = plot.IsWatered ? WateredValue : DryValue;
                plots.Add(new FarmPlotSaveData(plot.RegionId, plot.Cell.x, plot.Cell.y, plot.CropId, plot.GrowthDays, watered));
            }

            return new FarmSaveData(plots, field.HarvestedToday);
        }

        /// <summary>
        /// target 은 방금 만든 빈 밭이다. 건너뛰거나 고친 기록의 수를 돌려준다.
        /// 값만 보고 알 수 있는 오류는 넣기 전에 전부 던진다. 같은 흙 칸의 기록이 둘인 것만은 넣는 도중에 드러나므로,
        /// 던졌을 때 target 에 앞 기록이 남아 있을 수 있다 (부르는 쪽은 돌아온 뒤에만 target 을 쓴다).
        /// </summary>
        public static int Restore(FarmSaveData data, FarmField target)
        {
            return Restore(data, target, null);
        }

        /// <summary>
        /// Restore 와 같고, 지금 흙이 아닌 칸의 기록은 버리기 전에 moveSoil 에 묻는다. 예전 지도의 흙 칸이면 옮겨 간 칸으로 읽는다
        /// (지도를 넓히기 전의 저장, M10b S4g). 옮긴 기록도 고친 기록으로 센다. moveSoil 이 null 이면 옮기지 않는다.
        /// </summary>
        public static int Restore(FarmSaveData data, FarmField target, RegionCellMove moveSoil)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            Validate(data);

            List<FarmPlotSaveData> plots = data.Plots;
            int adjusted = 0;
            for (int i = 0; i < plots.Count; i++)
            {
                FarmPlotSaveData saved = plots[i];
                var cell = new Vector2Int(saved.CellX, saved.CellY);

                // 지도가 바뀌어 흙이 아니게 된 칸이나 사라진 지역의 기록은 버린다. 다만 흙이 옮겨 간 칸이면 그 칸으로 읽는다.
                if (!target.IsSoil(saved.RegionId, cell))
                {
                    adjusted++;
                    if (moveSoil == null
                        || !moveSoil(saved.RegionId, cell, out Vector2Int moved)
                        || !target.IsSoil(saved.RegionId, moved)
                        || target.TryGet(saved.RegionId, moved, out _))
                    {
                        continue;
                    }

                    cell = moved;
                }

                string cropId = saved.CropId ?? string.Empty;
                int growthDays = saved.GrowthDays;
                if (cropId.Length > 0)
                {
                    int days = target.GetDaysToGrow(cropId);
                    if (days <= 0)
                    {
                        // 사라진 작물은 버리고 갈린 빈 흙으로 남긴다. 물 표시는 그대로다.
                        cropId = string.Empty;
                        growthDays = 0;
                        adjusted++;
                    }
                    else if (growthDays > days)
                    {
                        // 일수가 줄었다. 다 자란 것으로 본다.
                        growthDays = days;
                        adjusted++;
                    }
                }

                if (!target.Add(new FarmPlot(saved.RegionId, cell, cropId, growthDays, saved.Watered == WateredValue)))
                {
                    throw new InvalidDataException("farm 섹션에 같은 칸의 기록이 둘이다: 기록 " + Text(i) + ", 지역 " + saved.RegionId);
                }
            }

            target.SetHarvestedToday(data.HarvestedToday);
            return adjusted;
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 값을 찾는다. 아무것도 바꾸지 않는다.
        private static void Validate(FarmSaveData data)
        {
            if (data == null)
            {
                throw new InvalidDataException("farm 섹션이 비어 있다");
            }

            List<FarmPlotSaveData> plots = data.Plots;
            if (plots == null)
            {
                throw new InvalidDataException("farm 섹션에 기록 목록이 없다");
            }

            if (data.HarvestedToday < 0)
            {
                throw new InvalidDataException("farm 섹션의 수확 수가 음수다: " + Text(data.HarvestedToday));
            }

            for (int i = 0; i < plots.Count; i++)
            {
                FarmPlotSaveData saved = plots[i];
                if (saved == null)
                {
                    throw new InvalidDataException("farm 섹션의 기록이 비어 있다: 기록 " + Text(i));
                }

                // 배열의 원소가 객체가 아니었으면 문자열 필드가 빈 문자열이 아니라 null 로 읽힌다. 둘을 같게 본다.
                if (string.IsNullOrEmpty(saved.RegionId))
                {
                    throw new InvalidDataException("farm 섹션의 기록에 지역 id 가 없다: 기록 " + Text(i));
                }

                if (saved.GrowthDays < 0)
                {
                    throw new InvalidDataException("farm 섹션의 성장일이 음수다: 기록 " + Text(i) + ", 값 " + Text(saved.GrowthDays));
                }

                if (saved.Watered != DryValue && saved.Watered != WateredValue)
                {
                    throw new InvalidDataException("farm 섹션의 물 표시가 0 도 1 도 아니다: 기록 " + Text(i) + ", 값 " + Text(saved.Watered));
                }

                if (string.IsNullOrEmpty(saved.CropId) && saved.GrowthDays != 0)
                {
                    throw new InvalidDataException("farm 섹션에 작물 없이 성장일만 있다: 기록 " + Text(i) + ", 값 " + Text(saved.GrowthDays));
                }
            }
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
