// E로 켜고, 치킨을 넣으면 누름대가 눌러 갈아 아래 밧드에 슬라이스를 떨어뜨리는 치킨 슬라이서 기계
using Dosirak.Data;
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class ChickenSlicer : MonoBehaviour, IInteractable, IItemReceiver
    {
        [Header("부품")]
        [SerializeField] private Transform[] blades;
        [Tooltip("누름 뚜껑. 치킨을 누르는 동안에만 보인다.")]
        [SerializeField] private Transform pusher;
        [Tooltip("치킨이 갈리는 동안 놓이는 자리(위쪽 통 안).")]
        [SerializeField] private Transform hopper;
        [Tooltip("밧드가 놓이는 자리(받침판 위).")]
        [SerializeField] private Transform panSocket;
        [SerializeField] private ItemData panKind;
        [SerializeField] private Item startingPan;
        [Header("동작 값")]
        [SerializeField] private float sliceSeconds = 2f;
        [Tooltip("켜져 있을 때 칼날 드럼이 도는 속도(도/초). 좌우 두 드럼은 윗면이 가운데로 말려 들어가게 서로 반대로 돈다.")]
        [SerializeField] private float bladeSpeed = 720f;
        [Tooltip("자를 때 누름대가 내려가는 거리(m).")]
        [SerializeField] private float pushDepth = 0.05f;

        private bool isOn;
        private Item current;
        private float timer;
        private Item pan;
        private PieceContainer panContents;
        private Vector3 pusherTop;

        public string UseLabel => isOn ? "슬라이서 끄기" : "슬라이서 켜기";

        private void Awake()
        {
            pusherTop = pusher.localPosition;
            pusher.gameObject.SetActive(false);
        }

        // Item.Awake가 끝난 뒤에 넣어야 해서 Start에서 처리한다.
        private void Start()
        {
            if (startingPan != null) Receive(startingPan);
        }

        public void Use() => isOn = !isOn;

        private void Update()
        {
            if (pan != null && pan.transform.parent != panSocket) ReleasePan();
            // 두 드럼의 윗면이 가운데로 말려 들어가게 돌린다. 분쇄기처럼 사이에 넣은 치킨을 아래로 끌어내린다.
            if (isOn)
                foreach (var blade in blades)
                    blade.Rotate(0f, 0f, Mathf.Sign(blade.localPosition.x) * bladeSpeed * Time.deltaTime, Space.Self);

            if (current == null)
            {
                pusher.gameObject.SetActive(false);
                return;
            }
            timer -= Time.deltaTime;
            // 뚜껑이 나타나 내려가며 치킨을 칼날 쪽으로 밀어 넣는다. 다 갈리면 다시 사라진다.
            pusher.gameObject.SetActive(true);
            var t = Mathf.Clamp01(1f - timer / sliceSeconds);
            pusher.localPosition = pusherTop + Vector3.down * (pushDepth * t);
            current.transform.localPosition = Vector3.down * (pushDepth * t);
            // 자르는 도중 밧드를 빼거나 밧드가 차면, 밧드가 다시 받을 수 있을 때까지 기다린다.
            if (timer > 0f || panContents == null || !panContents.AcceptsKind(current.Data.SlicedResult)) return;

            var item = current;
            current = null;
            item.ChangeData(item.Data.SlicedResult);
            panContents.Receive(item);
        }

        public bool CanReceive(Item item)
        {
            if (item.Data == panKind) return pan == null || (pan == item && item.transform.parent != panSocket);
            return isOn && current == null && panContents != null && item.IsPiece
                && item.Data.SlicedResult != null && panContents.AcceptsKind(item.Data.SlicedResult);
        }

        public void Receive(Item item)
        {
            if (item.Data == panKind)
            {
                if (pan != null) ReleasePan();
                pan = item;
                panContents = item.GetComponent<PieceContainer>();
                item.PutInto(panSocket, Vector3.zero, true);
                return;
            }
            current = item;
            timer = sliceSeconds;
            item.PutInto(hopper, Vector3.zero);
        }

        private void ReleasePan()
        {
            pan = null;
            panContents = null;
        }
    }
}
