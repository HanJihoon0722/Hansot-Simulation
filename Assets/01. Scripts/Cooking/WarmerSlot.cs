// 튀김 워머의 칸 하나. 트레이를 받아 두고, 안의 튀김 온도를 계속 유지한다
using Dosirak.Data;
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class WarmerSlot : MonoBehaviour, IItemReceiver
    {
        [SerializeField] private ItemData trayKind;
        [SerializeField] private Transform socket;
        [SerializeField] private Item startingTray;

        private Item tray;
        private PieceContainer contents;

        public PieceContainer Contents => contents;

        // Item.Awake가 끝난 뒤에 넣어야 해서 Start에서 처리한다.
        private void Start()
        {
            if (startingTray != null) Receive(startingTray);
        }

        private void Update()
        {
            if (tray != null && tray.transform.parent != socket) Release();
        }

        // 방금 꺼낸 자기 트레이는 Update 전이라도 다시 받는다.
        public bool CanReceive(Item item) => (tray == null || (tray == item && item.transform.parent != socket)) && item.Data == trayKind;

        public void Receive(Item item)
        {
            if (tray != null) Release();
            tray = item;
            contents = item.GetComponent<PieceContainer>();
            contents.SetKeepWarm(true);
            item.PutInto(socket, Vector3.zero, true);
        }

        private void Release()
        {
            contents.SetKeepWarm(false);
            tray = null;
            contents = null;
        }
    }
}
