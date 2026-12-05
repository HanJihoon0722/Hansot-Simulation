// 산 물건을 잠깐 뒤 뒷마당 택배 존의 빈자리에 택배 상자로 내려놓는 컴포넌트. 내용물은 상자를 조준하면 오른쪽 패널에 보인다
using System.Collections.Generic;
using Dosirak.Cooking;
using Dosirak.Data;
using UnityEngine;

namespace Dosirak.Shop
{
    public class DeliveryZone : MonoBehaviour
    {
        // 주문하고 상자가 도착하기까지 걸리는 시간(초).
        [SerializeField] private float deliverySeconds = 5f;
        // 택배 존 크기(m). 이 오브젝트 위치가 가운데, 앞(+Z)이 세로 방향이다.
        [SerializeField] private Vector2 size = new Vector2(4f, 2f);
        // 빈자리를 찾는 간격(m)과 상자 사이 여유(m).
        [SerializeField] private float searchStep = 0.1f;
        [SerializeField] private float gap = 0.05f;
        [SerializeField] private DeliveryBox fixtureBoxPrefab;

        private struct Pending
        {
            public ShopItemData Item;
            public float ArriveTime;
        }

        private readonly List<Pending> pending = new List<Pending>();

        public void Order(ShopItemData item) =>
            pending.Add(new Pending { Item = item, ArriveTime = Time.time + deliverySeconds });

        // 도착할 때가 된 주문을 순서대로 내려놓는다. 자리가 없으면 다음 프레임에 다시 본다.
        private void Update()
        {
            while (pending.Count > 0 && pending[0].ArriveTime <= Time.time)
            {
                if (!Deliver(pending[0].Item)) break;
                pending.RemoveAt(0);
            }
        }

        private bool Deliver(ShopItemData item)
        {
            if (item.IsFixture)
            {
                var box = Instantiate(fixtureBoxPrefab);
                box.Init(item);
                return Settle(box.gameObject, box.Size);
            }
            var bagBox = Instantiate(item.BagBox);
            bagBox.Init(item.BagPrefab, item.BagKind, item.FillKind, item.PiecePrefab, item.BagsPerBox, item.DisplayName, item.Icon);
            return Settle(bagBox.gameObject, BoxSize(bagBox.transform));
        }

        // 빈자리를 찾아 상자를 놓는다. 자리가 없으면 상자를 없애고 false.
        private bool Settle(GameObject box, Vector3 boxSize)
        {
            box.SetActive(false);
            if (!TryFindSpot(boxSize, out var position))
            {
                Destroy(box);
                return false;
            }
            box.transform.SetPositionAndRotation(position, transform.rotation);
            box.SetActive(true);
            return true;
        }

        // 택배 존 안을 뒤쪽(-Z) 왼쪽부터 훑으며 상자(바닥 중앙 기준)가 다른 것과 겹치지 않는 자리를 찾는다.
        private bool TryFindSpot(Vector3 boxSize, out Vector3 position)
        {
            position = default;
            var half = boxSize * 0.5f + new Vector3(gap, 0f, gap);
            var rangeX = size.x * 0.5f - half.x;
            var rangeZ = size.y * 0.5f - half.z;
            if (rangeX < 0f || rangeZ < 0f) return false;
            var t = transform;
            // 바닥에 닿은 것이 겹침으로 잡히지 않게 조금 띄운다.
            var lift = Vector3.up * (half.y + 0.02f);
            for (var z = -rangeZ; z <= rangeZ + 0.001f; z += searchStep)
            for (var x = -rangeX; x <= rangeX + 0.001f; x += searchStep)
            {
                var spot = t.TransformPoint(new Vector3(x, 0f, z));
                if (Physics.CheckBox(spot + lift, half - Vector3.up * 0.02f, t.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                position = spot;
                return true;
            }
            return false;
        }

        // 루트 아래 충돌체를 모두 감싸는 크기. 봉지 상자는 루트 원점이 바닥 중앙이다.
        private static Vector3 BoxSize(Transform root)
        {
            var colliders = root.GetComponentsInChildren<BoxCollider>(true);
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var c in colliders)
            {
                if (c.GetComponentInParent<Item>(true) != null) continue;
                var center = root.InverseTransformPoint(c.transform.TransformPoint(c.center));
                bounds.Encapsulate(new Bounds(center, Vector3.Scale(c.size, c.transform.lossyScale)));
            }
            return bounds.size;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(size.x, 0.01f, size.y));
        }
    }
}
