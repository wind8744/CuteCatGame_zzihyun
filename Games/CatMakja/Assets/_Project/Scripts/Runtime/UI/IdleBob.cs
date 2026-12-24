using UnityEngine;
using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.UI
{
    /// <summary>화면에 앉은 고양이의 숨쉬기: 발밑을 축으로 천천히 늘었다 줄었다 한다.</summary>
    public sealed class IdleBob : MonoBehaviour
    {
        private const float FullTurn = Mathf.PI * 2f;

        [SerializeField] private float _size = 0.025f;
        [SerializeField] private float _perSecond = 0.6f;
        [SerializeField] private float _phase;

        private void Update()
        {
            float breath = Mathf.Sin((ScreenClock.Now * _perSecond + _phase) * FullTurn) * _size;
            transform.localScale = new Vector3(1f - breath * 0.5f, 1f + breath, 1f);
        }
    }
}
