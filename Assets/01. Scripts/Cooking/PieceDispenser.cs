// 지단 통, 보울 더미, 봉투 더미, 밥솥처럼 왼쪽 클릭으로 1개씩 내주는 컴포넌트
using Dosirak.Data;
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class PieceDispenser : MonoBehaviour, IPieceSource
    {
        [SerializeField] private Item itemPrefab;
        [SerializeField] private ItemData itemData;
        [Tooltip("이 도구(주걱 등)를 들고 있어야만 꺼낼 수 있다. 비우면 맨손이나 다른 물건을 들고도 꺼낸다.")]
        [SerializeField] private ItemData requiredTool;

        public ItemData NextKind => itemData;

        public bool CanTake(Item tool) => requiredTool == null || (tool != null && tool.Data == requiredTool);

        public Item TakeOne(Item tool) => ItemFactory.Create(itemPrefab, itemData);

        // 아무것도 담기지 않은 같은 종류만 되돌릴 수 있다 (빈 보울, 빈 봉투, 뚜껑 등).
        public bool CanReturn(Item item) =>
            requiredTool == null && item.Data == itemData && item.GetComponentsInChildren<Item>().Length == 1;

        public void Return(Item item) => Destroy(item.gameObject);
    }
}
