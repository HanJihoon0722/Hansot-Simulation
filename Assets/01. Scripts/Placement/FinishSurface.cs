// 바닥재나 벽지를 바를 수 있는 바닥과 벽 상자. 면마다 머티리얼 슬롯이 나뉜 상자 메시(SM_Shell_FaceCube)를 쓴다
using Dosirak.Data;
using UnityEngine;

namespace Dosirak.Placement
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider))]
    public class FinishSurface : MonoBehaviour
    {
        // 상자 메시의 서브메시(머티리얼 슬롯) 순서. +X, -X, +Y, -Y, +Z, -Z.
        private static readonly Vector3[] FaceAxes =
        {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back,
        };

        [SerializeField] private FinishTarget target;

        private MeshRenderer meshRenderer;
        private BoxCollider box;

        public FinishTarget Target => target;
        public int FaceCount => FaceAxes.Length;

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            box = GetComponent<BoxCollider>();
        }

        // 바를 수 있는 면인지. 바닥은 윗면만, 벽은 옆면(앞뒤좌우)만 바른다.
        public bool CanFinish(int face) => target == FinishTarget.Floor ? face == 2 : face != 2 && face != 3;

        // 시선이 맞은 면의 법선으로 면 번호를 찾는다. 바를 수 없는 면이면 false.
        public bool TryGetFace(Vector3 worldNormal, out int face)
        {
            var local = Quaternion.Inverse(transform.rotation) * worldNormal;
            for (face = 0; face < FaceAxes.Length; face++)
                if (Vector3.Dot(local, FaceAxes[face]) > 0.9f) return CanFinish(face);
            return false;
        }

        // 면이 놓인 평면(바깥을 보는 법선, 면 위의 한 점).
        public void GetFacePlane(int face, out Vector3 normal, out Vector3 point)
        {
            normal = (transform.rotation * FaceAxes[face]).normalized;
            point = transform.TransformPoint(box.center + Vector3.Scale(FaceAxes[face], box.size) * 0.5f);
        }

        public Material GetFaceMaterial(int face) => meshRenderer.sharedMaterials[face];

        public void SetFaceMaterial(int face, Material material)
        {
            var materials = meshRenderer.sharedMaterials;
            materials[face] = material;
            meshRenderer.sharedMaterials = materials;
        }

        // 면을 덮는 사각형(가운데, 크기). 회전은 Unity 기본 Quad(앞면이 -Z)를 면 바깥으로 향하게 하는 값이다.
        // 벽은 세로가 위를 향하고, 바닥은 상자의 앞뒤(Z) 방향이 세로다.
        public void GetFaceRect(int face, out Vector3 center, out Quaternion rotation, out Vector2 size)
        {
            GetFacePlane(face, out var normal, out center);
            var axis = face / 2;
            var a = (axis + 1) % 3;
            var b = (axis + 2) % 3;
            var va = transform.TransformVector(Axis(a) * box.size[a]);
            var vb = transform.TransformVector(Axis(b) * box.size[b]);
            var aIsUp = axis == 1 ? a == 2 : Mathf.Abs(va.y) > Mathf.Abs(vb.y);
            var up = aIsUp ? va : vb;
            var side = aIsUp ? vb : va;
            rotation = Quaternion.LookRotation(-normal, up.normalized);
            size = new Vector2(side.magnitude, up.magnitude);
        }

        private static Vector3 Axis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
    }
}
