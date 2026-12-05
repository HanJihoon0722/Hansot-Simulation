// 기구나 장식 하나가 든 택배 상자. 상품 크기에 맞춰 커지고, 풀면 상자가 사라지며 그 자리에 기구가 나온다. 설명 패널에 상품 이름과 아이콘을 보인다
using Dosirak.Data;
using Dosirak.Interaction;
using Dosirak.Placement;
using UnityEngine;

namespace Dosirak.Shop
{
    [RequireComponent(typeof(BoxCollider))]
    public class DeliveryBox : MonoBehaviour, IInteractable, IInfoSource
    {
        // 크기에 맞춰 만들 골판지 상자 모양.
        [SerializeField] private BoxModel model;
        // 기구보다 상자를 키우는 여유(m).
        [SerializeField] private float padding = 0.04f;

        private ShopItemData item;

        public Vector3 Size { get; private set; }
        public string UseLabel => "상자 풀기";

        public void Describe(InfoSheet sheet)
        {
            if (item == null) return;
            sheet.Title = $"{item.DisplayName} 상자";
            sheet.AddRow(item.Icon, item.DisplayName, "x1");
        }

        // 상자를 푸는 일은 나온 기구를 바로 들어야 해서 PlayerInteractor가 Unpack으로 처리한다.
        public void Use() { }

        public void Init(ShopItemData shopItem)
        {
            item = shopItem;
            Size = item.FixturePrefab.LocalBox.size + Vector3.one * padding;
            var box = GetComponent<BoxCollider>();
            box.size = Size;
            box.center = Vector3.up * (Size.y * 0.5f);
            model.Build(Size);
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
