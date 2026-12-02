// 기구를 들고 옮기는 동안의 상태를 맡는 컴포넌트. 올려진 것까지 함께 들고, 가구는 그리드로 작은 기구는 손에 들고 놓는다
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
        // 기구 윗면 위에서 함께 옮길 것을 찾는 높이.
        [SerializeField] private float riderHeight = 1.5f;
        // 윗면에 닿아 있다고 보는 바닥 높이 차이.
        [SerializeField] private float riderTolerance = 0.03f;

        private Movable carried;
        private Transform carriedParent;
        private Pose carriedPose;
        private int quarterTurns;
        private readonly List<Transform> riders = new List<Transform>();
        private readonly List<Transform> riderParents = new List<Transform>();
        private readonly List<Collider> colliders = new List<Collider>();
        private readonly List<bool> colliderStates = new List<bool>();
        private readonly List<Renderer> hidden = new List<Renderer>();
        private readonly Collider[] found = new Collider[64];
        private readonly RaycastHit[] hits = new RaycastHit[16];

        public bool IsCarrying => carried != null;
        public bool IsFurniture => carried != null && carried.IsFurniture;
        public Movable Carried => carried;

        public void PickUp(Movable movable)
        {
            carried = movable;
            var t = movable.transform;
            // 바닥은 회전하지 않은 면이라고 보고, 지금 놓인 방향에서 돌리기 시작한다.
            quarterTurns = Mathf.RoundToInt(t.eulerAngles.y / 90f);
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

            if (movable.IsFurniture)
            {
                movable.GetComponentsInChildren(true, hidden);
                foreach (var r in hidden) r.forceRenderingOff = true;
            }
            else
            {
                t.SetParent(holdPoint, false);
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
            }
        }

        // 드는 동안 매 프레임 부른다. 놓을 수 있으면 미리보기를 보여 주고, place면 놓는다. 안내 문구용으로 놓을 수 있는지 돌려준다.
        public bool Tick(Ray ray, float reach, bool place, bool rotate)
        {
            if (rotate && carried.IsFurniture) quarterTurns++;

            var canPlace = false;
            var pose = default(Pose);
            if (carried.IsFurniture)
            {
                if (TryFindFloor(ray, reach, out var floor, out var point))
                {
                    grid.Show(floor, point, cellSize);
                    canPlace = floor.TryGetGridPose(ray, reach, carried.LocalBox, quarterTurns, cellSize, out pose);
                }
                else grid.Hide();
            }
            else if (Physics.Raycast(ray, out var hit, reach) && hit.collider.TryGetComponent<PlaceSurface>(out var surface))
                canPlace = surface.TryGetPose(ray, reach, carried.LocalBox, out pose);

            if (!canPlace)
            {
                preview.Hide();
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

        // 가구를 놓을 바닥을 찾는다. 시선은 다른 기구와 물건을 통과하고, 벽처럼 그 밖의 것에서 멈춘다.
        // 옆 기구를 가리켜도 그 아래 바닥에 대고 밀어 붙일 수 있게 하기 위해서다.
        private bool TryFindFloor(Ray ray, float reach, out PlaceSurface floor, out Vector3 point)
        {
            floor = null;
            point = default;
            var count = Physics.RaycastNonAlloc(ray, hits, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var floorDistance = float.MaxValue;
            var blockDistance = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider.TryGetComponent<PlaceSurface>(out var surface) && surface.IsFloor)
                {
                    if (hit.distance >= floorDistance) continue;
                    floorDistance = hit.distance;
                    floor = surface;
                    point = hit.point;
                }
                else if (CarryRoot(hit.collider.transform) == null) blockDistance = Mathf.Min(blockDistance, hit.distance);
            }
            return floor != null && floorDistance < blockDistance;
        }

        // 원래 자리로 되돌린다.
        public void Cancel() => Drop(carriedPose);

        private void Drop(Pose pose)
        {
            var t = carried.transform;
            t.SetParent(carriedParent, true);
            t.SetPositionAndRotation(pose.position, pose.rotation);

            foreach (var r in hidden) r.forceRenderingOff = false;
            for (var i = 0; i < colliders.Count; i++) colliders[i].enabled = colliderStates[i];
            for (var i = 0; i < riders.Count; i++) riders[i].SetParent(riderParents[i], true);

            hidden.Clear();
            colliders.Clear();
            colliderStates.Clear();
            riders.Clear();
            riderParents.Clear();
            carried = null;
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
