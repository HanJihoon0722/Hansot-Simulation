// 시선 레이캐스트로 대상을 찾고 기본 손 동작(왼쪽 클릭), 기름 붓기(왼쪽 클릭 길게), 용기 통째로 동작(오른쪽 클릭), 기구 사용(E), 기구 들기(F 길게)를 처리하는 컴포넌트
using System;
using System.Collections.Generic;
using Dosirak.Cooking;
using Dosirak.Data;
using Dosirak.Interaction;
using Dosirak.Orders;
using Dosirak.Placement;
using Dosirak.Shop;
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
        [SerializeField] private PlacementPreview preview;
        [SerializeField] private FixtureCarrier carrier;
        [SerializeField] private FinishPainter painter;
        [SerializeField] private int maxPieces = 3;
        [SerializeField] private float pieceSpacing = 0.08f;
        // R을 짧게 눌렀을 때 돌리는 단위 각도.
        [SerializeField] private float rotateStep = 45f;
        // R을 이만큼(초) 넘게 누르고 있으면 마우스로 돌린다. 그 전에 떼면 rotateStep만큼 돌린다. 연타가 끊기지 않을 만큼 짧게 둔다.
        [SerializeField] private float freeRotateHoldTime = 0.2f;
        // 마우스로 돌릴 때 마우스 이동 1픽셀당 돌리는 각도.
        [SerializeField] private float freeRotateSensitivity = 0.3f;

        private InputAction hand;
        private InputAction whole;
        private InputAction use;
        private InputAction carry;
        private InputAction rotate;
        private InputAction lookInput;
        private bool rotating;
        private InputAction gridToggle;
        private bool freeRotating;
        private float rotateHeldTime;
        private readonly List<Item> heldPieces = new List<Item>();
        private IPieceSource pieceOrigin;
        private readonly List<ActionHint> hints = new List<ActionHint>();
        // 이번 프레임에 내려놓기 동작이 잡힌 물건. 미리보기를 보여 줄 대상이다.
        private Item placing;
        // 켜져 있으면 미리보기를 놓을 면 대신 칸 자리(slotPose)에 띄운다 (밧드를 워머 칸에 넣을 때).
        private bool slotPreview;
        private Pose slotPose;
        // 식용유 통을 붓고 있는 튀김기와 누르고 있던 시간.
        private FryerOil pouringInto;
        private float pourTimer;

        // 손에 든 물건 하나 (봉지, 바구니, 트레이, 보울, 봉투, 주걱).
        public Item HeldWhole { get; private set; }
        // 손에 든 낱개. 최대 maxPieces개.
        public IReadOnlyList<Item> HeldPieces => heldPieces;
        public GameObject Target { get; private set; }
        // 지금 할 수 있는 조작 안내. 설명 패널 맨 위에 보인다.
        public IReadOnlyList<ActionHint> Hints => hints;
        // PoC 씬 IMGUI용 글줄. Hints와 같은 내용이다.
        public string Prompt
        {
            get
            {
                var parts = new List<string>();
                foreach (var h in hints)
                {
                    var key = Key(h.Action) + (h.Alt != null ? "/" + Key(h.Alt) : "") + (h.Hold ? " 길게" : "");
                    parts.Add($"[{key}] {h.Label}");
                }
                return string.Join("    ", parts);
            }
        }

        private static string Key(InputAction action) => action.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions);
        // 길게 누르기 진행률(0~1). F로 옮길 기구를 보며 누르거나 왼쪽 클릭으로 기름을 붓는 동안만 0보다 크다.
        public float CarryProgress { get; private set; }

        private struct Look
        {
            public IItemReceiver Receiver;
            public IPieceSource Source;
            public IInteractable Interactable;
            public PieceContainer Container;
            public Item Item;
            // 물건이 아닌 옮길 수 있는 기구.
            public Movable Movable;
            public bool CanPlace;
            public Pose PlacePose;
        }

        private void Awake()
        {
            var map = actions.FindActionMap("Player", true);
            hand = map.FindAction("Hand", true);
            whole = map.FindAction("Whole", true);
            use = map.FindAction("Use", true);
            carry = map.FindAction("Carry", true);
            rotate = map.FindAction("Rotate", true);
            lookInput = map.FindAction("Look", true);
            gridToggle = map.FindAction("GridToggle", true);
        }

        private void Update()
        {
            // 든 봉지를 다 비워 쓰레기로 바뀌었으면 그 쓰레기를 든다.
            if (!ReferenceEquals(HeldWhole, null) && HeldWhole.ReplacedBy != null) HoldWhole(HeldWhole.ReplacedBy);
            CarryProgress = 0f;
            if (carrier.IsCarrying)
            {
                RefreshCarrying();
                return;
            }
            rotating = false;
            controller.LookLocked = false;
            placing = null;
            // 붓는 중에 손을 떼거나 커서를 풀면 붓기를 그만둔다.
            if (pouringInto != null && (!hand.IsPressed() || !controller.IsActive)) CancelPour();
            var acted = Refresh(out var placePose);
            if (placing != null && !acted) preview.Show(placing.transform, placePose);
            else preview.Hide();
        }

        // 대상을 찾고 안내 문구를 만든 뒤 입력이 있으면 실행한다. 실행했으면 true.
        private bool Refresh(out Pose placePose)
        {
            placePose = default;
            slotPreview = false;
            Target = null;
            hints.Clear();
            if (!controller.IsActive) return false;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (!Physics.Raycast(ray, out var hit, reach))
            {
                if (pouringInto != null) CancelPour();
                return false;
            }

            Target = hit.collider.gameObject;
            var look = new Look
            {
                Receiver = hit.collider.GetComponentInParent<IItemReceiver>(),
                Source = hit.collider.GetComponentInParent<IPieceSource>(),
                Interactable = hit.collider.GetComponentInParent<IInteractable>(),
                Container = hit.collider.GetComponentInParent<PieceContainer>(),
                Item = hit.collider.GetComponent<Item>(),
                Movable = hit.collider.GetComponentInParent<Item>() == null ? hit.collider.GetComponentInParent<Movable>() : null,
            };
            // 놓을 물건은 든 물건 하나, 아니면 마지막에 든 낱개다.
            var toPlace = HeldWhole != null ? HeldWhole : heldPieces.Count > 0 ? heldPieces[heldPieces.Count - 1] : null;
            if (toPlace != null && hit.collider.TryGetComponent<PlaceSurface>(out var surface))
                look.CanPlace = surface.TryGetPose(ray, reach, toPlace.LocalBox, out look.PlacePose, toPlace.PlaceYaw);
            placePose = look.PlacePose;
            var pourTarget = PlanPour(hit.collider.GetComponentInParent<FryerOil>());
            if (pouringInto != null && pourTarget != pouringInto) CancelPour();

            var handAction = PlanPaint(ray, out var handLabel) ?? PlanHand(look, out handLabel);
            var wholeAction = PlanWhole(look, out var wholeLabel);
            var useAction = PlanUse(look, out var useLabel);
            var movable = PlanCarry(look);
            if (slotPreview) placePose = slotPose;

            if (pourTarget != null) hints.Add(new ActionHint(hand, "기름 붓기", true));
            // 왼쪽과 오른쪽 클릭이 같은 일을 하면 칩 하나에 둘 다 보인다.
            if (handAction != null && wholeAction != null && handLabel == wholeLabel) hints.Add(new ActionHint(hand, handLabel, alt: whole));
            else
            {
                if (handAction != null) hints.Add(new ActionHint(hand, handLabel));
                if (wholeAction != null) hints.Add(new ActionHint(whole, wholeLabel));
            }
            if (useAction != null) hints.Add(new ActionHint(use, useLabel));
            if (movable != null) hints.Add(new ActionHint(carry, "옮기기", true));
            if (movable != null && carry.IsInProgress()) CarryProgress = carry.GetTimeoutCompletionPercentage();

            if (pourTarget != null && hand.IsPressed()) Pour(pourTarget);
            else if (hand.WasPressedThisFrame() && handAction != null) handAction();
            else if (whole.WasPressedThisFrame() && wholeAction != null) wholeAction();
            else if (use.WasPressedThisFrame() && useAction != null) useAction();
            else if (carry.WasPerformedThisFrame() && movable != null) carrier.PickUp(movable);
            else return false;
            return true;
        }

        // 왼쪽 클릭 길게. 가득 찬 식용유 통을 들고 비어 있는 튀김기를 보면 붓는다. 붓고 있는 튀김기는 계속 대상이다.
        private FryerOil PlanPour(FryerOil fryer)
        {
            if (fryer == null || HeldWhole == null || !HeldWhole.TryGetComponent<OilCan>(out var can) || !can.IsFull) return null;
            return fryer == pouringInto || fryer.CanPour ? fryer : null;
        }

        // 누르고 있는 동안 통이 떠서 기울며 기름이 찬다. 끝까지 누르면 빈 통이 손으로 돌아온다.
        private void Pour(FryerOil fryer)
        {
            var can = HeldWhole.GetComponent<OilCan>();
            if (pouringInto == null)
            {
                pouringInto = fryer;
                pourTimer = 0f;
                fryer.BeginPour(can);
            }
            pourTimer += Time.deltaTime;
            var progress = Mathf.Clamp01(pourTimer / fryer.PourSeconds);
            CarryProgress = progress;
            if (progress < 1f)
            {
                fryer.SetPour(progress);
                return;
            }
            fryer.FinishPour();
            pouringInto = null;
            HoldWhole(HeldWhole);
        }

        private void CancelPour()
        {
            pouringInto.CancelPour();
            pouringInto = null;
            HoldWhole(HeldWhole);
        }

        // E. 기구 조작. 택배 상자는 풀면서 나온 기구를 곧바로 들어 배치 상태가 되므로 손이 비어 있어야 한다.
        private Action PlanUse(Look look, out string label)
        {
            label = look.Interactable != null ? look.Interactable.UseLabel : "";
            if (label.Length == 0) return null;
            if (look.Interactable is DeliveryBox box)
                return HeldWhole == null && heldPieces.Count == 0 ? () => carrier.PickUp(box.Unpack()) : null;
            return look.Interactable.Use;
        }

        // F 길게 누르기. 손이 비어 있고 가구나 조리 기구를 보고 있으면 그 기구를 든다. 통째로 드는 것(Pack)은 오른쪽 클릭이 맡는다.
        private Movable PlanCarry(Look look)
        {
            if (HeldWhole != null || heldPieces.Count > 0) return null;
            return look.Movable != null && !look.Movable.IsPack ? look.Movable : null;
        }

        // 기구를 들고 있는 동안. 다른 손 동작은 하지 않는다.
        private void RefreshCarrying()
        {
            Target = null;
            hints.Clear();
            preview.Hide();
            if (!controller.IsActive) return;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            // 통째로 든 것(디스펜서, 박스)은 봉지처럼 오른쪽 클릭으로 내려놓는다. 취소는 없다.
            if (carrier.Carried.IsPack)
            {
                if (carrier.Tick(ray, reach, whole.WasPressedThisFrame()))
                    hints.Add(new ActionHint(whole, "통째로 내려놓기"));
                return;
            }
            // F를 다시 누르거나 오른쪽 클릭으로 취소한다.
            if (carry.WasPressedThisFrame() || whole.WasPressedThisFrame())
            {
                carrier.Cancel();
                rotating = false;
                controller.LookLocked = false;
                return;
            }
            var canRotate = carrier.CanRotate;
            if (canRotate) UpdateRotate();
            if (carrier.UsesGrid && gridToggle.WasPressedThisFrame()) carrier.ToggleGrid();
            var canPlace = carrier.Tick(ray, reach, hand.WasPressedThisFrame());
            if (canPlace) hints.Add(new ActionHint(hand, "내려놓기"));
            if (canRotate)
            {
                hints.Add(new ActionHint(rotate, $"{rotateStep:0}도 돌리기"));
                hints.Add(new ActionHint(rotate, "마우스로 돌리기", true));
            }
            if (carrier.UsesGrid) hints.Add(new ActionHint(gridToggle, carrier.GridOn ? "그리드 끄기" : "그리드 켜기"));
            hints.Add(new ActionHint(carry, "취소", alt: whole));
        }

        // R을 freeRotateHoldTime보다 짧게 누르면 다음 rotateStep도 배수로 돌린다.
        // 그보다 길게 누르고 있으면 그 자리에서 마우스 좌우로 각도 제한 없이 돌리고, 떼면 그리드 칸에 다시 맞춘다.
        private void UpdateRotate()
        {
            if (rotate.WasPressedThisFrame())
            {
                rotating = true;
                freeRotating = false;
                rotateHeldTime = 0f;
            }
            if (rotating && rotate.IsPressed())
            {
                rotateHeldTime += Time.deltaTime;
                if (!freeRotating && rotateHeldTime >= freeRotateHoldTime)
                {
                    freeRotating = true;
                    carrier.BeginFreeRotate();
                }
                if (freeRotating) carrier.Rotate(lookInput.ReadValue<Vector2>().x * freeRotateSensitivity);
            }
            if (rotating && !rotate.IsPressed())
            {
                if (freeRotating) carrier.EndFreeRotate();
                else carrier.StepRotate(rotateStep);
                rotating = false;
                freeRotating = false;
            }
            // 누르고 있는 동안은 시선을 멈춘다. 짧게 누를 때도 그 사이 시선이 흔들리지 않는다.
            controller.LookLocked = rotating;
        }

        // 왼쪽 클릭. 바닥재나 벽지 낱개(또는 그것이 든 봉지)를 들고 바를 수 있는 면을 보면 하나를 써서 바로 바른다.
        // 다른 왼쪽 클릭 동작보다 먼저다. 이미 같은 재질인 면이면 바르지 않고 원래 동작(내려놓기 등)을 한다.
        private Action PlanPaint(Ray ray, out string label)
        {
            label = "";
            if (painter == null) return null;
            var container = heldPieces.Count == 0 && HeldWhole != null ? HeldWhole.GetComponent<PieceContainer>() : null;
            var next = heldPieces.Count > 0 ? heldPieces[heldPieces.Count - 1] : container != null ? container.Last : null;
            var finish = next != null ? next.Data.Finish : null;
            if (finish == null || !painter.Preview(ray, reach, finish)) return null;

            var verb = finish.Target == FinishTarget.Floor ? "바닥재 깔기" : "벽지 바르기";
            label = $"{verb} (남은 {(container != null ? container.Count : heldPieces.Count)}개)";
            return () =>
            {
                painter.Apply(finish);
                if (container != null) container.TakeOne(HeldWhole);
                else RemoveLastPiece();
                Destroy(next.gameObject);
            };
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
            // 기계 투입구(슬라이서)는 꺼낼 곳이 아니라 헷갈리지 않으므로 왼쪽 클릭으로 넣는다.
            if (look.Receiver is IMachineInput machine && machine.CanReceive(last))
            {
                label = "넣기";
                return () =>
                {
                    RemoveLastPiece();
                    machine.Receive(last);
                };
            }
            // 그 밖의 넣기는 오른쪽 클릭이다. 왼쪽 클릭은 꺼내기와 내려놓기만 한다.
            if (!look.CanPlace) return null;
            label = "내려놓기";
            placing = last;
            var pose = look.PlacePose;
            return () =>
            {
                RemoveLastPiece();
                last.PlaceAt(pose);
            };
        }

        private Action PlanHandHoldingItem(Look look, out string label)
        {
            label = "";
            var held = HeldWhole;
            var heldContainer = held.GetComponent<PieceContainer>();
            var heldReceiver = held.GetComponent<IItemReceiver>();

            // 기계 투입구(워머 칸, 슬라이서 받침판)는 왼쪽 클릭으로도 통째로 넣는다.
            if (look.Receiver is IMachineInput machine && machine.CanReceive(held))
            {
                label = "넣기";
                if (machine.TryGetPreviewPose(held, out var slot)) PreviewAtSlot(held, slot);
                return () =>
                {
                    HeldWhole = null;
                    machine.Receive(held);
                };
            }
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
            // 봉지, 바구니, 트레이는 넣을 곳이 없고 놓을 수 있는 면을 보면 오른쪽 클릭처럼 통째로 내려놓는다.
            var pack = IsPack(held);
            if (!pack && look.Source != null && look.Source.CanReturn(held))
            {
                label = "되돌리기";
                var source = look.Source;
                return () =>
                {
                    HeldWhole = null;
                    source.Return(held);
                };
            }
            if (!pack && look.Receiver != null && !ReferenceEquals(look.Receiver, heldReceiver) && look.Receiver.CanReceive(held))
            {
                label = ReceiveLabel(look.Receiver);
                var receiver = look.Receiver;
                return () =>
                {
                    HeldWhole = null;
                    receiver.Receive(held);
                };
            }
            if (!look.CanPlace) return null;
            label = pack ? "통째로 내려놓기" : "내려놓기";
            placing = held;
            var pose = look.PlacePose;
            return () =>
            {
                HeldWhole = null;
                held.PlaceAt(pose);
            };
        }

        // 오른쪽 클릭. 봉지, 바구니, 밧드, 디스펜서를 통째로 들고 내려놓기, 전부 옮기기. 든 낱개를 대상에 넣거나 꺼낸 곳에 다시 넣기. 기계 투입구에서 다시 꺼내기.
        private Action PlanWhole(Look look, out string label)
        {
            label = "";
            if (HeldWhole == null && heldPieces.Count == 0)
            {
                // 디스펜서, 종이 박스, 주걱 홈은 기구 옮기기로 통째로 든다.
                if (look.Movable != null && look.Movable.IsPack)
                {
                    label = "통째로 들기";
                    var movable = look.Movable;
                    return () => carrier.PickUp(movable);
                }
                // 하나만 드는 물건(식용유 통, 쓰레기)은 오른쪽 클릭으로도 든다.
                if (look.Item != null && look.Item.Single)
                {
                    label = "들기";
                    var can = look.Item;
                    return () => HoldWhole(can);
                }
                // 기계 투입구에 넣은 것(슬라이서의 치킨)을 다시 꺼낸다.
                if (look.Receiver is IMachineInput machine && machine.CanUnload)
                {
                    label = "꺼내기";
                    return () =>
                    {
                        var unloaded = machine.Unload();
                        if (unloaded.IsPiece) AddPiece(unloaded, null);
                        else HoldWhole(unloaded);
                    };
                }
                if (look.Item == null || !IsPack(look.Item)) return null;
                label = "통째로 들기";
                var item = look.Item;
                return () => HoldWhole(item);
            }

            if (heldPieces.Count > 0)
            {
                var last = heldPieces[heldPieces.Count - 1];
                var isOrigin = look.Source != null && ReferenceEquals(look.Source, pieceOrigin);
                if (look.Source != null && look.Source.CanReturn(last) && (isOrigin || look.Receiver == null || !look.Receiver.CanReceive(last)))
                {
                    label = isOrigin ? "다시 넣기" : "넣기";
                    var source = look.Source;
                    return () =>
                    {
                        RemoveLastPiece();
                        source.Return(last);
                    };
                }
                // 기계 투입구는 왼쪽 클릭으로 넣는다.
                if (look.Receiver == null || look.Receiver is IMachineInput || !look.Receiver.CanReceive(last)) return null;
                label = ReceiveLabel(look.Receiver);
                var receiver = look.Receiver;
                return () =>
                {
                    RemoveLastPiece();
                    receiver.Receive(last);
                };
            }

            var held = HeldWhole;
            if (!IsPack(held))
            {
                // 하나만 드는 물건(식용유 통, 쓰레기)은 오른쪽 클릭으로도 넣고(쓰레기통에 버리기) 내려놓는다.
                if (!held.Single) return null;
                if (look.Receiver != null && look.Receiver.CanReceive(held))
                {
                    label = ReceiveLabel(look.Receiver);
                    var into = look.Receiver;
                    return () =>
                    {
                        HeldWhole = null;
                        into.Receive(held);
                    };
                }
                if (!look.CanPlace) return null;
                label = "내려놓기";
                placing = held;
                var canPose = look.PlacePose;
                return () =>
                {
                    HeldWhole = null;
                    held.PlaceAt(canPose);
                };
            }
            var heldContainer = held.GetComponent<PieceContainer>();
            if (look.Receiver != null && !ReferenceEquals(look.Receiver, heldContainer) && look.Receiver.CanReceive(held))
            {
                label = "통째로 넣기";
                var receiver = look.Receiver;
                if (receiver is IMachineInput machine && machine.TryGetPreviewPose(held, out var slot)) PreviewAtSlot(held, slot);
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
            placing = held;
            var pose = look.PlacePose;
            return () =>
            {
                HeldWhole = null;
                held.PlaceAt(pose);
            };
        }

        // 넣기 전에 칸 자리에 반투명 미리보기를 띄운다.
        private void PreviewAtSlot(Item held, Pose pose)
        {
            placing = held;
            slotPreview = true;
            slotPose = pose;
        }

        // 대상에 넣는 동작의 안내 문구. 손님에게는 건네고 쓰레기통에는 버린다.
        private static string ReceiveLabel(IItemReceiver receiver) =>
            receiver is Customer ? "건네기" : receiver is TrashBin ? "버리기" : "넣기";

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
