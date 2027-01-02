#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Profiling;
using CatGames.CatPool.Play;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>게임의 스크립트가 도는 동안(Update 의 처음부터 LateUpdate 의 끝까지) 난 관리 메모리 할당을 센다. 테스트의 코루틴과 가상 입력은 그 밖에서 돈다.</summary>
    [DefaultExecutionOrder(-32000)]
    internal sealed class FrameAllocations : MonoBehaviour
    {
        private Recorder _recorder;
        private PlayMomentKind _lastMoment;
        private int _momentFrame;
        private int _saveFrame = -1;
        private string _worst = string.Empty;

        /// <summary>마지막에 일어난 일. 할당이 났을 때 어디였는지 적는다.</summary>
        public PlayMomentKind LastMoment
        {
            get => _lastMoment;
            set
            {
                _lastMoment = value;
                _momentFrame = Frames;

                if (value == PlayMomentKind.Struck || value == PlayMomentKind.Seated) MarkSave();
            }
        }

        public bool IsOn { get; set; }
        public int Frames { get; private set; }
        public int Count { get; private set; }

        /// <summary>처음 할당이 난 프레임. 없으면 0 이다.</summary>
        public int FirstFrame { get; private set; }

        /// <summary>치거나 앉아서 저장한 프레임의 할당.</summary>
        public int SaveCount { get; private set; }

        /// <summary>그렇게 저장한 횟수.</summary>
        public int Saves { get; private set; }
        public string Report => Frames + " 프레임, 할당 " + Count + "번, 저장하는 프레임에 " + SaveCount + "번. " + _worst;

        /// <summary>이 프레임에 판을 저장했다: 치는 순간과 앉는 순간이다 (허브 §17). 그 프레임은 따로 센다: 구르는 동안과 겨누는 동안이 0 이어야 한다.</summary>
        public void MarkSave() => _saveFrame = Frames;

        private void Awake()
        {
            _recorder = Recorder.Get("GC.Alloc");
            _recorder.enabled = false;

            // 필터는 재는 내내 이 스레드에 걸어 둔다. 프레임마다 풀었다 걸면 그 틈에 상대가 생각하는 스레드의 할당이 하나씩 샌다.
            _recorder.FilterToCurrentThread();
            gameObject.AddComponent<FrameAllocationsEnd>().Owner = this;
            gameObject.AddComponent<FrameAllocationsLate>().Owner = this;
        }

        // Recorder 는 이름마다 하나를 함께 쓴다. 다른 시험을 위해 처음대로 돌려 둔다.
        private void OnDestroy()
        {
            _recorder.enabled = false;
            _recorder.CollectFromAllThreads();
        }

        private void Update()
        {
            Begin();
        }

        public void Begin()
        {
            if (IsOn) _recorder.enabled = true;
        }

        public void End(string where)
        {
            if (!_recorder.enabled) return;
            _recorder.enabled = false;
            int count = _recorder.sampleBlockCount;
            bool isSaving = _saveFrame == Frames;
            if (where == "LateUpdate")
            {
                Frames++;
                if (isSaving) Saves++;
            }

            if (count == 0) return;
            if (isSaving)
            {
                SaveCount += count;
                return;
            }

            if (Count == 0) FirstFrame = Frames;
            Count += count;
            if (_worst.Length < 200) _worst += "프레임 " + Frames + ": " + count + " (" + LastMoment + " 뒤 " + (Frames - _momentFrame) + "번째, " + where + "). ";
        }
    }

    /// <summary>LateUpdate 의 맨 처음. 테스트의 코루틴이 Update 와 LateUpdate 사이에 돌아 그 사이는 재지 않는다.</summary>
    [DefaultExecutionOrder(-32000)]
    internal sealed class FrameAllocationsLate : MonoBehaviour
    {
        public FrameAllocations Owner { get; set; }

        private void LateUpdate()
        {
            Owner.Begin();
        }
    }

    /// <summary>Update 와 LateUpdate 의 맨 끝.</summary>
    [DefaultExecutionOrder(32000)]
    internal sealed class FrameAllocationsEnd : MonoBehaviour
    {
        public FrameAllocations Owner { get; set; }

        private void Update()
        {
            Owner.End("Update");
        }

        private void LateUpdate()
        {
            Owner.End("LateUpdate");
        }
    }
}
#endif
