// 왼쪽 클릭으로 넣고 오른쪽 클릭으로 다시 꺼내는 기계 투입구(치킨 슬라이서, 워머 칸)의 인터페이스
using Dosirak.Cooking;
using UnityEngine;

namespace Dosirak.Interaction
{
    public interface IMachineInput : IItemReceiver
    {
        // 넣기 전에 반투명 미리보기를 띄울 자리. 띄우지 않으면 false.
        bool TryGetPreviewPose(Item item, out Pose pose);

        // 오른쪽 클릭으로 다시 꺼낼 것이 있는지. 넣은 것을 직접 집는 기계(워머 칸의 밧드)는 false.
        bool CanUnload { get; }

        Item Unload();
    }
}
