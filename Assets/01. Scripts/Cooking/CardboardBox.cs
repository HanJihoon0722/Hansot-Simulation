// 날개를 열고 닫는 종이 박스. 열려 있으면 안의 봉지를 통째로 꺼내거나 다시 넣을 수 있다
using Dosirak.Data;
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class CardboardBox : MonoBehaviour, IInteractable, IItemReceiver
    {
        [SerializeField] private Transform leftFlap;
        [SerializeField] private Transform rightFlap;
        [SerializeField] private float openAngle = 120f;
        [Header("내용물")]
        [SerializeField] private Item bagPrefab;
        [SerializeField] private ItemData bagKind;
        [SerializeField] private ItemData fillKind;
        [SerializeField] private Item piecePrefab;
        [SerializeField] private int startCount = 4;
        [Header("배치. 한 층에 perLayer개씩 layers층")]
        [SerializeField] private int perLayer = 2;
        [SerializeField] private int layers = 2;
        [SerializeField] private float floorHeight = 0.02f;
        [SerializeField] private float layerHeight = 0.08f;
        [SerializeField] private float rowSpacing = 0.23f;

        private Item[] slots;

        public bool IsOpen { get; private set; }
        public string UseLabel => IsOpen ? "상자 닫기" : "상자 열기";

        // 택배로 온 상자의 내용물을 정한다. Start보다 먼저 부른다.
        public void Init(Item bag, ItemData bagData, ItemData fill, Item piece, int count)
        {
            bagPrefab = bag;
            bagKind = bagData;
            fillKind = fill;
            piecePrefab = piece;
            startCount = count;
        }

        // Item.Awake가 끝난 뒤에 채워야 해서 Start에서 처리한다.
        private void Start()
        {
            slots = new Item[perLayer * layers];
            for (var i = 0; i < Mathf.Min(startCount, slots.Length); i++)
                Place(i, ItemFactory.Create(bagPrefab, bagKind, fillKind, piecePrefab));
        }

        private void Update()
        {
            for (var i = 0; i < slots.Length; i++)
                if (slots[i] != null && slots[i].transform.parent != transform) slots[i] = null;
        }

        public void Use()
        {
            IsOpen = !IsOpen;
            var angle = IsOpen ? openAngle : 0f;
            leftFlap.localRotation = Quaternion.Euler(0f, 0f, angle);
            rightFlap.localRotation = Quaternion.Euler(0f, 0f, -angle);
            // 닫혀 있으면 안의 봉지가 시선에 맞지 않게 한다.
            foreach (var bag in slots)
                if (bag != null) bag.SetHittable(IsOpen);
        }

        public bool CanReceive(Item item) => IsOpen && item.Data == bagKind && FreeSlot() >= 0;

        // 아래층부터 채운다.
        public void Receive(Item item) => Place(FreeSlot(), item);

        private int FreeSlot() => System.Array.IndexOf(slots, null);

        private void Place(int index, Item bag)
        {
            slots[index] = bag;
            var layer = index / perLayer;
            var row = index % perLayer;
            var z = (row - (perLayer - 1) / 2f) * rowSpacing;
            bag.PutInto(transform, new Vector3(0f, floorHeight + layer * layerHeight, z), IsOpen);
        }
    }
}
