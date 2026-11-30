// 완성된 메뉴와 수저, 물티슈를 담는 포장 봉투 컴포넌트
using System.Collections.Generic;
using System.Linq;
using Dosirak.Data;
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class BagContainer : MonoBehaviour, IItemReceiver
    {
        [Tooltip("완성 음식 말고 봉투에 넣을 수 있는 것 (수저, 물티슈 등).")]
        [SerializeField] private List<ItemData> extras = new List<ItemData>();

        private readonly List<Item> contents = new List<Item>();

        public IReadOnlyList<Item> Contents => contents;

        public bool AcceptsKind(ItemData kind) => extras.Contains(kind);

        public bool CanReceive(Item item)
        {
            if (item.IsPiece) return AcceptsKind(item.Data);
            var bowl = item.GetComponent<BowlContainer>();
            return bowl != null && bowl.IsComplete;
        }

        public void Receive(Item item)
        {
            item.PutInto(transform, Vector3.zero);
            item.HideAll();
            contents.Add(item);
        }

        public int CountOf(ItemData itemData) => contents.Count(i => i.Data == itemData);
    }
}
