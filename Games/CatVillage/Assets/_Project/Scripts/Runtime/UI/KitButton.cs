using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatGames.CatVillage.UI
{
    /// <summary>
    /// UI 키트의 버튼 (M10b S5). 바탕은 Button 의 그림 바꾸기(켜짐·눌림·꺼짐)가 바꾸고, 이 컴포넌트는 라벨만 상태에 맞춘다:
    /// 꺼지면 라벨이 회색이 되고, 눌리면 몸이 입술만큼 내려가므로 라벨도 함께 내려간다. 상태가 바뀔 때만 돌고 할당이 없다.
    /// </summary>
    public sealed class KitButton : Button
    {
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Color _labelColor = Color.black;
        [SerializeField] private Color _disabledLabelColor = Color.gray;

        // 라벨의 세로 자리. 켜짐·꺼짐에서는 입술 위의 몸 가운데, 눌림에서는 내려간 몸의 가운데다.
        [SerializeField] private float _raisedY;
        [SerializeField] private float _pressedY;

        /// <summary>상태가 바뀔 때 Button 이 부른다 (interactable 을 바꿀 때도). 바탕은 Button 이, 라벨은 여기서 맞춘다.</summary>
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (_label == null)
            {
                return;
            }

            _label.color = state == SelectionState.Disabled ? _disabledLabelColor : _labelColor;
            RectTransform rect = _label.rectTransform;
            Vector2 position = rect.anchoredPosition;
            position.y = state == SelectionState.Pressed ? _pressedY : _raisedY;
            rect.anchoredPosition = position;
        }
    }
}
