using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using CatGames.Core;

namespace CatGames.CatGolf.Data
{
    /// <summary>
    /// 지금 하는 홀 하나를 들고 있고, 결과가 떠 있는 동안에는 다음 홀 하나를 미리 읽어 둔다. 홀마다 Addressables 묶음이 하나이고 (빌더 HoleBuilder), 다른 홀을 꺼내면 나머지는 놓는다.
    /// </summary>
    public sealed class HoleShelf
    {
        private const string AddressPrefix = "Hole_";

        private AsyncOperationHandle<HoleAsset> _handle;
        private AsyncOperationHandle<HoleAsset> _next;
        private int _number;
        private int _nextNumber;

        /// <summary>그 홀의 Addressables 주소.</summary>
        public static string AddressOf(int number)
        {
            return AddressPrefix + number.ToString("00");
        }

        /// <summary>그 홀을 미리 읽기 시작한다. 지금 홀은 그대로 들고 있다.</summary>
        public void Prepare(int number)
        {
            if (_next.IsValid() && _nextNumber == number) return;
            Free(ref _next);
            _nextNumber = number;
            _next = Addressables.LoadAssetAsync<HoleAsset>(AddressOf(number));
        }

        /// <summary>미리 읽던 그 홀을 다 읽었으면 보여 준다 (꺼내지 않는다). 아직이거나 읽지 못했으면 false 다.</summary>
        public bool TryPeekNext(int number, out HoleAsset hole)
        {
            hole = _next.IsValid() && _nextNumber == number && _next.IsDone ? _next.Result : null;
            return hole != null;
        }

        /// <summary>그 홀을 그 자리에서 읽어 꺼낸다 (글 몇 줄이라 짧다). 읽지 못하면 null 이고 까닭을 로그에 남긴다.</summary>
        public HoleAsset Take(int number)
        {
            if (!_handle.IsValid() || _number != number)
            {
                Prepare(number);
                Free(ref _handle);
                _number = number;
                _handle = _next;
                _next = default;
            }

            Free(ref _next);
            HoleAsset hole = _handle.WaitForCompletion();
            if (hole != null) return hole;
            CatLog.Error("홀을 읽지 못했다: " + AddressOf(number));
            Release();
            return null;
        }

        /// <summary>미리 읽던 홀을 놓는다.</summary>
        public void ForgetNext()
        {
            Free(ref _next);
        }

        /// <summary>들고 있던 홀을 모두 놓는다.</summary>
        public void Release()
        {
            Free(ref _handle);
            Free(ref _next);
        }

        // 읽는 중에 놓아도 된다: Addressables 가 다 읽은 뒤에 거둔다
        private static void Free(ref AsyncOperationHandle<HoleAsset> handle)
        {
            if (handle.IsValid()) Addressables.Release(handle);
            handle = default;
        }
    }
}
