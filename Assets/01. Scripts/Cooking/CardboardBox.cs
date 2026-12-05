// 날개를 열고 닫는 종이 박스. 열려 있으면 안의 봉지를 통째로 꺼내거나 다시 넣을 수 있다. 설명 패널에 내용물 봉지와 개수를 보인다
using Dosirak.Data;
using Dosirak.Interaction;
using Dosirak.Shop;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class CardboardBox : MonoBehaviour, IInteractable, IItemReceiver, IInfoSource
    {
        [SerializeField] private Transform leftFlap;
        [SerializeField] private Transform rightFlap;
        [SerializeField] private float openAngle = 120f;
        [Tooltip("날개가 다 열리거나 닫히는 데 걸리는 시간(초). 천천히 출발해 빨라진다(Ease In).")]
        [SerializeField] private float openSeconds = 0.5f;
        [Header("내용물")]
        [SerializeField] private Item bagPrefab;
        [SerializeField] private ItemData bagKind;
        [SerializeField] private ItemData fillKind;
        [SerializeField] private Item piecePrefab;
        [SerializeField] private int startCount = 4;
        [Tooltip("설명 패널에 보이는 내용물 이름과 아이콘. 택배로 오면 상품 값으로 채운다.")]
        [SerializeField] private string contentsName;
        [SerializeField] private Texture2D contentsIcon;
        [Header("배치. 한 층에 perLayer개씩 layers층")]
        [SerializeField] private int perLayer = 2;
        [SerializeField] private int layers = 2;
        [SerializeField] private float floorHeight = 0.02f;
        [SerializeField] private float layerHeight = 0.08f;
        [SerializeField] private float rowSpacing = 0.23f;

        private Item[] slots;
        // 날개 각도는 angleFrom에서 angleTo로 옮겨 가는 중이다. openTimer가 1이면 다 옮겼다.
        private float angleFrom;
        private float angleTo;
        private float openTimer = 1f;

        public bool IsOpen { get; private set; }
        public string UseLabel => IsOpen ? "상자 닫기" : "상자 열기";

        public void Describe(InfoSheet sheet)
        {
            var count = 0;
            if (slots != null)
                foreach (var bag in slots)
                    if (bag != null) count++;
            if (count == 0)
            {
                sheet.Title = "빈 상자";
                return;
            }
            sheet.Title = $"{contentsName} 상자";
            sheet.AddRow(contentsIcon, $"{contentsName} 봉지", $"x{count}");
            sheet.Cold = fillKind != null && fillKind.NeedsFridge;
        }

        // 골판지 모양을 코드로 만드는 상자는 그 날개를 쓴다. PoC 씬 상자는 인스펙터에 연결한 날개를 쓴다.
        private void Awake()
        {
            if (!TryGetComponent<BoxModel>(out var model)) return;
            leftFlap = model.LeftFlap;
            rightFlap = model.RightFlap;
        }

        // 택배로 온 상자의 내용물을 정한다. Start보다 먼저 부른다.
        public void Init(Item bag, ItemData bagData, ItemData fill, Item piece, int count, string displayName, Texture2D icon)
        {
            contentsName = displayName;
            contentsIcon = icon;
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
            if (openTimer >= 1f) return;
            openTimer = openSeconds > 0f ? Mathf.Min(1f, openTimer + Time.deltaTime / openSeconds) : 1f;
            SetFlaps(Mathf.Lerp(angleFrom, angleTo, openTimer * openTimer));
        }

        public void Use()
        {
            IsOpen = !IsOpen;
            // 지금 각도에서 새 목표 각도로 천천히 출발해 빨라지며 옮겨 간다.
            angleFrom = leftFlap.localEulerAngles.z;
            if (angleFrom > 180f) angleFrom -= 360f;
            angleTo = IsOpen ? openAngle : 0f;
            openTimer = 0f;
            // 닫혀 있으면 안의 봉지가 시선에 맞지 않게 한다.
            foreach (var bag in slots)
                if (bag != null) bag.SetHittable(IsOpen);
        }

        private void SetFlaps(float angle)
        {
            leftFlap.localRotation = Quaternion.Euler(0f, 0f, angle);
            rightFlap.localRotation = Quaternion.Euler(0f, 0f, -angle);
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
