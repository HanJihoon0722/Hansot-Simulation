// 튀김 워머의 칸 하나. 밧드(PoC는 트레이)를 받아 두고, 안의 음식이 식지 않게 하며 천천히 끝까지 데운다
using Dosirak.Data;
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class WarmerSlot : MonoBehaviour, IMachineInput, IInfoSource
    {
        [Tooltip("이 칸이 받는 용기 종류 (메인 씬은 공용 밧드, PoC는 워머 트레이).")]
        [SerializeField] private ItemData trayKind;
        [SerializeField] private Transform socket;
        [SerializeField] private Item startingTray;
        [Tooltip("1초에 올리는 온도(0~1). 0.05면 다 식기 직전에서 끝까지 약 20초 걸린다.")]
        [SerializeField] private float warmPerSecond = 0.05f;
        [Tooltip("칸이 비어 있을 때 시선을 받는 상자. 용기가 들어오면 꺼서 용기를 직접 집게 한다. 비워 두면 쓰지 않는다.")]
        [SerializeField] private Collider emptyHitBox;
        [SerializeField] private string displayName = "워머 칸";

        private Item tray;
        private PieceContainer contents;

        public PieceContainer Contents => contents;

        // 밧드가 들어 있으면 밧드를 직접 조준하므로, 칸은 비어 있을 때만 보인다.
        public void Describe(InfoSheet sheet)
        {
            sheet.Title = displayName;
            if (tray == null) sheet.Note = "비어 있음";
        }
        // 밧드가 들어오면 밧드를 직접 집으므로 칸에서 따로 꺼내지 않는다.
        public bool CanUnload => false;

        // Item.Awake가 끝난 뒤에 넣어야 해서 Start에서 처리한다.
        private void Start()
        {
            if (startingTray != null) Receive(startingTray);
        }

        private void Update()
        {
            if (tray != null && tray.transform.parent != socket) Release();
            if (contents != null) contents.Warm(warmPerSecond * Time.deltaTime);
            if (emptyHitBox != null) emptyHitBox.enabled = tray == null;
        }

        // 방금 꺼낸 자기 용기는 Update 전이라도 다시 받는다. 얼어붙은 것이나 잘 익지 않은 것이 들어 있으면 받지 않는다.
        public bool CanReceive(Item item)
        {
            if ((tray != null && (tray != item || item.transform.parent == socket)) || item.Data != trayKind) return false;
            var c = item.GetComponent<PieceContainer>();
            return c == null || (!c.HasFrozen && c.AllGood);
        }

        public void Receive(Item item)
        {
            if (tray != null) Release();
            tray = item;
            contents = item.GetComponent<PieceContainer>();
            contents.SetKeepWarm(true);
            item.PutInto(socket, Vector3.zero, true);
        }

        // 밧드가 들어가 놓이는 자리에 반투명 미리보기를 띄운다.
        public bool TryGetPreviewPose(Item item, out Pose pose)
        {
            pose = new Pose(socket.position, socket.rotation);
            return true;
        }

        public Item Unload() => null;

        private void Release()
        {
            contents.SetKeepWarm(false);
            tray = null;
            contents = null;
        }
    }
}
