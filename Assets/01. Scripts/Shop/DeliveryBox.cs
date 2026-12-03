// 기구나 장식 하나가 든 택배 상자. 상품 크기에 맞춰 커지고, 풀면 상자가 사라지며 그 자리에 기구가 나온다
using Dosirak.Data;
using Dosirak.Interaction;
using Dosirak.Placement;
using UnityEngine;

namespace Dosirak.Shop
{
    [RequireComponent(typeof(BoxCollider))]
    public class DeliveryBox : MonoBehaviour, IInteractable
    {
        // 크기를 맞출 상자 모양(루트 원점이 바닥 중앙인 1m 정육면체).
        [SerializeField] private Transform body;
        // 기구보다 상자를 키우는 여유(m).
        [SerializeField] private float padding = 0.04f;

        private ShopItemData item;

        public Vector3 Size { get; private set; }
        public string UseLabel => "상자 풀기";

        // 상자를 푸는 일은 나온 기구를 바로 들어야 해서 PlayerInteractor가 Unpack으로 처리한다.
        public void Use() { }

        public void Init(ShopItemData shopItem)
        {
            item = shopItem;
            Size = item.FixturePrefab.LocalBox.size + Vector3.one * padding;
            var box = GetComponent<BoxCollider>();
            box.size = Size;
            box.center = Vector3.up * (Size.y * 0.5f);
            body.localScale = Size;
            body.localPosition = Vector3.up * (Size.y * 0.5f);
        }

        // 상자를 없애고, 기구의 바닥 윤곽 가운데가 상자 바닥 가운데에 오도록 기구를 만든다.
        public Movable Unpack()
        {
            var t = transform;
            var local = item.FixturePrefab.LocalBox;
            var bottomCenter = new Vector3(local.center.x, local.min.y, local.center.z);
            var fixture = Instantiate(item.FixturePrefab, t.position - t.rotation * bottomCenter, t.rotation);
            fixture.name = item.DisplayName;
            GetComponent<BoxCollider>().enabled = false;
            Destroy(gameObject);
            return fixture;
        }
    }
}
