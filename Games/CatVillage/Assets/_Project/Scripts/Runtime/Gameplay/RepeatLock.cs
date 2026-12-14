using System;
using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 동작 버튼을 누른 채 걷기의 반복 (M10d S3, M10c 밭 끌기의 규칙을 잇는다). 누른 순간 한 일의 종류로 잠그고, 누르는 동안 새로 지나간 칸 가운데
    /// 지금 그 종류의 일이 되는 칸만 한 번씩 받는다 (물로 시작하면 물만, 지나가는 주민에게 말을 걸지 않는다). 칸이 일을 마치면 상태가 바뀌어 같은 칸을 두 번 하지 않는다.
    /// 반복되는 종류는 밭일 넷(갈기·심기·물·수확), 줍기, 산출물 거두기다. 그 밖은 누름 한 번에 한 번이다.
    /// 갈고 심기: 씨앗을 든 채 맨흙에서 시작하면 칸마다 갈고, 그 칸을 taskSeconds 뒤에 심는다. 가는 칸은 시작할 때 든 씨앗 수까지다.
    /// 칸 사이에는 쉬지 않는다 (걷기를 멈추지 않고, 빠르게 걸어도 칸을 빠뜨리지 않는다). 쉼은 같은 칸의 다음 단계(심기)에만 있고, 그동안 고양이는 계속 걷는다.
    /// 떼면 새 칸을 더 받지 않는다. 두 칸 넘게 했거나 이미 한 칸을 심었으면(반복이 된 누름) 남은 심기는 끝까지 하고,
    /// 첫 칸만 한 짧은 누름이면 남은 심기를 버린다 (짧게 누르면 갈기만: M10c 의 탭과 같다). 일 실패·잠금·지역 전환은 Cancel 로 전부 버린다.
    /// 버퍼는 생성자에서 한 번 만들고 할당이 없다.
    /// </summary>
    public sealed class RepeatLock
    {
        private readonly Vector2Int[] _plantCells;
        private readonly float[] _plantTimes;
        private int _plantHead;
        private int _plantCount;
        private int _plantedCount;

        // 누를 때 섰던 칸을 아직 보지 않았다 (누른 채 첫 걸음을 떼면 한 번 본다).
        private bool _startPending;

        /// <summary>plantCapacity: 심기를 기다리는 칸의 상한 (걷기 속도 × taskSeconds 보다 넉넉히). 1 보다 작으면 던진다.</summary>
        public RepeatLock(int plantCapacity)
        {
            if (plantCapacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(plantCapacity));
            }

            _plantCells = new Vector2Int[plantCapacity];
            _plantTimes = new float[plantCapacity];
        }

        /// <summary>누르고 있어 새 칸을 받는 중이면 true.</summary>
        public bool IsHeld { get; private set; }

        /// <summary>새 칸을 받거나 남은 심기가 있으면 true.</summary>
        public bool IsBusy => IsHeld || _plantCount > 0;

        /// <summary>잠근 종류. 잠금이 없으면 None.</summary>
        public ActionKind Kind { get; private set; }

        /// <summary>갈고 심기면 true (씨앗을 든 채 맨흙에서 시작했다).</summary>
        public bool PlantsAfterTill { get; private set; }

        /// <summary>갈고 심기에서 더 갈 수 있는 칸의 수. 갈고 심기가 아니면 뜻이 없다.</summary>
        public int TillsLeft { get; private set; }

        /// <summary>이 누름이 일을 한 칸의 수 (첫 칸 포함, 심기는 세지 않는다).</summary>
        public int DoneCount { get; private set; }

        /// <summary>마지막으로 일을 한 칸 (심기 포함).</summary>
        public Vector2Int LastDoneCell { get; private set; }

        /// <summary>마지막으로 본 앞 칸. 새 앞 칸까지 지나간 칸을 이것에서부터 잇는다.</summary>
        public Vector2Int LastFront { get; private set; }

        /// <summary>마지막으로 본 발밑 칸.</summary>
        public Vector2Int LastOwn { get; private set; }

        /// <summary>누른 순간 고양이가 섰던 칸 (출발 칸).</summary>
        public Vector2Int StartCell { get; private set; }

        /// <summary>심기를 기다리는 칸의 수.</summary>
        public int PendingPlantCount => _plantCount;

        /// <summary>반복되는 종류면 true: 밭일 넷, 줍기, 산출물 거두기.</summary>
        public static bool IsRepeatable(ActionKind kind)
        {
            switch (kind)
            {
                case ActionKind.Till:
                case ActionKind.Plant:
                case ActionKind.Water:
                case ActionKind.Harvest:
                case ActionKind.Forage:
                case ActionKind.Collect:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 누른 순간의 일이 firstCell 에서 막 됐다. 그 종류로 잠근다. plantsAfterTill 이면 갈고 심기이고 seeds 는 시작할 때 든 씨앗 수다 (첫 칸 포함).
        /// 갈고 심기면 첫 칸의 심기를 now + taskSeconds 에 둔다. front·own 은 지금의 앞 칸과 발밑 칸이다.
        /// </summary>
        public void Begin(
            ActionKind kind, Vector2Int firstCell, Vector2Int front, Vector2Int own, bool plantsAfterTill, int seeds, float now, float taskSeconds)
        {
            Cancel();
            IsHeld = true;
            Kind = kind;
            PlantsAfterTill = plantsAfterTill && kind == ActionKind.Till;
            TillsLeft = PlantsAfterTill ? seeds : 0;
            LastFront = front;
            LastOwn = own;
            StartCell = own;
            _startPending = true;
            MarkDone(firstCell, now, taskSeconds);
        }

        /// <summary>
        /// 누른 채 출발 칸을 벗어났으면(own 이 출발 칸이 아니면) 한 번만 true 와 출발 칸을 준다. 지나간 칸은 지난 칸의 다음부터 이으므로
        /// 출발 칸은 이것으로 따로 본다 (누른 순간의 일이 앞 칸이었으면 출발 칸의 일이 빠진다). 떼거나 그치면 다시 주지 않는다.
        /// </summary>
        public bool TryTakeStart(Vector2Int own, out Vector2Int start)
        {
            start = StartCell;
            if (!IsHeld || !_startPending || own == StartCell)
            {
                return false;
            }

            _startPending = false;
            return true;
        }

        /// <summary>누르는 동안 그 종류의 일이 되는 칸을 받으면 true. 갈고 심기는 씨앗이 남은 동안만 간다.</summary>
        public bool Accepts(ActionKind kind)
        {
            return IsHeld && kind != ActionKind.None && kind == Kind && (!PlantsAfterTill || TillsLeft > 0);
        }

        /// <summary>받은 칸의 일이 됐다. 갈고 심기면 그 칸의 심기를 now + taskSeconds 에 둔다 (자리가 없으면 심기를 두지 않는다).</summary>
        public void MarkDone(Vector2Int cell, float now, float taskSeconds)
        {
            DoneCount++;
            LastDoneCell = cell;
            if (!PlantsAfterTill)
            {
                return;
            }

            TillsLeft--;
            if (_plantCount < _plantCells.Length)
            {
                int tail = (_plantHead + _plantCount) % _plantCells.Length;
                _plantCells[tail] = cell;
                _plantTimes[tail] = now + taskSeconds;
                _plantCount++;
            }
        }

        /// <summary>지금의 앞 칸과 발밑 칸을 기억한다 (다음 프레임에 여기서부터 잇는다).</summary>
        public void Advance(Vector2Int front, Vector2Int own)
        {
            LastFront = front;
            LastOwn = own;
        }

        /// <summary>때가 된 첫 심기를 꺼낸다. 없으면 false. 심기는 칸을 간 순서대로 온다.</summary>
        public bool TryTakeDuePlant(float now, out Vector2Int cell)
        {
            if (_plantCount == 0 || now < _plantTimes[_plantHead])
            {
                cell = default;
                return false;
            }

            cell = _plantCells[_plantHead];
            _plantHead = (_plantHead + 1) % _plantCells.Length;
            _plantCount--;
            return true;
        }

        /// <summary>꺼낸 심기가 됐다.</summary>
        public void MarkPlanted(Vector2Int cell)
        {
            _plantedCount++;
            LastDoneCell = cell;
        }

        /// <summary>
        /// 손을 뗐다. 새 칸을 더 받지 않는다. 반복이 된 누름(두 칸 넘게 했거나 이미 심었다)은 남은 심기를 끝까지 하고, 첫 칸만 한 짧은 누름은 버린다.
        /// </summary>
        public void Release()
        {
            if (!IsHeld)
            {
                return;
            }

            IsHeld = false;
            _startPending = false;
            if (DoneCount <= 1 && _plantedCount == 0)
            {
                ClearPlants();
            }
        }

        /// <summary>전부 버린다 (일 실패, 잠금, 지역 전환).</summary>
        public void Cancel()
        {
            IsHeld = false;
            _startPending = false;
            Kind = ActionKind.None;
            PlantsAfterTill = false;
            TillsLeft = 0;
            DoneCount = 0;
            _plantedCount = 0;
            ClearPlants();
        }

        /// <summary>from 에서 to 까지 지나가는 칸의 수 (체비쇼프 거리). 0 이면 같은 칸이다.</summary>
        public static int StepCount(Vector2Int from, Vector2Int to)
        {
            return Math.Max(Math.Abs(to.x - from.x), Math.Abs(to.y - from.y));
        }

        /// <summary>from 에서 to 로 가는 곧은 줄의 step 번째 칸 (1 이 from 다음, StepCount 가 to). 걸음 사이에 칸이 비지 않는다.</summary>
        public static Vector2Int StepAlong(Vector2Int from, Vector2Int to, int step)
        {
            int steps = StepCount(from, to);
            if (steps == 0)
            {
                return from;
            }

            float t = (float)step / steps;
            return new Vector2Int(
                from.x + Mathf.RoundToInt((to.x - from.x) * t),
                from.y + Mathf.RoundToInt((to.y - from.y) * t));
        }

        private void ClearPlants()
        {
            _plantHead = 0;
            _plantCount = 0;
        }
    }
}
