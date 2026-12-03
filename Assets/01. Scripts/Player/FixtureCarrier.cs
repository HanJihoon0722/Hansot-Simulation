// 기구를 들고 옮기는 동안의 상태를 맡는 컴포넌트. 올려진 것까지 함께 들고, 가구와 깔개는 바닥 그리드, 벽 장식은 벽 그리드, 작은 기구는 손에 들고 놓는다
using System.Collections.Generic;
using Dosirak.Cooking;
using Dosirak.Placement;
using UnityEngine;

namespace Dosirak.Player
{
    public class FixtureCarrier : MonoBehaviour
    {
        [SerializeField] private Transform holdPoint;
        [SerializeField] private PlacementPreview preview;
        [SerializeField] private PlacementGrid grid;
        [SerializeField] private float cellSize = 0.1f;
        // 손에 든 조리 기구의 왼쪽 위 모서리가 놓일 화면 위치(뷰포트 0~1, 아래 왼쪽이 0). 이 점의 오른쪽 아래만 가린다.
        // 기본값은 화면의 약 1/7(0.38 x 0.38)이다. 1/5을 넘지 않게 둔다.
        [SerializeField] private Vector2 heldScreenCorner = new Vector2(0.62f, 0.38f);
        // 손에 든 조리 기구 앞면까지의 거리(m).
        [SerializeField] private float heldNearDistance = 0.5f;
        // 켜져 있으면 가구, 깔개, 벽 장식을 그리드 칸에 맞춰 놓는다. G로 켜고 끈다.
        [SerializeField] private bool gridOn = true;
        // 기구 윗면 위에서 함께 옮길 것을 찾는 높이.
        [SerializeField] private float riderHeight = 1.5f;
        // 윗면에 닿아 있다고 보는 바닥 높이 차이.
        [SerializeField] private float riderTolerance = 0.03f;
        // 허공을 겨눴을 때 시선 끝 아래 바닥을 찾으려고 발밑 높이에서 이만큼 위에서 아래로 쏜다.
        [SerializeField] private float aimDropHeight = 0.5f;

        private Movable carried;
        private Transform carriedParent;
        private Pose carriedPose;
        // 월드 기준 회전 각도(도). 돌릴 수 있는 것을 들었을 때만 쓴다.
        private float yaw;
        // 마우스로 돌리는 동안에는 시작할 때의 자리에서 제자리 회전만 한다. 칸 맞추기와 겹침 검사는 R을 뗀 뒤에 한다.
        private bool freeRotating;
        private bool hasAnchor;
        private Vector3 anchor;
        private Pose lastPose;
        private bool lastValid;
        private readonly List<Transform> riders = new List<Transform>();
        private readonly List<Transform> riderParents = new List<Transform>();
        private readonly List<Collider> colliders = new List<Collider>();
        private readonly List<bool> colliderStates = new List<bool>();
        private readonly List<Renderer> hidden = new List<Renderer>();
        // 손에 든 동안 HeldItem 층으로 옮긴 오브젝트와 원래 층.
        private readonly List<Transform> layered = new List<Transform>();
        private readonly List<int> layers = new List<int>();
        private readonly Collider[] found = new Collider[64];
        private readonly RaycastHit[] hits = new RaycastHit[16];

        public bool IsCarrying => carried != null;
        public bool CanRotate => carried != null && carried.CanRotate;
        public bool UsesGrid => carried != null && carried.UsesGrid;
        public bool GridOn => gridOn;

        public void ToggleGrid() => gridOn = !gridOn;
        public Movable Carried => carried;

        public void PickUp(Movable movable)
        {
            carried = movable;
            lastValid = false;
            freeRotating = false;
            var t = movable.transform;
            // 지금 놓인 방향에서 돌리기 시작한다.
            yaw = t.eulerAngles.y;
            carriedParent = t.parent;
            carriedPose = new Pose(t.position, t.rotation);

            GatherRiders(movable);
            foreach (var rider in riders)
            {
                riderParents.Add(rider.parent);
                rider.SetParent(t, true);
            }

            movable.GetComponentsInChildren(true, colliders);
            foreach (var c in colliders)
            {
                colliderStates.Add(c.enabled);
                c.enabled = false;
            }

            if (movable.UsesGrid)
            {
                movable.GetComponentsInChildren(true, hidden);
                foreach (var r in hidden) r.forceRenderingOff = true;
            }
            else
            {
                PlaceInHand(t, movable.LocalBox);
            }
        }

        // 손에 든 기구를 화면 오른쪽 아래로 내려, 왼쪽 위 모서리만 보이게 한다. 크기와 상관없이 화면을 가리는 넓이가 같다.
        // 원근 때문에 뒤쪽 모서리가 화면 가운데에 더 가까우므로, 뒷면 왼쪽 위 모서리를 기준 점에 맞춘다.
        private void PlaceInHand(Transform t, Bounds box)
        {
            var cam = holdPoint.GetComponentInParent<Camera>();
            var camTransform = cam.transform;
            var corner = cam.ViewportToWorldPoint(new Vector3(heldScreenCorner.x, heldScreenCorner.y, heldNearDistance + box.size.z));
            var rotation = camTransform.rotation;
            t.SetPositionAndRotation(corner - rotation * new Vector3(box.min.x, box.max.y, box.max.z), rotation);
            t.SetParent(holdPoint, true);

            // 손에 든 기구는 HeldItem 층으로 옮긴다. 주 카메라는 이 층을 그리지 않고, 위에 겹친 손 카메라가 따로 그려서 벽을 뚫고 보이지 않는다.
            var held = LayerMask.NameToLayer(HeldLayer);
            t.GetComponentsInChildren(true, layered);
            foreach (var child in layered)
            {
                layers.Add(child.gameObject.layer);
                child.gameObject.layer = held;
            }
        }

        public const string HeldLayer = "HeldItem";

        // 드는 동안 매 프레임 부른다. 놓을 수 있으면 미리보기를 보여 주고, place면 놓는다. 안내 문구용으로 놓을 수 있는지 돌려준다.
        public bool Tick(Ray ray, float reach, bool place)
        {
            // 마우스로 돌리는 중. 시작한 자리에서 루트 원점을 축으로 매끄럽게 돌려 보여 주기만 하고 놓지는 않는다.
            if (freeRotating)
            {
                if (hasAnchor)
                {
                    var rotation = Quaternion.Euler(0f, yaw, 0f);
                    preview.Show(carried.transform, new Pose(anchor, rotation));
                }
                return false;
            }

            var canPlace = false;
            var pose = default(Pose);
            var cell = gridOn ? cellSize : 0f;
            if (carried.Kind == MoveKind.Wall)
            {
                if (TryFindSurface(ray, reach, SurfaceKind.Wall, out var wall, out var hit, out _) && wall.TryGetWallFace(hit.normal, out var face))
                {
                    ShowGrid(face, hit.point);
                    canPlace = wall.TryGetWallPose(face, hit.point, carried.LocalBox, cell, out pose);
                }
                else grid.Hide();
            }
            else if (carried.UsesGrid)
            {
                if (TryFindSurface(ray, reach, SurfaceKind.Floor, out var floor, out var hit, out var blocked))
                {
                    ShowGrid(floor.TopFace, hit.point);
                    canPlace = floor.TryGetGridPose(ray, reach, carried.LocalBox, yaw, cell, carried.Kind == MoveKind.Rug, out pose);
                }
                else
                {
                    // 허공을 겨눠도 시선 끝(벽 등에 막히면 그 앞) 바로 아래가 바닥이면 그 자리에 놓는다.
                    var down = new Ray(AimPoint(ray, Mathf.Min(reach, blocked)) + Vector3.up * aimDropHeight, Vector3.down);
                    if (TryFindSurface(down, aimDropHeight * 2f, SurfaceKind.Floor, out floor, out hit, out _))
                    {
                        ShowGrid(floor.TopFace, hit.point);
                        canPlace = floor.TryGetGridPose(down, aimDropHeight * 2f, carried.LocalBox, yaw, cell, carried.Kind == MoveKind.Rug, out pose);
                    }
                    else grid.Hide();
                }
            }
            else if (Physics.Raycast(ray, out var hit, reach) && hit.collider.TryGetComponent<PlaceSurface>(out var surface))
                canPlace = carried.CanRotate
                    ? surface.TryGetPose(ray, reach, carried.LocalBox, Quaternion.Euler(0f, yaw, 0f), out pose)
                    : surface.TryGetPose(ray, reach, carried.LocalBox, out pose);

            lastPose = pose;
            lastValid = canPlace;
            if (!canPlace)
            {
                // 자리는 계산됐지만 겹쳐서 놓지 못하면 그 자리에 빨간 미리보기로 알려 준다.
                // 가구, 깔개, 벽 장식은 손에 보이지 않으므로, 놓을 면을 못 찾아도(허공 등) 시선 끝에 빨갛게 보여 들고 있다는 것을 알린다.
                if (HasPose(pose)) preview.Show(carried.transform, pose, true);
                else if (carried.UsesGrid) preview.Show(carried.transform, AimPose(ray, Mathf.Min(reach, BlockDistance(ray, reach))), true);
                else preview.Hide();
                return false;
            }
            if (place)
            {
                Drop(pose);
                return true;
            }
            preview.Show(carried.transform, pose);
            return true;
        }

        // 놓을 면이 없을 때 빨간 미리보기를 보일 자리. 시선이 발밑 높이 평면에 닿으면(reach 안) 그곳, 아니면 시선 끝 아래 발밑 높이에 둔다.
        // 벽 장식은 시선 끝에 띄워 플레이어 쪽을 보게 한다.
        private Pose AimPose(Ray ray, float reach)
        {
            var box = carried.LocalBox;
            var flat = Vector3.ProjectOnPlane(ray.direction, Vector3.up);
            if (flat.sqrMagnitude < 0.0001f) flat = transform.forward;
            if (carried.Kind == MoveKind.Wall)
            {
                var facing = Quaternion.LookRotation(-flat.normalized, Vector3.up);
                return new Pose(ray.GetPoint(reach) - facing * box.center, facing);
            }
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            return new Pose(AimPoint(ray, reach) - rotation * new Vector3(box.center.x, box.min.y, box.center.z), rotation);
        }

        // 시선이 reach 안에서 발밑 높이 평면에 닿으면 그 점, 아니면 시선 끝 바로 아래 발밑 높이의 점.
        private Vector3 AimPoint(Ray ray, float reach)
        {
            var feet = transform.position.y;
            var point = ray.GetPoint(reach);
            if (ray.direction.y < 0f)
            {
                var distance = (ray.origin.y - feet) / -ray.direction.y;
                if (distance < reach) point = ray.GetPoint(distance);
            }
            point.y = feet;
            return point;
        }

        // 기본값 Pose는 회전 네 값이 모두 0이다. 계산된 자리의 회전은 단위 쿼터니언이라 0이 될 수 없다.
        private static bool HasPose(Pose pose) =>
            pose.rotation.x != 0f || pose.rotation.y != 0f || pose.rotation.z != 0f || pose.rotation.w != 0f;

        // 가구를 놓을 바닥이나 벽 장식을 붙일 벽을 찾는다. 시선은 다른 기구와 물건을 통과하고, 그 밖의 것에서 멈춘다.
        // 옆 기구나 벽 장식을 가리켜도 그 뒤의 바닥이나 벽에 대고 밀어 붙일 수 있게 하기 위해서다.
        // blockDistance는 기구와 물건이 아닌 것에 처음 막힌 거리다. 없으면 float.MaxValue.
        private bool TryFindSurface(Ray ray, float reach, SurfaceKind kind, out PlaceSurface found, out RaycastHit foundHit, out float blockDistance)
        {
            found = null;
            foundHit = default;
            var count = Physics.RaycastNonAlloc(ray, hits, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var floorDistance = float.MaxValue;
            blockDistance = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider.TryGetComponent<PlaceSurface>(out var surface) && surface.Kind == kind)
                {
                    if (hit.distance >= floorDistance) continue;
                    floorDistance = hit.distance;
                    found = surface;
                    foundHit = hit;
                }
                else if (CarryRoot(hit.collider.transform) == null) blockDistance = Mathf.Min(blockDistance, hit.distance);
            }
            return found != null && floorDistance < blockDistance;
        }

        private float BlockDistance(Ray ray, float reach)
        {
            TryFindSurface(ray, reach, SurfaceKind.Floor, out _, out _, out var blocked);
            return blocked;
        }

        private void ShowGrid(SurfaceFace face, Vector3 point)
        {
            if (gridOn) grid.Show(face, point, cellSize);
            else grid.Hide();
        }

        // 마우스로 돌리기 시작한다(R 길게). 지금 미리보기 자리의 루트 원점(모델 바닥 중앙)을 축으로 삼는다. 놓을 자리가 없었으면 각도만 바뀐다.
        public void BeginFreeRotate()
        {
            if (!CanRotate) return;
            freeRotating = true;
            hasAnchor = lastValid;
            anchor = lastPose.position;
        }

        // R을 떼면 다음 Tick부터 다시 시선을 따라 칸에 맞춘 자리를 찾는다.
        public void EndFreeRotate() => freeRotating = false;

        // 각도 제한 없이 돌린다(R 길게 누른 채 마우스).
        public void Rotate(float degrees)
        {
            if (CanRotate) yaw = Mathf.Repeat(yaw + degrees, 360f);
        }

        // 다음 step도 배수까지 돌린다(R 짧게). 12.78도에서는 45도, 45도에서는 90도가 된다.
        public void StepRotate(float step)
        {
            if (CanRotate) yaw = Mathf.Repeat((Mathf.Floor(yaw / step + 0.001f) + 1f) * step, 360f);
        }

        // 원래 자리로 되돌린다.
        public void Cancel() => Drop(carriedPose);

        private void Drop(Pose pose)
        {
            var t = carried.transform;
            t.SetParent(carriedParent, true);
            t.SetPositionAndRotation(pose.position, pose.rotation);

            foreach (var r in hidden) r.forceRenderingOff = false;
            for (var i = 0; i < layered.Count; i++) layered[i].gameObject.layer = layers[i];
            for (var i = 0; i < colliders.Count; i++) colliders[i].enabled = colliderStates[i];
            for (var i = 0; i < riders.Count; i++) riders[i].SetParent(riderParents[i], true);

            hidden.Clear();
            layered.Clear();
            layers.Clear();
            colliders.Clear();
            colliderStates.Clear();
            riders.Clear();
            riderParents.Clear();
            carried = null;
            freeRotating = false;
            lastValid = false;
            preview.Hide();
            grid.Hide();
        }

        // 기구 윗면 위 기둥 공간에서 윗면에 닿아 있고 중심이 윗면 안에 있는 물건과 작은 기구를 찾는다.
        // 그 위에 쌓인 것도 같은 기둥 안이면 함께 찾는다.
        private void GatherRiders(Movable movable)
        {
            var t = movable.transform;
            var box = movable.LocalBox;
            // LocalBox는 루트 위치와 방향 기준(크기 배율 적용)이므로 회전과 이동만으로 바꾼다.
            var toLocal = Quaternion.Inverse(t.rotation);
            var topY = (t.position + t.rotation * new Vector3(0f, box.max.y, 0f)).y;
            var localCenter = new Vector3(box.center.x, box.max.y + riderHeight * 0.5f, box.center.z);
            var half = new Vector3(box.extents.x, riderHeight * 0.5f, box.extents.z);
            var count = Physics.OverlapBoxNonAlloc(t.position + t.rotation * localCenter, half, found, t.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var c = found[i];
                var root = CarryRoot(c.transform);
                if (root == null || root == t || root.IsChildOf(t) || riders.Contains(root)) continue;
                // 깔개는 위에 놓인 가구와 기구를 함께 옮기지 않는다.
                if (movable.Kind == MoveKind.Rug && root.GetComponent<Movable>() != null) continue;
                var bounds = c.bounds;
                if (bounds.min.y < topY - riderTolerance) continue;
                var local = toLocal * (bounds.center - t.position);
                if (Mathf.Abs(local.x - box.center.x) > box.extents.x || Mathf.Abs(local.z - box.center.z) > box.extents.z) continue;
                riders.Add(root);
            }
        }

        // 충돌체에서 위로 올라가며 가장 바깥의 물건이나 기구 루트를 찾는다. 둘 다 없으면 함께 옮길 대상이 아니다.
        private static Transform CarryRoot(Transform t)
        {
            Transform result = null;
            for (; t != null; t = t.parent)
                if (t.GetComponent<Item>() != null || t.GetComponent<Movable>() != null) result = t;
            return result;
        }
    }
}
