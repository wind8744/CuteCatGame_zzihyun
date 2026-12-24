using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CatGames.CatGolf.UI
{
    /// <summary>타이틀의 공 위의 누르는 자리. 톡 눌러도, 홀에서처럼 당겼다 놓아도 친 것이다. 공이 화면의 어디에 있든 따라간다.</summary>
    public sealed class BallTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        /// <summary>손가락이 닿았다.</summary>
        public event Action Held;

        /// <summary>손가락을 놓았다: 친다.</summary>
        public event Action Released;

        public void OnPointerDown(PointerEventData eventData)
        {
            Held?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Released?.Invoke();
        }
    }
}
