// 튀김기의 바구니 칸 하나. 바구니를 받아 두고, 내리면 안의 재료를 튀긴다
using Dosirak.Data;
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class FryerSlot : MonoBehaviour, IItemReceiver, IInteractable
    {
        [SerializeField] private ItemData basketKind;
        [SerializeField] private Transform socket;
        [SerializeField] private Item startingBasket;
        [SerializeField] private float lowerDepth = 0.2f;
        [Tooltip("이 칸이 걸린 기름통. 비워 두면 기름 없이 튀긴다 (PoC 씬).")]
        [SerializeField] private FryerOil oil;

        private Item basket;
        private PieceContainer contents;
        private Vector3 raisedPosition;

        public bool IsLowered { get; private set; }
        public PieceContainer Contents => contents;
        // 기름이 없거나 너무 더러우면 내릴 수 없다. 얼어붙은 튀김이 들어 있어도 다시 튀길 수 없다.
        public string UseLabel => basket == null ? "" : IsLowered ? "바구니 올리기" : !CanLower ? "" : "바구니 내리기";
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
            // 내린 뒤에 기름을 빼면 더 익지 않는다.
            if (IsLowered && (oil == null || oil.HasOil)) contents.Cook(Time.deltaTime);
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
            socket.localPosition = raisedPosition + Vector3.down * (IsLowered ? lowerDepth : 0f);
            // 기름에 잠긴 동안은 바구니를 집을 수 없다.
            basket.SetHittable(!IsLowered);
        }

        private void Release()
        {
            basket = null;
            contents = null;
            IsLowered = false;
            socket.localPosition = raisedPosition;
        }
    }
}
