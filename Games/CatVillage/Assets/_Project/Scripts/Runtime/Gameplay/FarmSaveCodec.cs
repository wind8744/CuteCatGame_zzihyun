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
    /// 던지는 것은 섹션 전체가 뜻이 없을 때뿐이다 (빈 섹션, 음수 단계). 기록 하나가 잘못됐으면 그 기록만 빼고 읽는다:
    /// 섹션을 통째로 버리면 재화를 치르고 넓힌 단계까지 0 으로 돌아가고 다음 저장이 그것을 덮어쓴다 (ADR 0002, decor 와 같은 규칙).
    /// </summary>
    public static class FarmSaveCodec
    {
        /// <summary>지금 쓰는 "farm" 섹션의 버전.</summary>
        public const int CurrentVersion = 2;

        // 밭의 단계를 적기 시작한 버전. 그보다 앞의 저장에는 넓힌 칸의 기록이 있을 수 없다.
        private const int FirstVersionWithLevel = 2;

        // 넓히지 않은 밭의 단계.
        private const int BaseLevel = 0;

        // 예전 지도의 흙을 옮겨 읽는 마지막 버전. 그 지도의 저장은 이 버전으로만 쓰였고, 읽을 때 옮겨져 다음 버전으로 다시 쓰인다.
        // 그 뒤의 버전에서 같은 칸의 기록은 예전 지도의 것이 아니므로 옮기지 않는다.
        private const int LastVersionWithPreviousSoil = 1;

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
        /// target 은 방금 만든 빈 밭이다 (0 단계). 건너뛰거나 고친 곳의 수를 돌려준다. 단계를 고친 것은 세지 않는다 (target.Level 과 data.Level 을 견주면 안다).
        /// 던지는 것은 빈 섹션과 음수 단계뿐이고, 그때는 target 을 건드리지 않은 것이다.
        /// 이 주인이 쓰지 않는 값이 든 기록 (빈 원소, 지역 id 없음, 음수 성장일, 0 도 1 도 아닌 물 표시, 작물 없는 성장일, 같은 칸의 둘째 기록) 은
        /// 그 기록만 빼고 센다. 음수인 수확 수는 0 으로 읽고 센다. 기록의 목록이 없으면 빈 목록이다.
        /// 지금 버전의 저장으로 읽는다.
        /// </summary>
        public static int Restore(FarmSaveData data, FarmField target)
        {
            return Restore(CurrentVersion, data, target, null);
        }

        /// <summary>
        /// 위와 같고, 저장된 섹션의 버전으로 흙을 가린다.
        /// 단계를 적는 버전(2 이상): 저장된 단계가 끝 단계를 넘으면 끝 단계로 자른다. 기록의 흙은 "어느 단계에든 열리는 흙"이고,
        /// 기록이 저장된 단계보다 높은 단계의 칸에 있으면 밭의 단계를 그 칸에 맞춰 올린다 (넓힌 밭의 작물을 버리지 않는다).
        /// 흙이 아닌 칸의 기록은 옮기지 않고 버린다 (moveSoil 을 부르지 않는다. 예전 지도의 저장은 버전 1 뿐이다).
        /// 버전 1: 단계는 0 이고 기록의 흙은 처음부터 열린 흙뿐이다. 넓히면 열리는 칸의 기록은 그때의 지도에서는 흙이 아니었으므로
        /// 흙이 아닌 칸의 기록처럼 moveSoil 에 묻거나 버린다 (예전 지도의 흙이던 칸이 지금 넓히면 열리는 칸과 겹쳐도 옮겨 읽는다).
        /// moveSoil 은 예전 지도의 흙 칸이 옮겨 간 칸을 답한다 (지도를 넓히기 전의 저장, M10b S4g). 옮긴 기록도 고친 기록으로 센다. null 이면 옮기지 않는다.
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

            // 예전 지도의 칸을 옮겨 읽는 것은 그 지도의 저장이 쓰인 버전에서만이다.
            RegionCellMove move = version <= LastVersionWithPreviousSoil ? moveSoil : null;

            // 목록이 없는 것은 빈 목록으로 본다 (단계는 위에서 이미 읽었다).
            List<FarmPlotSaveData> plots = data.Plots;
            int plotCount = plots == null ? 0 : plots.Count;
            int adjusted = 0;
            for (int i = 0; i < plotCount; i++)
            {
                FarmPlotSaveData saved = plots[i];

                // 이 주인이 쓰지 않는 값이 든 기록은 그 기록만 뺀다. 던지면 단계까지 잃는다.
                if (!IsWritable(saved))
                {
                    adjusted++;
                    continue;
                }

                var cell = new Vector2Int(saved.CellX, saved.CellY);

                // 지도가 바뀌어 흙이 아니게 된 칸이나 사라진 지역의 기록은 버린다. 다만 흙이 옮겨 간 칸이면 그 칸으로 읽는다.
                int required = SoilLevelWithin(target, saved.RegionId, cell, soilLimit);
                if (required == FarmField.NotSoil)
                {
                    adjusted++;
                    if (move == null || !move(saved.RegionId, cell, out Vector2Int moved))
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
                else if (target.TryGet(saved.RegionId, cell, out _))
                {
                    // 같은 칸의 둘째 기록이다. 먼저 적힌 것을 남기고 이것만 뺀다 (단계를 올리기 전에 거른다).
                    adjusted++;
                    continue;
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

                // 같은 칸은 위에서 걸렀으므로 언제나 들어간다.
                target.Add(new FarmPlot(saved.RegionId, cell, cropId, growthDays, saved.Watered == WateredValue));
            }

            int harvestedToday = data.HarvestedToday;
            if (harvestedToday < 0)
            {
                // 오늘의 수확 수는 정산의 한 줄일 뿐이다. 이것 때문에 밭과 단계를 버리지 않는다.
                harvestedToday = 0;
                adjusted++;
            }

            target.SetHarvestedToday(harvestedToday);
            return adjusted;
        }

        // 그 칸이 흙으로 열리는 단계. limit 보다 높은 단계에 열리는 칸은 흙이 아닌 것으로 답한다.
        private static int SoilLevelWithin(FarmField target, string regionId, Vector2Int cell, int limit)
        {
            int required = target.GetSoilLevel(regionId, cell);
            return required > limit ? FarmField.NotSoil : required;
        }

        // 섹션 전체가 뜻이 없는 경우만 던진다. 아무것도 바꾸지 않는다.
        private static void Validate(FarmSaveData data)
        {
            if (data == null)
            {
                throw new InvalidDataException("farm 섹션이 비어 있다");
            }

            // 끝 단계를 넘는 값은 수치를 줄이면 정상 저장에서도 생기므로 잘라 읽는다. 음수는 이 주인이 쓰지 않고, 무엇으로 고쳐 읽을지 알 수 없다.
            if (data.Level < BaseLevel)
            {
                throw new InvalidDataException("farm 섹션의 단계가 음수다: " + Text(data.Level));
            }
        }

        // 이 주인이 스스로 쓰는 모양의 기록이면 true. 아니면 그 기록만 뺀다.
        private static bool IsWritable(FarmPlotSaveData saved)
        {
            if (saved == null)
            {
                return false;
            }

            // 배열의 원소가 객체가 아니었으면 문자열 필드가 빈 문자열이 아니라 null 로 읽힌다. 둘을 같게 본다.
            if (string.IsNullOrEmpty(saved.RegionId))
            {
                return false;
            }

            if (saved.GrowthDays < 0)
            {
                return false;
            }

            if (saved.Watered != DryValue && saved.Watered != WateredValue)
            {
                return false;
            }

            // 작물 없이 성장일만 있다.
            return !string.IsNullOrEmpty(saved.CropId) || saved.GrowthDays == 0;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
