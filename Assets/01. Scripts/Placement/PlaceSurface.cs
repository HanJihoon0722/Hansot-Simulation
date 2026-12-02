// 물건을 내려놓을 수 있는 면. 같은 오브젝트의 BoxCollider 윗면을 놓는 범위로 쓰고, 놓을 자리를 계산한다
using UnityEngine;

namespace Dosirak.Placement
{
    [RequireComponent(typeof(BoxCollider))]
    public class PlaceSurface : MonoBehaviour
    {
        // 겹침 검사에서 면에 딱 붙은 물건까지 겹친다고 보지 않도록 줄이는 여유.
        [SerializeField] private float overlapMargin = 0.002f;

        private BoxCollider box;
        private readonly Collider[] overlaps = new Collider[8];

        private void Awake() => box = GetComponent<BoxCollider>();

        // 시선이 가리키는 곳에 물건을 놓을 자리. 미리보기와 실제 내려놓기가 모두 이 결과를 쓴다.
        // itemBox는 물건 루트 기준 충돌 상자다. pose는 물건 루트가 놓일 위치와 회전이다.
        public bool TryGetPose(Ray ray, float maxDistance, Bounds itemBox, out Pose pose)
        {
            pose = default;
            var t = transform;
            var up = t.up;
            var right = t.right;
            var forward = t.forward;
            var scale = t.lossyScale;
            var top = t.TransformPoint(box.center + Vector3.up * (box.size.y * 0.5f));

            if (!new Plane(up, top).Raycast(ray, out var distance) || distance > maxDistance) return false;
            var offset = ray.GetPoint(distance) - top;
            var halfX = box.size.x * Mathf.Abs(scale.x) * 0.5f;
            var halfZ = box.size.z * Mathf.Abs(scale.z) * 0.5f;
            var u = Vector3.Dot(offset, right);
            var v = Vector3.Dot(offset, forward);
            if (Mathf.Abs(u) > halfX || Mathf.Abs(v) > halfZ) return false;

            // 물건이 면 밖으로 나가지 않게 안쪽으로 당긴다. 면보다 큰 물건은 그 방향 가운데에 놓는다.
            u = Fit(u, halfX - itemBox.extents.x);
            v = Fit(v, halfZ - itemBox.extents.z);

            var rotation = Quaternion.LookRotation(forward, up);
            var bottomCenter = new Vector3(itemBox.center.x, itemBox.min.y, itemBox.center.z);
            var position = top + right * u + forward * v - rotation * bottomCenter;

            var center = position + rotation * itemBox.center + up * overlapMargin;
            var half = itemBox.extents - Vector3.one * overlapMargin;
            var count = Physics.OverlapBoxNonAlloc(center, half, overlaps, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
                if (overlaps[i] != box) return false;

            pose = new Pose(position, rotation);
            return true;
        }

        private static float Fit(float value, float limit) => limit < 0f ? 0f : Mathf.Clamp(value, -limit, limit);
    }
}
