// 설명 패널 맨 위에 보이는 조작 안내 하나 (누를 입력, 함께 보일 다른 입력, 문구, 길게 누르기)
using UnityEngine.InputSystem;

namespace Dosirak.Player
{
    public readonly struct ActionHint
    {
        public readonly InputAction Action;
        // 같은 일을 하는 다른 입력 (취소의 F와 오른쪽 클릭). 없으면 null.
        public readonly InputAction Alt;
        public readonly string Label;
        public readonly bool Hold;

        public ActionHint(InputAction action, string label, bool hold = false, InputAction alt = null)
        {
            Action = action;
            Label = label;
            Hold = hold;
            Alt = alt;
        }
    }
}
