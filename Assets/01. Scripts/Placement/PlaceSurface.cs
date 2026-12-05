// 물건을 내려놓을 수 있는 면. 같은 오브젝트의 BoxCollider 윗면(벽은 옆면)을 놓는 범위로 쓰고, 놓을 자리를 계산한다
using UnityEngine;
using UnityEngine.Serialization;

namespace Dosirak.Placement
{
    public enum SurfaceKind
    {
        // 기구나 선반의 윗면. 물건과 조리 기구를 놓는다.
        Top,
        // 바닥. 물건과 조리 기구에 더해 가구, 바닥 장식, 깔개를 그리드로 놓는다.
        Floor,
        // 벽. 벽 장식을 BoxCollider의 옆면에 그리드로 붙인다.
        Wall,
    }

    // 그리드를 놓는 면 하나. Corner에서 U, V 방향으로 Width, Height만큼 펼쳐지고 Normal 쪽을 본다.
    public struct SurfaceFace
    {
        public Vector3 Corner;
        public Vector3 U;
        public Vector3 V;
        public Vector3 Normal;
        public float Width;
        public float Height;
    }

    [RequireComponent(typeof(BoxCollider))]
    public class PlaceSurface : MonoBehaviour
    {
        // 겹침 검사에서 면에 딱 붙은 물건까지 겹친다고 보지 않도록 줄이는 여유.
        [SerializeField] private float overlapMargin = 0.002f;
        // 벽이나 다른 물건에 겹칠 때 옆으로 밀어내기를 반복하는 최대 횟수.
        [SerializeField] private int pushIterations = 4;
        // 예전 bool isFloor(0, 1)가 그대로 Top, Floor로 읽힌다.
        [FormerlySerializedAs("isFloor")]
        [SerializeField] private SurfaceKind kind = SurfaceKind.Top;

        private BoxCollider box;
        private BoxCollider probe;
        private readonly Collider[] overlaps = new Collider[8];

        public SurfaceKind Kind => kind;
        public bool IsFloor => kind == SurfaceKind.Floor;

        // 윗면의 최소 모서리(면 기준 왼쪽 뒤). 그리드 칸의 기준점이다.
        public Vector3 TopCorner
        {
            get
            {
                var t = transform;
                return t.TransformPoint(box.center + new Vector3(-box.size.x, box.size.y, -box.size.z) * 0.5f);
            }
        }

        // 윗면 전체. 바닥 그리드 표시에 쓴다.
        public SurfaceFace TopFace
        {
            get
            {
                var t = transform;
                var scale = t.lossyScale;
                return new SurfaceFace
                {
                    Corner = TopCorner, U = t.right, V = t.forward, Normal = t.up,
                    Width = box.size.x * Mathf.Abs(scale.x), Height = box.size.z * Mathf.Abs(scale.z),
                };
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
        // 이 파일의 TryGet들은 겹쳐서 놓지 못할 때도 마지막 자리를 pose에 넣는다(빨간 미리보기용). 자리를 계산하지 못했으면 pose는 기본값이다.
        // itemBox는 물건 루트 기준 충돌 상자다. pose는 물건 루트가 놓일 위치와 회전이다. yaw는 면 방향에서 더 돌리는 각도(도)다.
        public bool TryGetPose(Ray ray, float maxDistance, Bounds itemBox, out Pose pose, float yaw = 0f) =>
            TryGetPose(ray, maxDistance, itemBox, Quaternion.LookRotation(transform.forward, transform.up) * Quaternion.Euler(0f, yaw, 0f),
                new Vector3(itemBox.center.x, itemBox.min.y, itemBox.center.z), out pose);

        // 조리 기구처럼 돌려서 놓는 것. rotation은 놓일 방향이다. 시선이 닿은 점에 충돌 상자 중심 대신 루트 원점(모델 바닥 중앙)을 놓아,
        // 돌려도 모델 몸통이 제자리에서 돈다. 손잡이 등으로 충돌 상자가 한쪽으로 치우친 모델도 흔들리지 않는다.
        public bool TryGetPose(Ray ray, float maxDistance, Bounds itemBox, Quaternion rotation, out Pose pose) =>
            TryGetPose(ray, maxDistance, itemBox, rotation, new Vector3(0f, itemBox.min.y, 0f), out pose);

        // pivot은 시선이 닿은 점에 놓을 물건 기준 점이다.
        private bool TryGetPose(Ray ray, float maxDistance, Bounds itemBox, Quaternion rotation, Vector3 pivot, out Pose pose)
        {
            pose = default;
            if (kind == SurfaceKind.Wall) return false;
            var t = transform;
            var top = t.TransformPoint(box.center + Vector3.up * (box.size.y * 0.5f));

            if (!new Plane(t.up, top).Raycast(ray, out var distance) || distance > maxDistance) return false;
            var point = ray.GetPoint(distance);
            if (!IsOnTop(point, top)) return false;

            var position = point - rotation * pivot;

            var pushed = PushOut(ref position, rotation, itemBox, Physics.DefaultRaycastLayers, t.up, Vector3.up, false);
            pose = new Pose(position, rotation);
            return pushed && IsOnTop(position + rotation * pivot, top);
        }

        // 가구를 놓을 자리. 시선이 닿은 점 근처에서, 가구 바닥 윤곽의 모서리를 TopCorner 기준 cell 칸에 맞춘다. cell이 0이면 칸에 맞추지 않는다.
        // yaw는 면의 위 방향을 축으로 한 월드 기준 회전 각도(도)다. 비스듬히 돌린 가구는 돌아간 바닥 윤곽을 감싸는 사각형을 칸에 맞춘다. 다른 충돌체(플레이어 포함)와 겹치면 밀어 붙이고, 그래도 겹치면 놓지 못한다.
        // rugsOnly가 켜져 있으면(깔개를 놓을 때) 다른 깔개하고만 겹침을 검사한다. 깔개는 트리거라 다른 가구의 검사에는 잡히지 않는다.
        public bool TryGetGridPose(Ray ray, float maxDistance, Bounds itemBox, float yaw, float cell, bool rugsOnly, out Pose pose)
        {
            pose = default;
            if (kind == SurfaceKind.Wall) return false;
            var t = transform;
            var up = t.up;
            var right = t.right;
            var forward = t.forward;
            var top = t.TransformPoint(box.center + Vector3.up * (box.size.y * 0.5f));
            if (!new Plane(up, top).Raycast(ray, out var distance) || distance > maxDistance) return false;
            var point = ray.GetPoint(distance);
            if (!IsOnTop(point, top)) return false;

            var rotation = Quaternion.AngleAxis(yaw, up) * Quaternion.FromToRotation(Vector3.up, up);
            var itemRight = rotation * Vector3.right;
            var itemForward = rotation * Vector3.forward;
            var halfU = Mathf.Abs(Vector3.Dot(itemRight, right)) * itemBox.extents.x + Mathf.Abs(Vector3.Dot(itemForward, right)) * itemBox.extents.z;
            var halfV = Mathf.Abs(Vector3.Dot(itemRight, forward)) * itemBox.extents.x + Mathf.Abs(Vector3.Dot(itemForward, forward)) * itemBox.extents.z;
            var scale = t.lossyScale;
            var width = box.size.x * Mathf.Abs(scale.x);
            var depth = box.size.z * Mathf.Abs(scale.z);
            if (halfU * 2f > width || halfV * 2f > depth) return false;

            var corner = TopCorner;
            var offset = point - corner;
            var minU = Mathf.Clamp(Snap(Vector3.Dot(offset, right) - halfU, cell), 0f, width - halfU * 2f);
            var minV = Mathf.Clamp(Snap(Vector3.Dot(offset, forward) - halfV, cell), 0f, depth - halfV * 2f);
            var bottomCenter = new Vector3(itemBox.center.x, itemBox.min.y, itemBox.center.z);
            var position = corner + right * (minU + halfU) + forward * (minV + halfV) - rotation * bottomCenter;

            // 벽이나 다른 기구에 겹치면 밀어 붙인다. 밀린 방향은 칸에 다시 맞추지 않고 딱 붙은 자리를 쓴다.
            // 폭이 10cm 단위가 아닌 기구도 벽에 틈 없이 붙고, 밀리지 않은 방향은 칸에 맞은 채로 남는다.
            var pushed = PushOut(ref position, rotation, itemBox, ~0, up, Vector3.up, rugsOnly);
            pose = new Pose(position, rotation);
            return pushed && !Overlaps(position, rotation, itemBox, ~0, Vector3.up, rugsOnly);
        }

        // 시선이 닿은 벽 옆면. normal은 레이캐스트가 맞은 면의 법선이다. 윗면이나 아랫면이면 false.
        public bool TryGetWallFace(Vector3 normal, out SurfaceFace face)
        {
            face = default;
            if (kind != SurfaceKind.Wall) return false;
            var t = transform;
            var scale = t.lossyScale;
            var size = Vector3.Scale(box.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            var alongX = Vector3.Dot(normal, t.right);
            var alongZ = Vector3.Dot(normal, t.forward);
            float depth, width;
            Vector3 outward;
            if (Mathf.Abs(alongX) > 0.9f) { outward = t.right * Mathf.Sign(alongX); depth = size.x; width = size.z; }
            else if (Mathf.Abs(alongZ) > 0.9f) { outward = t.forward * Mathf.Sign(alongZ); depth = size.z; width = size.x; }
            else return false;

            var up = t.up;
            // 벽 장식의 오른쪽(회전의 X축)과 같은 방향이다.
            var u = Vector3.Cross(up, outward);
            var center = t.TransformPoint(box.center) + outward * (depth * 0.5f);
            face = new SurfaceFace
            {
                Corner = center - u * (width * 0.5f) - up * (size.y * 0.5f),
                U = u, V = up, Normal = outward, Width = width, Height = size.y,
            };
            return true;
        }

        // 벽 장식을 놓을 자리. 장식의 뒷면(LocalBox의 -Z면)이 벽에 닿고 앞(+Z)이 벽 바깥을 본다.
        // 시선이 닿은 점 근처에서 장식 윤곽의 모서리를 face.Corner 기준 cell 칸에 맞춘다. 벽을 따라서만 밀어 붙인다.
        public bool TryGetWallPose(SurfaceFace face, Vector3 point, Bounds itemBox, float cell, out Pose pose)
        {
            pose = default;
            var halfU = itemBox.extents.x;
            var halfV = itemBox.extents.y;
            if (halfU * 2f > face.Width || halfV * 2f > face.Height) return false;

            var rotation = Quaternion.LookRotation(face.Normal, face.V);
            var offset = point - face.Corner;
            var minU = Mathf.Clamp(Snap(Vector3.Dot(offset, face.U) - halfU, cell), 0f, face.Width - halfU * 2f);
            var minV = Mathf.Clamp(Snap(Vector3.Dot(offset, face.V) - halfV, cell), 0f, face.Height - halfV * 2f);
            var back = new Vector3(itemBox.center.x, itemBox.center.y, itemBox.min.z);
            var position = face.Corner + face.U * (minU + halfU) + face.V * (minV + halfV) - rotation * back;

            var pushed = PushOut(ref position, rotation, itemBox, ~0, face.Normal, Vector3.forward, false);
            pose = new Pose(position, rotation);
            if (!pushed || Overlaps(position, rotation, itemBox, ~0, Vector3.forward, false)) return false;
            // 밀려서 벽 끝(문, 창구 자리) 밖으로 나가면 놓지 못한다.
            var u = Vector3.Dot(position + rotation * back - face.Corner, face.U);
            return u >= halfU - overlapMargin && u <= face.Width - halfU + overlapMargin;
        }

        // 다른 충돌체와 겹치면 면을 따라 옆으로 밀어 딱 붙인다. 풀 수 없으면 false.
        // up은 면의 법선(이 방향으로는 밀지 않는다), lift는 면에 딱 붙은 것을 겹침으로 보지 않도록 띄우는 물건 기준 방향이다.
        private bool PushOut(ref Vector3 position, Quaternion rotation, Bounds itemBox, int mask, Vector3 up, Vector3 lift, bool rugsOnly)
        {
            var probeBox = Probe();
            probeBox.center = itemBox.center + lift * overlapMargin;
            probeBox.size = itemBox.size - Vector3.one * (overlapMargin * 2f);

            for (var step = 0; step <= pushIterations; step++)
            {
                var count = Physics.OverlapBoxNonAlloc(position + rotation * probeBox.center, probeBox.size * 0.5f, overlaps, rotation, mask, Triggers(rugsOnly));
                var blocked = false;
                for (var i = 0; i < count; i++)
                {
                    var other = overlaps[i];
                    if (Skip(other, rugsOnly)) continue;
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

        private bool Overlaps(Vector3 position, Quaternion rotation, Bounds itemBox, int mask, Vector3 lift, bool rugsOnly)
        {
            var center = position + rotation * (itemBox.center + lift * overlapMargin);
            var half = itemBox.extents - Vector3.one * overlapMargin;
            var count = Physics.OverlapBoxNonAlloc(center, half, overlaps, rotation, mask, Triggers(rugsOnly));
            for (var i = 0; i < count; i++)
                if (!Skip(overlaps[i], rugsOnly)) return true;
            return false;
        }

        // cell 칸에 맞춘다. cell이 0이면(그리드 끔) 그대로 둔다.
        private static float Snap(float value, float cell) => cell > 0f ? Mathf.Round(value / cell) * cell : value;

        private static QueryTriggerInteraction Triggers(bool rugsOnly) => rugsOnly ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore;

        // 겹침 검사에서 빼는 충돌체. 이 면 자신, 깔개끼리 검사할 때는 깔개가 아닌 것.
        private bool Skip(Collider other, bool rugsOnly)
        {
            if (other == box) return true;
            if (!rugsOnly) return false;
            var movable = other.GetComponentInParent<Movable>();
            return !other.isTrigger || movable == null || movable.Kind != MoveKind.Rug;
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
