// 물건을 내려놓을 수 있는 면. 같은 오브젝트의 BoxCollider 윗면을 놓는 범위로 쓰고, 놓을 자리를 계산한다
using UnityEngine;

namespace Dosirak.Placement
{
    [RequireComponent(typeof(BoxCollider))]
    public class PlaceSurface : MonoBehaviour
    {
        // 겹침 검사에서 면에 딱 붙은 물건까지 겹친다고 보지 않도록 줄이는 여유.
        [SerializeField] private float overlapMargin = 0.002f;
        // 벽이나 다른 물건에 겹칠 때 옆으로 밀어내기를 반복하는 최대 횟수.
        [SerializeField] private int pushIterations = 4;
        // 켜져 있으면 가구를 놓을 수 있는 바닥이다.
        [SerializeField] private bool isFloor;

        private BoxCollider box;
        private BoxCollider probe;
        private readonly Collider[] overlaps = new Collider[8];

        public bool IsFloor => isFloor;

        // 윗면의 최소 모서리(면 기준 왼쪽 뒤). 그리드 칸의 기준점이다.
        public Vector3 TopCorner
        {
            get
            {
                var t = transform;
                return t.TransformPoint(box.center + new Vector3(-box.size.x, box.size.y, -box.size.z) * 0.5f);
            }
        }

        private void Awake() => box = GetComponent<BoxCollider>();

        private void OnDestroy()
        {
            if (probe != null) Destroy(probe.gameObject);
        }

        // 시선이 가리키는 곳에 물건을 놓을 자리. 미리보기와 실제 내려놓기가 모두 이 결과를 쓴다.
        // 시선이 면에 닿은 점이 물건 바닥 중심이 된다. 면 끝에서는 물건이 면 밖으로 걸쳐도 된다.
        // 벽이나 다른 물건과 겹치면 옆으로 밀어 딱 붙인다. 밀린 바닥 중심이 면 밖이면 놓지 못한다.
        // itemBox는 물건 루트 기준 충돌 상자다. pose는 물건 루트가 놓일 위치와 회전이다.
        public bool TryGetPose(Ray ray, float maxDistance, Bounds itemBox, out Pose pose)
        {
            pose = default;
            var t = transform;
            var up = t.up;
            var forward = t.forward;
            var top = t.TransformPoint(box.center + Vector3.up * (box.size.y * 0.5f));

            if (!new Plane(up, top).Raycast(ray, out var distance) || distance > maxDistance) return false;
            var point = ray.GetPoint(distance);
            if (!IsOnTop(point, top)) return false;

            var rotation = Quaternion.LookRotation(forward, up);
            var bottomCenter = new Vector3(itemBox.center.x, itemBox.min.y, itemBox.center.z);
            var position = point - rotation * bottomCenter;

            if (!PushOut(ref position, rotation, itemBox, Physics.DefaultRaycastLayers)) return false;
            if (!IsOnTop(position + rotation * bottomCenter, top)) return false;
            pose = new Pose(position, rotation);
            return true;
        }

        // 가구를 놓을 자리. 시선이 닿은 점 근처에서, 가구 바닥 윤곽의 모서리를 TopCorner 기준 cell 칸에 맞춘다.
        // quarterTurns는 면 방향 기준 90도 회전 횟수다. 다른 충돌체(플레이어 포함)와 겹치면 밀어 붙이고, 그래도 겹치면 놓지 못한다.
        public bool TryGetGridPose(Ray ray, float maxDistance, Bounds itemBox, int quarterTurns, float cell, out Pose pose)
        {
            pose = default;
            var t = transform;
            var up = t.up;
            var right = t.right;
            var forward = t.forward;
            var top = t.TransformPoint(box.center + Vector3.up * (box.size.y * 0.5f));
            if (!new Plane(up, top).Raycast(ray, out var distance) || distance > maxDistance) return false;
            var point = ray.GetPoint(distance);
            if (!IsOnTop(point, top)) return false;

            var turns = ((quarterTurns % 4) + 4) % 4;
            var rotation = Quaternion.LookRotation(forward, up) * Quaternion.Euler(0f, 90f * turns, 0f);
            var halfU = turns % 2 == 0 ? itemBox.extents.x : itemBox.extents.z;
            var halfV = turns % 2 == 0 ? itemBox.extents.z : itemBox.extents.x;
            var scale = t.lossyScale;
            var width = box.size.x * Mathf.Abs(scale.x);
            var depth = box.size.z * Mathf.Abs(scale.z);
            if (halfU * 2f > width || halfV * 2f > depth) return false;

            var corner = TopCorner;
            var offset = point - corner;
            var minU = Mathf.Clamp(Mathf.Round((Vector3.Dot(offset, right) - halfU) / cell) * cell, 0f, width - halfU * 2f);
            var minV = Mathf.Clamp(Mathf.Round((Vector3.Dot(offset, forward) - halfV) / cell) * cell, 0f, depth - halfV * 2f);
            var bottomCenter = new Vector3(itemBox.center.x, itemBox.min.y, itemBox.center.z);
            var position = corner + right * (minU + halfU) + forward * (minV + halfV) - rotation * bottomCenter;

            // 벽이나 다른 기구에 겹치면 밀어 붙인다. 밀린 방향은 칸에 다시 맞추지 않고 딱 붙은 자리를 쓴다.
            // 폭이 10cm 단위가 아닌 기구도 벽에 틈 없이 붙고, 밀리지 않은 방향은 칸에 맞은 채로 남는다.
            if (!PushOut(ref position, rotation, itemBox, ~0)) return false;
            if (Overlaps(position, rotation, itemBox, ~0)) return false;

            pose = new Pose(position, rotation);
            return true;
        }

        // 다른 충돌체와 겹치면 면을 따라 옆으로 밀어 딱 붙인다. 풀 수 없으면 false.
        private bool PushOut(ref Vector3 position, Quaternion rotation, Bounds itemBox, int mask)
        {
            var up = transform.up;
            var probeBox = Probe();
            probeBox.center = itemBox.center + Vector3.up * overlapMargin;
            probeBox.size = itemBox.size - Vector3.one * (overlapMargin * 2f);

            for (var step = 0; step <= pushIterations; step++)
            {
                var count = Physics.OverlapBoxNonAlloc(position + rotation * probeBox.center, probeBox.size * 0.5f, overlaps, rotation, mask, QueryTriggerInteraction.Ignore);
                var blocked = false;
                for (var i = 0; i < count; i++)
                {
                    var other = overlaps[i];
                    if (other == box) continue;
                    if (step == pushIterations) return false;
                    if (!Physics.ComputePenetration(probeBox, position, rotation, other, other.transform.position, other.transform.rotation, out var direction, out var depth)) continue;
                    // 위아래로만 빠져나갈 수 있는 겹침(물건 위에 걸린 선반 등)은 옆으로 밀어 풀 수 없다.
                    var side = direction - up * Vector3.Dot(direction, up);
                    if (side.sqrMagnitude < 0.25f) return false;
                    // 검사 상자를 여유만큼 줄였으므로, 그만큼 더 밀어야 실제 상자가 딱 붙는다.
                    position += side.normalized * (depth / side.magnitude + overlapMargin);
                    blocked = true;
                }
                if (!blocked) return true;
            }
            return true;
        }

        private bool Overlaps(Vector3 position, Quaternion rotation, Bounds itemBox, int mask)
        {
            var center = position + rotation * itemBox.center + transform.up * overlapMargin;
            var half = itemBox.extents - Vector3.one * overlapMargin;
            var count = Physics.OverlapBoxNonAlloc(center, half, overlaps, rotation, mask, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
                if (overlaps[i] != box) return true;
            return false;
        }

        private bool IsOnTop(Vector3 point, Vector3 top)
        {
            var t = transform;
            var scale = t.lossyScale;
            var offset = point - top;
            return Mathf.Abs(Vector3.Dot(offset, t.right)) <= box.size.x * Mathf.Abs(scale.x) * 0.5f
                && Mathf.Abs(Vector3.Dot(offset, t.forward)) <= box.size.z * Mathf.Abs(scale.z) * 0.5f;
        }

        // 겹침 깊이 계산(ComputePenetration)은 켜진 충돌체가 있어야 해서, 시선에 맞지 않는 층의 트리거 상자를 따로 둔다.
        private BoxCollider Probe()
        {
            if (probe != null) return probe;
            var go = new GameObject("놓기 겹침 검사") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            probe = go.AddComponent<BoxCollider>();
            probe.isTrigger = true;
            return probe;
        }
    }
}
