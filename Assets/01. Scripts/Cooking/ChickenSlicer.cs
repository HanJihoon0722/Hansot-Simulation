// 치킨을 최대 3개 넣고(왼쪽 클릭, 오른쪽 클릭으로 다시 꺼냄) E로 켜면 누름 뚜껑이 눌러 갈아 아래 밧드에 슬라이스를 떨어뜨리는 치킨 슬라이서 기계
using System.Collections.Generic;
using Dosirak.Data;
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class ChickenSlicer : MonoBehaviour, IInteractable, IMachineInput, IInfoSource
    {
        [Header("부품")]
        [SerializeField] private Transform[] blades;
        [Tooltip("누름 뚜껑. 치킨을 누르는 동안에만 보인다.")]
        [SerializeField] private Transform pusher;
        [Tooltip("치킨이 놓이는 자리(위쪽 통 안).")]
        [SerializeField] private Transform hopper;
        [Tooltip("통 안에서 치킨이 놓이는 자리. 넣은 순서대로 채운다.")]
        [SerializeField] private Vector3[] slotOffsets =
        {
            new Vector3(0f, 0f, -0.038f), new Vector3(0f, 0f, 0.038f), new Vector3(0f, 0.03f, 0f),
        };
        [Tooltip("밧드가 놓이는 자리(받침판 위).")]
        [SerializeField] private Transform panSocket;
        [SerializeField] private ItemData panKind;
        [SerializeField] private Item startingPan;
        [Header("동작 값")]
        [Tooltip("넣은 치킨 개수별 가는 시간(초). [0]이 1개일 때다. 길이가 한 번에 넣을 수 있는 최대 개수다.")]
        [SerializeField] private float[] sliceSecondsByCount = { 2f, 3.75f, 5f };
        [Tooltip("켜져 있을 때 칼날 드럼이 도는 속도(도/초). 좌우 두 드럼은 윗면이 가운데로 말려 들어가게 서로 반대로 돈다.")]
        [SerializeField] private float bladeSpeed = 720f;
        [Tooltip("자를 때 누름 뚜껑이 내려가는 거리(m).")]
        [SerializeField] private float pushDepth = 0.05f;

        [SerializeField] private string displayName = "치킨 슬라이서";

        private readonly List<Item> loaded = new List<Item>();
        private bool running;
        private float timer;
        private float duration;
        private Item pan;
        private PieceContainer panContents;
        private Vector3 pusherTop;

        // 치킨이 들어 있고 아직 돌지 않을 때만 켤 수 있다. 다 갈리면 저절로 꺼진다.
        public void Describe(InfoSheet sheet)
        {
            sheet.Title = displayName;
            if (loaded.Count > 0) sheet.AddRow(loaded[0].Data.Icon, loaded[0].Data.DisplayName, $"x{loaded.Count}");
            sheet.Note = running ? "써는 중" : loaded.Count == 0 ? "비어 있음" : "";
        }

        public string UseLabel => !running && loaded.Count > 0 ? "슬라이서 켜기" : "";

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

        public void Use()
        {
            if (running || loaded.Count == 0) return;
            running = true;
            duration = sliceSecondsByCount[loaded.Count - 1];
            timer = duration;
        }

        private void Update()
        {
            if (pan != null && pan.transform.parent != panSocket) ReleasePan();
            if (!running)
            {
                pusher.gameObject.SetActive(false);
                return;
            }
            // 두 드럼의 윗면이 가운데로 말려 들어가게 돌린다. 분쇄기처럼 사이에 넣은 치킨을 아래로 끌어내린다.
            foreach (var blade in blades)
                blade.Rotate(0f, 0f, Mathf.Sign(blade.localPosition.x) * bladeSpeed * Time.deltaTime, Space.Self);

            timer -= Time.deltaTime;
            // 뚜껑이 나타나 내려가며 치킨을 칼날 쪽으로 밀어 넣는다. 다 갈리면 다시 사라진다.
            pusher.gameObject.SetActive(true);
            var push = Vector3.down * (pushDepth * Mathf.Clamp01(1f - timer / duration));
            pusher.localPosition = pusherTop + push;
            for (var i = 0; i < loaded.Count; i++) loaded[i].transform.localPosition = slotOffsets[i] + push;
            // 자르는 도중 밧드를 빼거나 밧드에 자리가 모자라면, 밧드가 다시 받을 수 있을 때까지 기다린다.
            if (timer > 0f || !PanFits(loaded[0].Data.SlicedResult, loaded.Count)) return;

            foreach (var item in loaded)
            {
                item.ChangeData(item.Data.SlicedResult);
                panContents.Receive(item);
            }
            loaded.Clear();
            running = false;
        }

        // 밧드가 이 종류를 count개 더 받을 수 있는지.
        private bool PanFits(ItemData kind, int count) =>
            panContents != null && panContents.AcceptsKind(kind) && panContents.Count + count <= panContents.Capacity;

        public bool CanReceive(Item item)
        {
            if (item.Data == panKind) return pan == null || (pan == item && item.transform.parent != panSocket);
            // 얼어붙은 치킨은 썰지 않는다.
            return !running && loaded.Count < sliceSecondsByCount.Length && item.IsPiece && !item.Frozen
                && item.Data.SlicedResult != null && PanFits(item.Data.SlicedResult, loaded.Count + 1);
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
            item.PutInto(hopper, slotOffsets[loaded.Count]);
            loaded.Add(item);
        }

        // 미리보기는 쓰지 않는다.
        public bool TryGetPreviewPose(Item item, out Pose pose)
        {
            pose = default;
            return false;
        }

        // 돌기 전에는 마지막에 넣은 치킨부터 다시 꺼낸다.
        public bool CanUnload => !running && loaded.Count > 0;

        public Item Unload()
        {
            var item = loaded[loaded.Count - 1];
            loaded.RemoveAt(loaded.Count - 1);
            return item;
        }

        private void ReleasePan()
        {
            pan = null;
            panContents = null;
        }
    }
}
