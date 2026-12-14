using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 모든 지역의 밭 기록과 농사 규칙. 흙인지, 작물의 일수, 작물의 계절은 생성자가 받은 델리게이트로 묻는다 (에셋을 모른다).
    /// 밭에는 단계가 있다 (0 부터, 넓히면 오른다. 줄지 않는다). 흙은 칸마다 열리는 단계가 있고, 지금 단계까지 열린 칸만 흙이다.
    /// 기록은 열린 흙 칸 위에만 생기고, 한번 생기면 사라지지 않는다. 엔진의 오브젝트나 시간에 의존하지 않는다.
    /// </summary>
    public sealed class FarmField
    {
        /// <summary>흙의 단계를 묻는 델리게이트가 흙이 아닌 칸에 답하는 값. 음수는 모두 흙이 아닌 것으로 읽는다.</summary>
        public const int NotSoil = -1;

        // 끝까지 넓힌 지도의 흙은 48칸이다. 그 안에서는 목록이 다시 자라지 않는다.
        private const int InitialCapacity = 48;
        private const int NotFound = -1;

        // 넓히기가 없는 밭의 단계. 흙인가만 답하는 델리게이트로 만든 밭은 모든 흙이 이 단계에 열려 있다.
        private const int BaseLevel = 0;

        // 둘 가운데 하나만 있다. _isSoil 은 단계가 없는 밭(모든 흙이 처음부터 열림)의 것이다.
        private readonly Func<string, Vector2Int, bool> _isSoil;
        private readonly Func<string, Vector2Int, int> _soilLevel;
        private readonly int _maxLevel;
        private readonly Func<string, int> _daysToGrow;
        private readonly Func<string, Season, bool> _canGrowIn;
        private readonly List<FarmPlot> _plots = new List<FarmPlot>(InitialCapacity);

        private int _harvestedToday;
        private int _level = BaseLevel;

        /// <summary>
        /// isSoil: (지역 id, 칸) → 농사를 지을 수 있는 흙인가. daysToGrow: 작물 id → 일수 (모르는 작물이면 0 이하).
        /// 단계가 없는 밭이다: 모든 흙이 처음부터 열려 있고 넓힐 수 없다.
        /// </summary>
        public FarmField(Func<string, Vector2Int, bool> isSoil, Func<string, int> daysToGrow)
            : this(isSoil, daysToGrow, GrowsInEverySeason)
        {
        }

        /// <summary>
        /// canGrowIn: (작물 id, 계절) → 그 계절에 심을 수 있는가. 심기를 막는 것과 계절이 바뀔 때의 정리가 함께 쓴다.
        /// </summary>
        public FarmField(
            Func<string, Vector2Int, bool> isSoil, Func<string, int> daysToGrow, Func<string, Season, bool> canGrowIn)
        {
            if (isSoil == null)
            {
                throw new ArgumentNullException(nameof(isSoil));
            }

            if (daysToGrow == null)
            {
                throw new ArgumentNullException(nameof(daysToGrow));
            }

            if (canGrowIn == null)
            {
                throw new ArgumentNullException(nameof(canGrowIn));
            }

            _isSoil = isSoil;
            _maxLevel = BaseLevel;
            _daysToGrow = daysToGrow;
            _canGrowIn = canGrowIn;
        }

        /// <summary>
        /// 넓힐 수 있는 밭. soilLevel: (지역 id, 칸) → 그 칸이 흙으로 열리는 단계 (처음부터 흙이면 0, 어느 단계에도 흙이 아니면 NotSoil).
        /// maxLevel: 끝 단계 (0 이상). 밭은 0 단계에서 시작한다.
        /// </summary>
        public FarmField(
            Func<string, Vector2Int, int> soilLevel,
            int maxLevel,
            Func<string, int> daysToGrow,
            Func<string, Season, bool> canGrowIn)
        {
            if (soilLevel == null)
            {
                throw new ArgumentNullException(nameof(soilLevel));
            }

            if (maxLevel < BaseLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLevel));
            }

            if (daysToGrow == null)
            {
                throw new ArgumentNullException(nameof(daysToGrow));
            }

            if (canGrowIn == null)
            {
                throw new ArgumentNullException(nameof(canGrowIn));
            }

            _soilLevel = soilLevel;
            _maxLevel = maxLevel;
            _daysToGrow = daysToGrow;
            _canGrowIn = canGrowIn;
        }

        /// <summary>기록이 있는 칸의 수 (모든 지역).</summary>
        public int Count => _plots.Count;

        /// <summary>밭의 단계. 0 에서 시작하고 넓히면 오른다. 줄지 않는다.</summary>
        public int Level => _level;

        /// <summary>밭의 끝 단계. 단계가 없는 밭이면 0.</summary>
        public int MaxLevel => _maxLevel;

        /// <summary>오늘 수확한 아이템 수. 하루가 끝나면 0 이 된다.</summary>
        public int HarvestedToday => _harvestedToday;

        /// <summary>index 번째 기록. 만들어진 순서가 곧 저장 순서다.</summary>
        public FarmPlot GetPlot(int index)
        {
            if (index < 0 || index >= _plots.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _plots[index];
        }

        /// <summary>
        /// 그 지역의 그 칸이 지금 단계에서 농사를 지을 수 있는 흙이면 true. 아직 열리지 않은 칸은 흙이 아니다 (걷는 풀밭이다).
        /// 지역 id 가 비었으면 false. 할당이 없다.
        /// </summary>
        public bool IsSoil(string regionId, Vector2Int cell)
        {
            int required = GetSoilLevel(regionId, cell);
            return required >= BaseLevel && required <= _level;
        }

        /// <summary>
        /// 그 지역의 그 칸이 흙으로 열리는 단계 (지금 단계와 무관하다). 어느 단계에도 흙이 아니거나 끝 단계에도 열리지 않거나 지역 id 가 비었으면 NotSoil.
        /// 복원이 저장된 단계보다 높은 칸의 기록을 알아보는 데 쓴다. 할당이 없다.
        /// </summary>
        public int GetSoilLevel(string regionId, Vector2Int cell)
        {
            if (string.IsNullOrEmpty(regionId))
            {
                return NotSoil;
            }

            if (_soilLevel == null)
            {
                return _isSoil(regionId, cell) ? BaseLevel : NotSoil;
            }

            int required = _soilLevel(regionId, cell);
            return required >= BaseLevel && required <= _maxLevel ? required : NotSoil;
        }

        /// <summary>
        /// 밭을 한 단계 넓힌다. 그 단계에 열리는 칸이 흙이 된다 (기록은 생기지 않는다. 갈아야 생긴다). 이미 끝 단계면 아무것도 바꾸지 않고 false.
        /// </summary>
        public bool Expand()
        {
            if (_level >= _maxLevel)
            {
                return false;
            }

            _level++;
            return true;
        }

        /// <summary>그 작물이 다 자라는 데 걸리는 물 준 날의 수. 모르는 작물이나 빈 id 는 0.</summary>
        public int GetDaysToGrow(string cropId)
        {
            if (string.IsNullOrEmpty(cropId))
            {
                return 0;
            }

            return Math.Max(0, _daysToGrow(cropId));
        }

        /// <summary>모든 지역의 기록에서 그 (지역, 칸)의 기록을 찾는다. 할당이 없다.</summary>
        public bool TryGet(string regionId, Vector2Int cell, out FarmPlot plot)
        {
            int index = IndexOf(regionId, cell);
            if (index == NotFound)
            {
                plot = default;
                return false;
            }

            plot = _plots[index];
            return true;
        }

        /// <summary>작물이 있고 성장일이 그 작물의 일수에 닿았으면 true.</summary>
        public bool IsMature(FarmPlot plot)
        {
            if (!plot.HasCrop)
            {
                return false;
            }

            int days = GetDaysToGrow(plot.CropId);
            return days > 0 && plot.GrowthDays >= days;
        }

        /// <summary>
        /// 그 칸에 지금 든 것으로 할 수 있는 일. 아무것도 바꾸지 않고 할당이 없다.
        /// None 이 아닌 결과를 받은 직후에 그 일을 하면 반드시 성공한다 (조건이 같다).
        /// 빈손이나 밭 도구(괭이, 물뿌리개, 씨앗)를 들면 흙 상태로 정한다: 다 자람 → 수확, 맨흙 → 갈기, 갈린 빈 흙 → 씨앗을 들었을 때만 심기,
        /// 심었고 오늘 물을 주지 않은 칸 → 물. 다른 것을 들면 수확만 한다.
        /// </summary>
        public FarmAction GetAction(string regionId, Vector2Int cell, ItemKind heldKind, string heldCropId)
        {
            if (!IsSoil(regionId, cell))
            {
                return FarmAction.None;
            }

            int index = IndexOf(regionId, cell);
            bool hasPlot = index != NotFound;
            FarmPlot plot = hasPlot ? _plots[index] : default;

            // 다 자란 칸은 무엇을 들었든 수확이다.
            if (hasPlot && IsMature(plot))
            {
                return FarmAction.Harvest;
            }

            // 수확물, 낚싯대, 가구, 요리를 들고 누른 흙은 걷는 곳이다. 손에 든 것을 쓰는 다른 일(선물, 먹기)과 섞이지 않는다.
            if (!IsFarmHand(heldKind))
            {
                return FarmAction.None;
            }

            if (!hasPlot)
            {
                return FarmAction.Till;
            }

            if (!plot.HasCrop)
            {
                // 빈 흙에 물만 주는 일은 없다. 심은 뒤의 물과 결과가 같고(물 표시는 심어도 남는다) 끌기의 동작을 하나로 모은다.
                return heldKind == ItemKind.Seed && GetDaysToGrow(heldCropId) > 0 ? FarmAction.Plant : FarmAction.None;
            }

            return plot.IsWatered ? FarmAction.None : FarmAction.Water;
        }

        /// <summary>밭에서 흙 상태로 일을 정하는 손이면 true: 빈손, 괭이, 물뿌리개, 씨앗.</summary>
        public static bool IsFarmHand(ItemKind heldKind)
        {
            return heldKind == ItemKind.None
                   || heldKind == ItemKind.Hoe
                   || heldKind == ItemKind.WateringCan
                   || heldKind == ItemKind.Seed;
        }

        /// <summary>맨흙을 간다. 흙이 아니거나 이미 기록이 있으면 false.</summary>
        public bool Till(string regionId, Vector2Int cell)
        {
            if (!IsSoil(regionId, cell) || IndexOf(regionId, cell) != NotFound)
            {
                return false;
            }

            _plots.Add(new FarmPlot(regionId, cell, string.Empty, 0, false));
            return true;
        }

        /// <summary>갈린 빈 흙에 심는다. 물 표시는 그대로 둔다 (물 준 흙에 심으면 그날 밤 자란다).</summary>
        public bool Plant(string regionId, Vector2Int cell, string cropId)
        {
            int index = IndexOf(regionId, cell);
            if (index == NotFound)
            {
                return false;
            }

            FarmPlot plot = _plots[index];
            if (plot.HasCrop || GetDaysToGrow(cropId) <= 0)
            {
                return false;
            }

            _plots[index] = new FarmPlot(plot.RegionId, plot.Cell, cropId, 0, plot.IsWatered);
            return true;
        }

        /// <summary>오늘 물을 주지 않은 칸에 물을 준다. 빈 갈린 흙도 된다. 다 자란 칸에는 주지 않는다.</summary>
        public bool Water(string regionId, Vector2Int cell)
        {
            int index = IndexOf(regionId, cell);
            if (index == NotFound)
            {
                return false;
            }

            FarmPlot plot = _plots[index];
            if (plot.IsWatered || IsMature(plot))
            {
                return false;
            }

            _plots[index] = new FarmPlot(plot.RegionId, plot.Cell, plot.CropId, plot.GrowthDays, true);
            return true;
        }

        /// <summary>
        /// 다 자란 작물을 거둔다. 칸은 갈린 빈 흙으로 남고 물 표시는 그대로다.
        /// yieldCount 만큼 오늘의 수확 수가 는다. yieldCount 가 1 보다 작으면 칸의 상태와 무관하게 던진다.
        /// </summary>
        public bool Harvest(string regionId, Vector2Int cell, int yieldCount)
        {
            // 칸의 상태보다 먼저 본다. 잘못된 수확량은 부르는 쪽의 오류다.
            if (yieldCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(yieldCount));
            }

            int index = IndexOf(regionId, cell);
            if (index == NotFound)
            {
                return false;
            }

            FarmPlot plot = _plots[index];
            if (!IsMature(plot))
            {
                return false;
            }

            _plots[index] = new FarmPlot(plot.RegionId, plot.Cell, string.Empty, 0, plot.IsWatered);

            // 음수로 넘어가면 다음 복원이 그 저장을 거부한다. 상한에서 멈춘다.
            _harvestedToday = yieldCount > int.MaxValue - _harvestedToday ? int.MaxValue : _harvestedToday + yieldCount;
            return true;
        }

        /// <summary>
        /// 하루를 넘긴다. 물을 준 작물이 하루 자라고, 모든 물 표시와 오늘의 수확 수가 지워진다.
        /// 자란 작물의 수를 돌려준다. N일을 넘기려면 N번 부른다. 할당이 없다.
        /// </summary>
        public int EndDay()
        {
            int grown = 0;
            for (int i = 0; i < _plots.Count; i++)
            {
                FarmPlot plot = _plots[i];
                if (!plot.IsWatered)
                {
                    // 물을 주지 않은 칸은 자라지도 죽지도 않는다. 바꿀 것이 없다.
                    continue;
                }

                int growthDays = plot.GrowthDays;
                if (plot.HasCrop)
                {
                    int days = GetDaysToGrow(plot.CropId);
                    if (days > 0 && growthDays < days)
                    {
                        growthDays++;
                        grown++;
                    }
                }

                _plots[i] = new FarmPlot(plot.RegionId, plot.Cell, plot.CropId, growthDays, false);
            }

            _harvestedToday = 0;
            return grown;
        }

        /// <summary>그 작물을 그 계절에 심을 수 있으면 true. 모르는 작물(일수가 0 이하)이나 빈 id 는 false. 아무것도 바꾸지 않는다.</summary>
        public bool CanGrowIn(string cropId, Season season)
        {
            return GetDaysToGrow(cropId) > 0 && _canGrowIn(cropId, season);
        }

        /// <summary>
        /// 계절이 바뀐 날의 정리. 그 계절에 자랄 수 없는 작물 가운데 덜 자란 것을 지운다: 칸은 갈린 빈 흙으로 남고 물 표시는 그대로다.
        /// 다 자란 작물과 그 계절에도 자라는 작물은 건드리지 않는다. 지운 작물의 수를 돌려준다. 할당이 없다.
        /// </summary>
        public int ClearOutOfSeason(Season season)
        {
            int cleared = 0;
            for (int i = 0; i < _plots.Count; i++)
            {
                FarmPlot plot = _plots[i];
                if (!plot.HasCrop || IsMature(plot) || CanGrowIn(plot.CropId, season))
                {
                    continue;
                }

                _plots[i] = new FarmPlot(plot.RegionId, plot.Cell, string.Empty, 0, plot.IsWatered);
                cleared++;
            }

            return cleared;
        }

        /// <summary>
        /// 비. 물 주기의 규칙(Water)을 모든 칸에 적용한다: 오늘 물을 주지 않았고 다 자라지 않은 칸이 물 준 상태가 된다 (빈 갈린 흙 포함).
        /// 젖은 칸의 수를 돌려준다. 할당이 없다.
        /// </summary>
        public int WaterAll()
        {
            int watered = 0;
            for (int i = 0; i < _plots.Count; i++)
            {
                FarmPlot plot = _plots[i];
                if (plot.IsWatered || IsMature(plot))
                {
                    continue;
                }

                _plots[i] = new FarmPlot(plot.RegionId, plot.Cell, plot.CropId, plot.GrowthDays, true);
                watered++;
            }

            return watered;
        }

        /// <summary>
        /// 오늘 물을 주지 않았고 다 자라지 않은 칸의 수 (모든 지역, 빈 갈린 흙 포함). WaterAll 이 적실 칸의 수와 언제나 같다. 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public int CountDry()
        {
            int dry = 0;
            for (int i = 0; i < _plots.Count; i++)
            {
                FarmPlot plot = _plots[i];
                if (plot.IsWatered || IsMature(plot))
                {
                    continue;
                }

                dry++;
            }

            return dry;
        }

        /// <summary>
        /// 오늘 물을 주지 않았고 다 자라지 않은 작물이 심긴 칸의 수 (모든 지역). 빈 갈린 흙은 세지 않는다: 물을 줘도 자랄 것이 없다.
        /// 물 일꾼이 그날 일하는 까닭이다. 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public int CountDryCrops()
        {
            return CountDryCrops(false, default);
        }

        /// <summary>
        /// CountDryCrops() 와 같되 그 계절에 자랄 수 없는 작물은 세지 않는다. ClearOutOfSeason(season) 이 지울 칸이 빠지므로,
        /// 정리하기 전에 불러도 뒤에 불러도 값이 같다. 아무것도 바꾸지 않고 할당이 없다.
        /// </summary>
        public int CountDryCrops(Season season)
        {
            return CountDryCrops(true, season);
        }

        private int CountDryCrops(bool onlyGrowingIn, Season season)
        {
            int dry = 0;
            for (int i = 0; i < _plots.Count; i++)
            {
                FarmPlot plot = _plots[i];
                if (!plot.HasCrop || plot.IsWatered || IsMature(plot))
                {
                    continue;
                }

                // ClearOutOfSeason 의 거르는 조건과 같은 판정이다 (다 자란 것은 위에서 이미 빠졌다).
                if (onlyGrowingIn && !CanGrowIn(plot.CropId, season))
                {
                    continue;
                }

                dry++;
            }

            return dry;
        }

        /// <summary>
        /// 복원용. 단계를 그 값으로 올린다. 지금 단계보다 낮거나 끝 단계보다 높으면 ArgumentOutOfRangeException (단계는 줄지 않는다).
        /// </summary>
        public void SetLevel(int level)
        {
            if (level < _level || level > _maxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            _level = level;
        }

        /// <summary>
        /// 복원용. 받은 값 그대로 목록 끝에 더한다 (값 검증은 부르는 쪽이 한다).
        /// 지금 단계의 흙이 아니거나 같은 칸의 기록이 있으면 false.
        /// </summary>
        public bool Add(FarmPlot plot)
        {
            if (!IsSoil(plot.RegionId, plot.Cell) || IndexOf(plot.RegionId, plot.Cell) != NotFound)
            {
                return false;
            }

            _plots.Add(plot);
            return true;
        }

        /// <summary>복원용. 오늘의 수확 수를 정한다.</summary>
        public void SetHarvestedToday(int value)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _harvestedToday = value;
        }

        // 두 인자의 생성자가 쓰는 규칙: 아는 작물은 어느 계절에나 자란다.
        private static bool GrowsInEverySeason(string cropId, Season season)
        {
            return true;
        }

        // 선형 탐색이다. 문자열 비교는 서수이고 할당이 없다.
        private int IndexOf(string regionId, Vector2Int cell)
        {
            for (int i = 0; i < _plots.Count; i++)
            {
                FarmPlot plot = _plots[i];
                if (plot.Cell == cell && plot.RegionId == regionId)
                {
                    return i;
                }
            }

            return NotFound;
        }
    }
}
