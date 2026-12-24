using System;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using CatGames.Core;

namespace CatGames.CatGolf.Data
{
    /// <summary>
    /// 입은 털 하나의 그림만 들고 있다. 털마다 Addressables 묶음이 하나이고 (빌더 PictureBuilder), 다른 털로 갈아입으면 앞의 것을 놓는다.
    /// 씬을 넘어 산다: 타이틀에서 홀로 갈 때 다시 읽지 않는다.
    /// </summary>
    public sealed class HeroWardrobe
    {
        private const string AddressPrefix = "Look_";

        private readonly Func<string, string> _addressOf;
        private AsyncOperationHandle<HeroLookAsset> _handle;
        private string _fur;

        public HeroWardrobe()
            : this(AddressOf)
        {
        }

        /// <summary>주소를 바꿔 끼운다 (못 읽는 털을 만드는 테스트).</summary>
        internal HeroWardrobe(Func<string, string> addressOf)
        {
            _addressOf = addressOf;
        }

        /// <summary>그 털의 Addressables 주소.</summary>
        public static string AddressOf(string fur)
        {
            return AddressPrefix + fur;
        }

        /// <summary>
        /// 그 털의 그림을 그 자리에서 꺼낸다. 비었거나 모르는 이름이면 기본 털이다. 부른 쪽은 앞서 받은 그림을 그 프레임에 모두 바꿔야 한다.
        /// 읽지 못하면 입고 있던 털을, 그것도 없으면 기본 털을 준다. 기본 털도 읽지 못하면 null 이다.
        /// </summary>
        public HeroLookAsset Take(string fur)
        {
            string known = HeroFurs.Known(fur);
            if (_handle.IsValid() && _fur == known) return _handle.Result;
            if (!TryWear(known) && !_handle.IsValid() && known != HeroFurs.Default) TryWear(HeroFurs.Default);
            return _handle.IsValid() ? _handle.Result : null;
        }

        // 새 털을 다 읽은 뒤에만 앞의 것을 놓는다
        private bool TryWear(string fur)
        {
            AsyncOperationHandle<HeroLookAsset> next = Addressables.LoadAssetAsync<HeroLookAsset>(_addressOf(fur));
            if (next.WaitForCompletion() == null)
            {
                CatLog.Error("고양이의 그림을 읽지 못했다: " + _addressOf(fur));
                if (next.IsValid()) Addressables.Release(next);
                return false;
            }

            if (_handle.IsValid()) Addressables.Release(_handle);
            _handle = next;
            _fur = fur;
            return true;
        }
    }
}
