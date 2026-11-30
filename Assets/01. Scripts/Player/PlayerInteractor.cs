// 시선 레이캐스트로 대상을 찾고 기본 손 동작(왼쪽 클릭), 용기 통째로 동작(오른쪽 클릭), 기구 사용(E)을 처리하는 컴포넌트
using System;
using System.Collections.Generic;
using Dosirak.Cooking;
using Dosirak.Interaction;
using Dosirak.Orders;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dosirak.Player
{
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private Camera cam;
        [SerializeField] private Transform holdPoint;
        [SerializeField] private PlayerController controller;
        [SerializeField] private float reach = 2.5f;
        [SerializeField] private float placeableNormalY = 0.7f;
        [SerializeField] private int maxPieces = 3;
        [SerializeField] private float pieceSpacing = 0.08f;

        private InputAction hand;
        private InputAction whole;
        private InputAction use;
        private readonly List<Item> heldPieces = new List<Item>();
        private IPieceSource pieceOrigin;
        private readonly List<string> promptParts = new List<string>();

        // 손에 든 물건 하나 (봉지, 바구니, 트레이, 보울, 봉투, 주걱).
        public Item HeldWhole { get; private set; }
        // 손에 든 낱개. 최대 maxPieces개.
        public IReadOnlyList<Item> HeldPieces => heldPieces;
        public GameObject Target { get; private set; }
        public string Prompt { get; private set; } = "";

        private struct Look
        {
            public IItemReceiver Receiver;
            public IPieceSource Source;
            public IInteractable Interactable;
            public PieceContainer Container;
            public Item Item;
            public bool CanPlace;
            public Vector3 Point;
        }

        private void Awake()
        {
            var map = actions.FindActionMap("Player", true);
            hand = map.FindAction("Hand", true);
            whole = map.FindAction("Whole", true);
            use = map.FindAction("Use", true);
        }

        private void Update()
        {
            Target = null;
            Prompt = "";
            if (!controller.IsActive) return;
            if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, reach)) return;

            Target = hit.collider.gameObject;
            var look = new Look
            {
                Receiver = hit.collider.GetComponentInParent<IItemReceiver>(),
                Source = hit.collider.GetComponentInParent<IPieceSource>(),
                Interactable = hit.collider.GetComponentInParent<IInteractable>(),
                Container = hit.collider.GetComponentInParent<PieceContainer>(),
                Item = hit.collider.GetComponent<Item>(),
                CanPlace = hit.normal.y > placeableNormalY,
                Point = hit.point,
            };

            var handAction = PlanHand(look, out var handLabel);
            var wholeAction = PlanWhole(look, out var wholeLabel);
            var useLabel = look.Interactable != null ? look.Interactable.UseLabel : "";

            promptParts.Clear();
            if (handAction != null) promptParts.Add($"[{hand.GetBindingDisplayString()}] {handLabel}");
            if (wholeAction != null) promptParts.Add($"[{whole.GetBindingDisplayString()}] {wholeLabel}");
            if (useLabel.Length > 0) promptParts.Add($"[{use.GetBindingDisplayString()}] {useLabel}");
            Prompt = string.Join("    ", promptParts);

            if (hand.WasPressedThisFrame()) handAction?.Invoke();
            else if (whole.WasPressedThisFrame()) wholeAction?.Invoke();
            else if (use.WasPressedThisFrame() && useLabel.Length > 0) look.Interactable.Use();
        }

        // 왼쪽 클릭. 꺼내기, 넣기, 들기, 내려놓기, 담기, 되돌리기.
        private Action PlanHand(Look look, out string label)
        {
            label = "";
            if (HeldWhole != null) return PlanHandHoldingItem(look, out label);
            if (heldPieces.Count > 0) return PlanHandHoldingPieces(look, out label);

            if (look.Source != null && look.Source.CanTake(null))
            {
                label = "꺼내기";
                var source = look.Source;
                return () =>
                {
                    var item = source.TakeOne(null);
                    if (item.IsPiece) AddPiece(item, source);
                    else HoldWhole(item);
                };
            }
            // 봉지, 바구니, 트레이는 오른쪽 클릭으로만 통째로 든다.
            if (look.Item != null && !IsPack(look.Item))
            {
                label = "들기";
                var item = look.Item;
                return () =>
                {
                    if (item.IsPiece) AddPiece(item, null);
                    else HoldWhole(item);
                };
            }
            return null;
        }

        private Action PlanHandHoldingPieces(Look look, out string label)
        {
            label = "";
            var last = heldPieces[heldPieces.Count - 1];
            // 꺼낸 곳을 다시 보고 있으면 더 꺼낸다.
            if (look.Source != null && ReferenceEquals(look.Source, pieceOrigin) && heldPieces.Count < maxPieces && look.Source.CanTake(null))
            {
                label = "1개 더 꺼내기";
                var source = look.Source;
                return () => AddPiece(source.TakeOne(null), source);
            }
            if (look.Receiver != null && look.Receiver.CanReceive(last))
            {
                label = "넣기";
                var receiver = look.Receiver;
                return () =>
                {
                    RemoveLastPiece();
                    receiver.Receive(last);
                };
            }
            if (!look.CanPlace) return null;
            label = "내려놓기";
            var point = look.Point;
            return () =>
            {
                RemoveLastPiece();
                last.PlaceAt(point);
            };
        }

        private Action PlanHandHoldingItem(Look look, out string label)
        {
            label = "";
            var held = HeldWhole;
            var heldContainer = held.GetComponent<PieceContainer>();
            var heldReceiver = held.GetComponent<IItemReceiver>();

            // 든 용기 안의 것을 대상에 1개 넣는다 (봉지에서 바구니로, 주걱에서 보울로).
            if (heldContainer != null && heldContainer.Last != null && look.Receiver != null
                && !ReferenceEquals(look.Receiver, heldContainer) && look.Receiver.CanReceive(heldContainer.Last))
            {
                label = $"{heldContainer.Last.Data.DisplayName} 넣기";
                var receiver = look.Receiver;
                return () => receiver.Receive(heldContainer.TakeOne(held));
            }
            // 대상에서 1개 꺼내 든 것에 담는다 (밥솥에서 주걱으로, 수저 통에서 봉투로).
            if (heldReceiver != null && look.Source != null && !ReferenceEquals(look.Source, heldReceiver)
                && look.Source.CanTake(held) && HolderAccepts(heldReceiver, look.Source))
            {
                label = $"{look.Source.NextKind.DisplayName} 담기";
                var source = look.Source;
                return () => heldReceiver.Receive(source.TakeOne(held));
            }
            // 놓여 있는 것을 든 것에 담는다 (완성 보울을 봉투에).
            if (heldReceiver != null && look.Item != null && look.Item != held && heldReceiver.CanReceive(look.Item))
            {
                var item = look.Item;
                label = item.TryGetComponent<BowlContainer>(out var bowl) ? $"{bowl.Menu.DisplayName} 담기" : $"{item.Data.DisplayName} 담기";
                return () => heldReceiver.Receive(item);
            }
            if (IsPack(held)) return null;

            if (look.Source != null && look.Source.CanReturn(held))
            {
                label = "되돌리기";
                var source = look.Source;
                return () =>
                {
                    HeldWhole = null;
                    source.Return(held);
                };
            }
            if (look.Receiver != null && !ReferenceEquals(look.Receiver, heldReceiver) && look.Receiver.CanReceive(held))
            {
                label = look.Receiver is Customer ? "건네기" : "넣기";
                var receiver = look.Receiver;
                return () =>
                {
                    HeldWhole = null;
                    receiver.Receive(held);
                };
            }
            if (!look.CanPlace) return null;
            label = "내려놓기";
            var point = look.Point;
            return () =>
            {
                HeldWhole = null;
                held.PlaceAt(point);
            };
        }

        // 오른쪽 클릭. 봉지, 바구니, 트레이를 통째로 들고 내려놓기, 전부 옮기기. 낱개를 봉지에 다시 넣기.
        private Action PlanWhole(Look look, out string label)
        {
            label = "";
            if (HeldWhole == null && heldPieces.Count == 0)
            {
                if (look.Item == null || !IsPack(look.Item)) return null;
                label = "통째로 들기";
                var item = look.Item;
                return () => HoldWhole(item);
            }

            if (heldPieces.Count > 0)
            {
                var last = heldPieces[heldPieces.Count - 1];
                if (look.Source == null || !look.Source.CanReturn(last)) return null;
                label = "다시 넣기";
                var source = look.Source;
                return () =>
                {
                    RemoveLastPiece();
                    source.Return(last);
                };
            }

            var held = HeldWhole;
            if (!IsPack(held)) return null;
            var heldContainer = held.GetComponent<PieceContainer>();
            if (look.Receiver != null && !ReferenceEquals(look.Receiver, heldContainer) && look.Receiver.CanReceive(held))
            {
                label = "통째로 넣기";
                var receiver = look.Receiver;
                return () =>
                {
                    HeldWhole = null;
                    receiver.Receive(held);
                };
            }
            if (look.Container != null && look.Container.CanPourFrom(heldContainer))
            {
                label = "전부 옮기기";
                var target = look.Container;
                return () =>
                {
                    target.PourFrom(heldContainer);
                    // 튀김 바구니는 옮긴 뒤 원래 튀김기 칸으로 돌아간다.
                    if (held.Home == null || !held.Home.CanReceive(held)) return;
                    HeldWhole = null;
                    held.Home.Receive(held);
                };
            }
            if (!look.CanPlace) return null;
            label = "통째로 내려놓기";
            var point = look.Point;
            return () =>
            {
                HeldWhole = null;
                held.PlaceAt(point);
            };
        }

        // 하나씩 꺼낼 수 있는 용기(봉지, 바구니, 트레이)인지.
        private static bool IsPack(Item item) => item.TryGetComponent<PieceContainer>(out var container) && container.TakeByHand;

        // 든 것이 대상에서 나올 다음 것을 받을 수 있는지.
        private static bool HolderAccepts(IItemReceiver holder, IPieceSource source)
        {
            if (source is PieceContainer pc) return pc.Last != null && holder.CanReceive(pc.Last);
            var kind = source.NextKind;
            return holder switch
            {
                PieceContainer c => c.AcceptsKind(kind),
                BagContainer bag => bag.AcceptsKind(kind),
                BowlContainer bowl => bowl.AcceptsKind(kind),
                _ => false,
            };
        }

        private void HoldWhole(Item item)
        {
            HeldWhole = item;
            item.Hold(holdPoint);
        }

        private void AddPiece(Item item, IPieceSource origin)
        {
            if (item == null) return;
            pieceOrigin = origin;
            heldPieces.Add(item);
            item.Hold(holdPoint);
            LayoutPieces();
        }

        private void RemoveLastPiece()
        {
            heldPieces.RemoveAt(heldPieces.Count - 1);
            if (heldPieces.Count == 0) pieceOrigin = null;
            LayoutPieces();
        }

        // 손에 든 낱개를 화면 오른쪽 아래에서 왼쪽으로 한 칸씩 늘려 보여 준다.
        private void LayoutPieces()
        {
            for (var i = 0; i < heldPieces.Count; i++)
                heldPieces[i].transform.localPosition = Vector3.left * (i * pieceSpacing);
        }
    }
}
