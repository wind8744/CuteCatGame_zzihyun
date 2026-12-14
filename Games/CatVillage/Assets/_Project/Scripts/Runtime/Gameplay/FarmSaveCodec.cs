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
    /// 버전 2 부터 밭의 단계를 적는다. 버전 1 의 저장은 단계를 모르므로 처음부터 열린 흙만 흙으로 읽는다 (그 버전의 빌드가 읽던 그대로다).
    /// </summary>
    public static class FarmSaveCodec
    {
        /// <summary>지금 쓰는 "farm" 섹션의 버전.</summary>
        public const int CurrentVersion = 2;

        // 밭의 단계를 적기 시작한 버전. 그보다 앞의 저장에는 넓힌 칸의 기록이 있을 수 없다.
        private const int FirstVersionWithLevel = 2;

        // 넓히지 않은 밭의 단계.
        private const int BaseLevel = 0;

        private const int DryValue = 0;
        private const int WateredValue = 1;

        /// <summary>모든 기록을 만들어진 순서 그대로 담고 밭의 단계를 담는다. 물 표시는 0 또는 1 이다.</summary>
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

            return new FarmSaveData(plots, field.HarvestedToday, field.Level);
        }

        /// <summary>
        /// target 은 방금 만든 빈 밭이다 (0 단계). 건너뛰거나 고친 기록의 수를 돌려준다. 단계를 고친 것은 세지 않는다 (target.Level 과 data.Level 을 견주면 안다).
        /// 값만 보고 알 수 있는 오류는 넣기 전에 전부 던진다. 같은 흙 칸의 기록이 둘인 것만은 넣는 도중에 드러나므로,
        /// 던졌을 때 target 에 앞 기록이 남아 있을 수 있다 (부르는 쪽은 돌아온 뒤에만 target 을 쓴다).
        /// 지금 버전의 저장으로 읽는다.
        /// </summary>
        public static int Restore(FarmSaveData data, FarmField target)
        {
            return Restore(CurrentVersion, data, target, null);
        }

        /// <summary>
        /// Restore 와 같고, 지금 흙이 아닌 칸의 기록은 버리기 전에 moveSoil 에 묻는다. 예전 지도의 흙 칸이면 옮겨 간 칸으로 읽는다
        /// (지도를 넓히기 전의 저장, M10b S4g). 옮긴 기록도 고친 기록으로 센다. moveSoil 이 null 이면 옮기지 않는다.
        /// </summary>
        public static int Restore(FarmSaveData data, FarmField target, RegionCellMove moveSoil)
        {
            return Restore(CurrentVersion, data, target, moveSoil);
        }

        /// <summary>
        /// 위와 같고, 저장된 섹션의 버전으로 흙을 가린다.
        /// 단계를 적는 버전(2 이상): 저장된 단계가 끝 단계를 넘으면 끝 단계로 자른다. 기록의 흙은 "어느 단계에든 열리는 흙"이고,
        /// 기록이 저장된 단계보다 높은 단계의 칸에 있으면 밭의 단계를 그 칸에 맞춰 올린다 (넓힌 밭의 작물을 버리지 않는다).
        /// 버전 1: 단계는 0 이고 기록의 흙은 처음부터 열린 흙뿐이다. 넓히면 열리는 칸의 기록은 그때의 지도에서는 흙이 아니었으므로
        /// 흙이 아닌 칸의 기록처럼 moveSoil 에 묻거나 버린다 (예전 지도의 흙이던 칸이 지금 넓히면 열리는 칸과 겹쳐도 옮겨 읽는다).
        /// </summary>
        public static int Restore(int version, FarmSaveData data, FarmField target, RegionCellMove moveSoil)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            Validate(data);

            // 기록의 칸을 흙으로 받아 주는 가장 높은 단계. 단계를 모르는 저장은 처음부터 열린 흙만 받는다.
            bool hasLevel = version >= FirstVersionWithLevel;
            int soilLimit = hasLevel ? target.MaxLevel : BaseLevel;
            if (hasLevel)
            {
                target.SetLevel(Math.Min(data.Level, target.MaxLevel));
            }

            List<FarmPlotSaveData> plots = data.Plots;
            int adjusted = 0;
            for (int i = 0; i < plots.Count; i++)
            {
                FarmPlotSaveData saved = plots[i];
                var cell = new Vector2Int(saved.CellX, saved.CellY);

                // 지도가 바뀌어 흙이 아니게 된 칸이나 사라진 지역의 기록은 버린다. 다만 흙이 옮겨 간 칸이면 그 칸으로 읽는다.
                int required = SoilLevelWithin(target, saved.RegionId, cell, soilLimit);
                if (required == FarmField.NotSoil)
                {
                    adjusted++;
                    if (moveSoil == null || !moveSoil(saved.RegionId, cell, out Vector2Int moved))
                    {
                        continue;
                    }

                    required = SoilLevelWithin(target, saved.RegionId, moved, soilLimit);
                    if (required == FarmField.NotSoil || target.TryGet(saved.RegionId, moved, out _))
                    {
                        continue;
                    }

                    cell = moved;
                }

                // 저장된 단계보다 높은 단계의 칸이다. 기록을 버리지 않고 밭을 그 단계까지 넓힌 것으로 읽는다.
                if (required > target.Level)
                {
                    target.SetLevel(required);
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

        // 그 칸이 흙으로 열리는 단계. limit 보다 높은 단계에 열리는 칸은 흙이 아닌 것으로 답한다.
        private static int SoilLevelWithin(FarmField target, string regionId, Vector2Int cell, int limit)
        {
            int required = target.GetSoilLevel(regionId, cell);
            return required > limit ? FarmField.NotSoil : required;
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

            // 끝 단계를 넘는 값은 수치를 줄이면 정상 저장에서도 생기므로 잘라 읽는다. 음수는 이 주인이 쓰지 않는다.
            if (data.Level < BaseLevel)
            {
                throw new InvalidDataException("farm 섹션의 단계가 음수다: " + Text(data.Level));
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
