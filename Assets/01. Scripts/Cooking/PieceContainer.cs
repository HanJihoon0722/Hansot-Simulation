// 봉지, 튀김 바구니, 워머 트레이, 주걱처럼 한 종류의 낱개를 정해진 양까지 담는 컴포넌트
using System.Collections.Generic;
using Dosirak.Data;
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    [RequireComponent(typeof(Item))]
    public class PieceContainer : MonoBehaviour, IItemReceiver, IPieceSource
    {
        [SerializeField] private ItemData fixedKind;
        [SerializeField] private int capacity;
        [SerializeField] private bool acceptsPieces = true;
        [SerializeField] private bool goodOnly;
        [Tooltip("튀김 바구니와 워머 트레이처럼 조리하는 재료만 받는다.")]
        [SerializeField] private bool cookableOnly;
        [Tooltip("얼어붙은 음식을 받지 않는다 (튀김 바구니). 워머 칸에 든 동안에는 이 값과 상관없이 받지 않는다.")]
        [SerializeField] private bool rejectFrozen;
        [SerializeField] private bool hidePieces;
        [Tooltip("켜져 있으면 왼쪽 클릭으로 1개씩 꺼내고 오른쪽 클릭으로 통째로 든다 (봉지, 바구니, 트레이). 꺼져 있으면 왼쪽 클릭으로 든다 (주걱).")]
        [SerializeField] private bool takeByHand = true;
        [SerializeField] private int columns = 4;
        [SerializeField] private float spacing = 0.07f;
        [SerializeField] private float baseHeight = 0.04f;
        [Tooltip("0이면 앞뒤(z) 간격도 spacing과 같다.")]
        [SerializeField] private float rowSpacing;
        [Tooltip("0이면 한 층에 모두 깐다. 0보다 크면 한 층에 이 개수씩 깔고 위로 쌓는다 (가라아게 봉지 2층).")]
        [SerializeField] private int perLayer;
        [SerializeField] private float layerHeight = 0.04f;
        [Header("흩어 담기. 모두 0이면 격자에 반듯하게 놓는다")]
        [Tooltip("격자 자리에서 좌우, 앞뒤로 흩트리는 최대 거리(m).")]
        [SerializeField] private float scatter;
        [Tooltip("위아래로 흩트리는 최대 거리(m).")]
        [SerializeField] private float scatterHeight;
        [Tooltip("켜져 있으면 낱개마다 방향을 무작위로 돌린다.")]
        [SerializeField] private bool randomYaw;
        [Tooltip("낱개를 기울이는 최대 각도(도).")]
        [SerializeField] private float tilt;
        [Tooltip("이 용기 안에서만 낱개를 이 배율로 보인다. 꺼내면 원래 크기로 돌아온다 (봉지 안에서 조금 작게).")]
        [SerializeField] private float pieceScale = 1f;
        [Tooltip("씬에 미리 놓아 둔 봉지만. 시작할 때 이 프리팹으로 fixedKind를 1봉지 개수만큼 채운다.")]
        [SerializeField] private Item fillPiece;
        [Tooltip("다 비면 이 물건으로 바뀐다 (가라아게 봉지가 쪼그라든 빈 봉지 쓰레기로). 비워 두면 그대로 남는다.")]
        [SerializeField] private Item emptyResult;

        private readonly List<Item> pieces = new List<Item>();
        private bool keepWarm;
        // 흩트리는 값은 칸 번호로 정해진다. 꺼내고 넣어도 남은 낱개는 제자리에 있다.
        private int scatterSeed;

        // 있으면 그 종류(썬 치킨)를 낱개 조각 더미로 보인다 (공용 밧드).
        private PiecePile pile;

        private void Awake()
        {
            scatterSeed = Random.Range(0, int.MaxValue / 2);
            pile = GetComponent<PiecePile>();
        }

        public IReadOnlyList<Item> Pieces => pieces;
        public bool TakeByHand => takeByHand;
        public int Count => pieces.Count;
        public Item Last => pieces.Count > 0 ? pieces[pieces.Count - 1] : null;
        // 고정 종류가 없으면 처음 들어온 낱개의 종류를 따른다.
        public ItemData Kind => fixedKind != null ? fixedKind : Last != null ? Last.Data : null;
        // capacity가 0이면 담긴 종류의 1봉지 개수가 최대량이다.
        public int Capacity => capacity > 0 ? capacity : Kind != null ? Kind.PerBag : 0;

        public ItemData NextKind => Last != null ? Last.Data : null;

        private void Start()
        {
            if (fillPiece == null || fixedKind == null || pieces.Count > 0) return;
            for (var i = 0; i < fixedKind.PerBag; i++)
            {
                var piece = Instantiate(fillPiece);
                piece.Init(fixedKind);
                Receive(piece);
            }
        }

        public bool AcceptsKind(ItemData kind)
        {
            if (!acceptsPieces || kind == null) return false;
            if (cookableOnly && kind.CookProfile == null) return false;
            if (Kind != null && Kind != kind) return false;
            var max = capacity > 0 ? capacity : kind.PerBag;
            return pieces.Count < max;
        }

        public bool CanReceive(Item item) =>
            item.IsPiece && AcceptsKind(item.Data) && (!goodOnly || item.Doneness == Doneness.Good)
            && !(item.Frozen && (rejectFrozen || keepWarm))
            && !(keepWarm && item.IsCookable && item.Doneness != Doneness.Good);

        // 얼어붙은 것이 하나라도 들었는지. 튀김기에 내리거나 워머에 넣을 수 없다.
        public bool HasFrozen => pieces.Exists(p => p.Frozen);
        // 조리하는 것은 모두 잘 익었는지. 워머에는 잘 익은 것만 넣는다.
        public bool AllGood => pieces.TrueForAll(p => !p.IsCookable || p.Doneness == Doneness.Good);

        public void Receive(Item item)
        {
            pieces.Add(item);
            item.KeepWarm = keepWarm;
            // 봉지 안에서는 숨기고, 다른 용기로 옮겨지면 다시 보이게 한다.
            if (hidePieces) item.HideAll();
            else item.ShowAll();
            Layout();
        }

        // 맨손이나 다른 물건을 들고 하나씩 꺼낼 수 있는 용기만 꺼내 준다. 주걱은 꺼내지 않고 담아 옮긴다.
        public bool CanTake(Item tool) => takeByHand && pieces.Count > 0;

        // 꺼냈던 낱개를 같은 종류 용기에 다시 넣는다. 봉지처럼 평소에 받지 않는 용기도 되돌리기는 받는다.
        public bool CanReturn(Item item) =>
            takeByHand && item.IsPiece && (Kind == null || Kind == item.Data) && pieces.Count < (capacity > 0 ? capacity : item.Data.PerBag);

        public void Return(Item item) => Receive(item);

        public Item TakeOne(Item tool)
        {
            var item = Last;
            if (item == null) return null;
            pieces.RemoveAt(pieces.Count - 1);
            item.KeepWarm = false;
            item.transform.localScale = Vector3.one;
            item.ShowAll();
            RefreshPile();
            ReplaceIfEmpty();
            return item;
        }

        // 다 비었고 바뀔 물건이 정해져 있으면 그 물건으로 바뀐다.
        private void ReplaceIfEmpty()
        {
            if (emptyResult == null || pieces.Count > 0) return;
            GetComponent<Item>().ReplaceWith(emptyResult);
        }

        // 다른 용기에서 받을 수 있는 낱개를 전부 옮겨 온다 (바구니에서 워머 트레이로).
        public bool CanPourFrom(PieceContainer other) =>
            other != this && other.pieces.Exists(CanReceive);

        public void PourFrom(PieceContainer other)
        {
            for (var i = 0; i < other.pieces.Count;)
            {
                var item = other.pieces[i];
                if (!CanReceive(item))
                {
                    i++;
                    continue;
                }
                other.pieces.RemoveAt(i);
                other.Layout();
                Receive(item);
            }
            other.ReplaceIfEmpty();
        }

        public void SetKeepWarm(bool value)
        {
            keepWarm = value;
            foreach (var item in pieces) item.KeepWarm = value;
        }

        public void Warm(float amount)
        {
            foreach (var item in pieces) item.Warm(amount);
        }

        public void Cook(float deltaTime)
        {
            foreach (var item in pieces) item.Cook(deltaTime);
        }

        // 담긴 것을 종류별로 묶어 설명 줄로 넣고, 냉장 보관할 것이 있으면 눈송이를 켠다.
        // withState면 가장 차가운 것의 온도를 체온계로, 익힘을 메모로 넣는다.
        public void DescribeContents(InfoSheet sheet, bool withState)
        {
            if (pieces.Count == 0)
            {
                sheet.Note = "비어 있음";
                return;
            }
            var kinds = new List<ItemData>();
            var counts = new List<int>();
            foreach (var p in pieces)
            {
                // 익히기 시작한 것은 냉장 보관할 날재료가 아니다.
                if (p.Data.NeedsFridge && p.CookSeconds <= 0f) sheet.Cold = true;
                var i = kinds.IndexOf(p.Data);
                if (i < 0)
                {
                    kinds.Add(p.Data);
                    counts.Add(1);
                }
                else counts[i]++;
            }
            for (var i = 0; i < kinds.Count; i++)
            {
                sheet.AddRow(kinds[i].Icon, kinds[i].DisplayName, $"x{counts[i]}");
            }
            if (!withState) return;

            Item coldest = null;
            var same = true;
            foreach (var p in pieces)
            {
                if (p.Data.UsesTemperature && (coldest == null || p.Temperature < coldest.Temperature)) coldest = p;
                if (p.Doneness != pieces[0].Doneness) same = false;
            }
            if (coldest != null) sheet.SetThermometer(coldest.Temperature, coldest.Frozen);
            if (Last.IsCookable) sheet.Note = same ? Item.DonenessLabel(pieces[0].Doneness) : "익힘 섞임";
        }

        private void Layout()
        {
            // 층을 나누면 한 층의 칸 배치는 개수와 상관없이 고정이다. 꺼내도 남은 것이 제자리에 있다.
            var layerSize = perLayer > 0 ? perLayer : Mathf.Max(1, pieces.Count);
            var rows = Mathf.Max(1, Mathf.CeilToInt(layerSize / (float)columns));
            var zStep = rowSpacing > 0f ? rowSpacing : spacing;
            for (var i = 0; i < pieces.Count; i++)
            {
                var layer = i / layerSize;
                var j = i % layerSize;
                var x = (j % columns - (columns - 1) / 2f) * spacing;
                var z = (j / columns - (rows - 1) / 2f) * zStep;
                var position = new Vector3(x, baseHeight + layer * layerHeight, z);
                var rotation = Quaternion.identity;
                if (scatter > 0f || scatterHeight > 0f || randomYaw || tilt > 0f)
                {
                    var rng = new System.Random(scatterSeed + i * 7919);
                    position += new Vector3(Spread(rng, scatter), Mathf.Abs(Spread(rng, scatterHeight)), Spread(rng, scatter));
                    var yaw = randomYaw ? (float)rng.NextDouble() * 360f : 0f;
                    rotation = Quaternion.Euler(Spread(rng, tilt), yaw, Spread(rng, tilt));
                }
                pieces[i].PutInto(transform, position);
                var t = pieces[i].transform;
                t.localRotation = rotation;
                t.localScale = Vector3.one * pieceScale;
            }
            RefreshPile();
        }

        // 조각 더미로 보이는 종류면 물건은 숨기고 더미를 개수에 맞춘다.
        private void RefreshPile()
        {
            if (pile == null) return;
            var asPile = pile.Handles(Kind);
            if (asPile)
                foreach (var item in pieces) item.HideAll();
            pile.Show(asPile ? pieces : System.Array.Empty<Item>());
        }

        // -range에서 range 사이의 값.
        private static float Spread(System.Random rng, float range) => ((float)rng.NextDouble() * 2f - 1f) * range;
    }
}
