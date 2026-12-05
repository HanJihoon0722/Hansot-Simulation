// 튀김기의 바구니 칸 하나. 바구니를 받아 두고, 내리면 안의 재료를 튀긴다. 설명 패널에 담긴 튀김과 튀김 정도 게이지를 보인다
using Dosirak.Data;
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class FryerSlot : MonoBehaviour, IItemReceiver, IInteractable, IInfoSource
    {
        [SerializeField] private ItemData basketKind;
        [SerializeField] private Transform socket;
        [SerializeField] private Item startingBasket;
        [SerializeField] private float lowerDepth = 0.2f;
        [Tooltip("바구니를 끝까지 내리거나 올리는 데 걸리는 시간(초). 내릴 때는 천천히 출발해 점점 빨라진다(Ease In).")]
        [SerializeField] private float lowerSeconds = 0.8f;
        [Tooltip("이 칸이 걸린 기름통. 비워 두면 기름 없이 튀긴다 (PoC 씬).")]
        [SerializeField] private FryerOil oil;
        [SerializeField] private string displayName = "튀김기 바구니";

        private Item basket;
        private PieceContainer contents;
        private Vector3 raisedPosition;
        // 0이면 다 올라갔고 1이면 다 내려갔다.
        private float lowered;

        public bool IsLowered { get; private set; }
        public PieceContainer Contents => contents;
        // 걸려 있는 바구니. 없으면 null.
        public Item Basket => basket;
        // 기름이 없거나 너무 더러우면 내릴 수 없다. 얼어붙은 튀김이 들어 있어도 다시 튀길 수 없다.
        public string UseLabel => basket == null ? "" : IsLowered ? "바구니 올리기" : !CanLower ? "" : "바구니 내리기";
        // 걸린 바구니를 조준해도 칸이 설명한다.
        public bool CoversHeldItems => true;

        // 게이지는 담긴 것의 평균 익힌 시간을 조리 프로필의 gaugeSeconds로 나눈 값이다. 두 선 사이에서 건지면 잘 익는다.
        public void Describe(InfoSheet sheet)
        {
            sheet.Title = displayName;
            if (basket == null)
            {
                sheet.Note = "바구니 없음";
                return;
            }
            contents.DescribeContents(sheet, false);
            var profile = contents.Count > 0 ? contents.Last.Data.CookProfile : null;
            if (profile == null) return;
            var seconds = 0f;
            foreach (var p in contents.Pieces) seconds += p.CookSeconds;
            var progress = Mathf.Clamp01(seconds / contents.Count / profile.GaugeSeconds);
            var marks = new Vector2(profile.GoodFrom, profile.BurntFrom) / profile.GaugeSeconds;
            sheet.SetGauge("튀김 정도", progress, marks, $"{Mathf.RoundToInt(progress * 100f)}%");
        }

        private bool CanLower => (oil == null || oil.CanLower) && !contents.HasFrozen;

        // Item.Awake가 끝난 뒤에 넣어야 해서 Start에서 처리한다.
        private void Start()
        {
            raisedPosition = socket.localPosition;
            if (startingBasket != null) Receive(startingBasket);
        }

        private void Update()
        {
            if (basket != null && basket.transform.parent != socket) Release();
            // 내린 정도를 일정한 빠르기로 옮기고 제곱으로 깊이를 정한다. 내릴 때는 천천히 출발하고, 올릴 때는 빠르게 출발해 위에서 멈춘다.
            var goal = IsLowered ? 1f : 0f;
            if (lowered != goal)
            {
                lowered = Mathf.MoveTowards(lowered, goal, lowerSeconds > 0f ? Time.deltaTime / lowerSeconds : 1f);
                socket.localPosition = raisedPosition + Vector3.down * (lowerDepth * lowered * lowered);
            }
            // 내린 뒤에 기름을 빼면 더 익지 않는다.
            // 끝까지 내려가 기름에 잠긴 뒤부터 익는다.
            if (IsLowered && lowered >= 1f && (oil == null || oil.HasOil)) contents.Cook(Time.deltaTime);
        }

        // 방금 꺼낸 자기 바구니는 Update 전이라도 다시 받는다.
        public bool CanReceive(Item item) => (basket == null || (basket == item && item.transform.parent != socket)) && item.Data == basketKind;

        public void Receive(Item item)
        {
            if (basket != null) Release();
            basket = item;
            contents = item.GetComponent<PieceContainer>();
            item.Home = this;
            item.PutInto(socket, Vector3.zero, true);
        }

        public void Use()
        {
            if (basket == null || (!IsLowered && !CanLower)) return;
            IsLowered = !IsLowered;
            // 넣은 튀김 개수만큼 기름이 더러워진다.
            if (IsLowered && oil != null) oil.AddDirt(contents.Count);
            // 기름에 잠긴 동안은 바구니를 집을 수 없다.
            basket.SetHittable(!IsLowered);
        }

        private void Release()
        {
            basket = null;
            contents = null;
            IsLowered = false;
            lowered = 0f;
            socket.localPosition = raisedPosition;
        }
    }
}
