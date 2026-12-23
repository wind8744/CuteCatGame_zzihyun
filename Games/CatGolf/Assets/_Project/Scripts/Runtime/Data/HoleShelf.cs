using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using CatGames.Core;

namespace CatGames.CatGolf.Data
{
    /// <summary>지금 하는 홀 하나만 들고 있다. 홀마다 Addressables 묶음이 하나이고 (빌더 HoleBuilder), 다른 홀을 꺼내면 앞의 것을 놓는다.</summary>
    public sealed class HoleShelf
    {
        private const string AddressPrefix = "Hole_";

        private AsyncOperationHandle<HoleAsset> _handle;
        private int _number;

        /// <summary>그 홀의 Addressables 주소.</summary>
        public static string AddressOf(int number)
        {
            return AddressPrefix + number.ToString("00");
        }

        /// <summary>그 홀을 그 자리에서 읽어 꺼낸다 (글 몇 줄이라 짧다). 읽지 못하면 null 이고 까닭을 로그에 남긴다.</summary>
        public HoleAsset Take(int number)
        {
            if (!_handle.IsValid() || _number != number)
            {
                Release();
                _number = number;
                _handle = Addressables.LoadAssetAsync<HoleAsset>(AddressOf(number));
            }

            HoleAsset hole = _handle.WaitForCompletion();
            if (hole != null) return hole;
            CatLog.Error("홀을 읽지 못했다: " + AddressOf(number));
            Release();
            return null;
        }

        /// <summary>들고 있던 홀을 놓는다.</summary>
        public void Release()
        {
            if (_handle.IsValid()) Addressables.Release(_handle);
            _handle = default;
        }
    }
}
