// 새 물건을 만들고, 봉지처럼 채워야 하면 1봉지 개수만큼 낱개를 채우는 상태 없는 도우미
using Dosirak.Data;
using UnityEngine;

namespace Dosirak.Cooking
{
    public static class ItemFactory
    {
        public static Item Create(Item prefab, ItemData data, ItemData fillKind = null, Item piecePrefab = null)
        {
            var item = Object.Instantiate(prefab);
            item.Init(data);
            if (fillKind == null) return item;

            var container = item.GetComponent<PieceContainer>();
            for (var i = 0; i < fillKind.PerBag; i++)
            {
                var piece = Object.Instantiate(piecePrefab);
                piece.Init(fillKind);
                container.Receive(piece);
            }
            return item;
        }
    }
}
