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
        [SerializeField] private bool hidePieces;
        [Tooltip("켜져 있으면 왼쪽 클릭으로 1개씩 꺼내고 오른쪽 클릭으로 통째로 든다 (봉지, 바구니, 트레이). 꺼져 있으면 왼쪽 클릭으로 든다 (주걱).")]
        [SerializeField] private bool takeByHand = true;
        [SerializeField] private int columns = 4;
        [SerializeField] private float spacing = 0.07f;
        [SerializeField] private float baseHeight = 0.04f;
        [Tooltip("씬에 미리 놓아 둔 봉지만. 시작할 때 이 프리팹으로 fixedKind를 1봉지 개수만큼 채운다.")]
        [SerializeField] private Item fillPiece;

        private readonly List<Item> pieces = new List<Item>();
        private bool keepWarm;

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
            item.IsPiece && AcceptsKind(item.Data) && (!goodOnly || item.Doneness == Doneness.Good);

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
            item.ShowAll();
            return item;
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
        }

        public void SetKeepWarm(bool value)
        {
            keepWarm = value;
            foreach (var item in pieces) item.KeepWarm = value;
        }

        public void Cook(float deltaTime)
        {
            foreach (var item in pieces) item.Cook(deltaTime);
        }

        private void Layout()
        {
            var rows = Mathf.Max(1, Mathf.CeilToInt(pieces.Count / (float)columns));
            for (var i = 0; i < pieces.Count; i++)
            {
                var x = (i % columns - (columns - 1) / 2f) * spacing;
                var z = (i / columns - (rows - 1) / 2f) * spacing;
                pieces[i].PutInto(transform, new Vector3(x, baseHeight, z));
            }
        }
    }
}
