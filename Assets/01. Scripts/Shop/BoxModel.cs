// 크기에 맞춰 골판지 상자 모양(벽, 바닥, 위 날개 둘, 테이프, 취급주의 인쇄)을 만드는 컴포넌트. 크기가 바뀌어도 종이결과 테이프 폭, 인쇄 크기는 그대로다
using System.Collections.Generic;
using UnityEngine;

namespace Dosirak.Shop
{
    public class BoxModel : MonoBehaviour
    {
        [Tooltip("바깥 크기(m). 가로 x, 높이 y, 세로 z. 루트 원점이 바닥 가운데다. 위 날개의 접힌 선은 긴 쪽을 따라간다.")]
        [SerializeField] private Vector3 size = new Vector3(0.35f, 0.2f, 0.55f);
        [Tooltip("골판지 두께(m).")]
        [SerializeField] private float thickness = 0.005f;
        [Tooltip("종이 텍스처 한 장이 덮는 길이(m).")]
        [SerializeField] private float textureMeters = 0.5f;
        [SerializeField] private Material kraft;
        [SerializeField] private Material tape;
        [Tooltip("취급주의 인쇄. 비워 두면 찍지 않는다.")]
        [SerializeField] private Material mark;
        [SerializeField] private float tapeWidth = 0.048f;
        [Tooltip("테이프가 윗면에서 앞뒤 면으로 내려오는 길이(m).")]
        [SerializeField] private float tapeDrop = 0.07f;
        [Tooltip("인쇄 크기(m)와 면 가장자리에서 띄우는 거리(m). 면이 작으면 맞게 줄인다.")]
        [SerializeField] private Vector2 markSize = new Vector2(0.12f, 0.075f);
        [SerializeField] private float markMargin = 0.03f;
        [Tooltip("벽, 바닥, 날개마다 충돌 상자를 붙인다 (열고 안의 봉지를 꺼내는 봉지 상자). 끄면 루트 충돌체 하나만 쓴다.")]
        [SerializeField] private bool partColliders;

        private const float Skin = 0.0006f;
        private Transform frame;
        private Transform leftHinge;
        private Transform rightHinge;
        private readonly List<Mesh> meshes = new List<Mesh>();

        // 위 날개를 여는 경첩. 로컬 Z축이 접힌 선이고, 왼쪽은 +각도, 오른쪽은 -각도로 돌리면 열린다.
        public Transform LeftFlap
        {
            get
            {
                EnsureBuilt();
                return leftHinge;
            }
        }

        public Transform RightFlap
        {
            get
            {
                EnsureBuilt();
                return rightHinge;
            }
        }

        private void Awake() => EnsureBuilt();

        private void EnsureBuilt()
        {
            if (frame == null) Build(size);
        }

        public void Build(Vector3 newSize)
        {
            size = newSize;
            Clear();
            // 접힌 선이 긴 쪽(로컬 z)을 따라가게, 가로가 더 길면 90도 돌려 만든다.
            var turned = size.x > size.z;
            var w = turned ? size.z : size.x;
            var l = turned ? size.x : size.z;
            var h = size.y;
            var t = thickness;
            frame = new GameObject("상자 모양").transform;
            frame.SetParent(transform, false);
            frame.localRotation = turned ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;

            var body = new MeshBuilder(textureMeters);
            var wall = h - t;
            body.Box(0, new Vector3(-w / 2, 0f, -l / 2), new Vector3(w / 2, t, l / 2));
            body.Box(0, new Vector3(-w / 2, t, -l / 2), new Vector3(-w / 2 + t, wall, l / 2));
            body.Box(0, new Vector3(w / 2 - t, t, -l / 2), new Vector3(w / 2, wall, l / 2));
            body.Box(0, new Vector3(-w / 2 + t, t, -l / 2), new Vector3(w / 2 - t, wall, -l / 2 + t));
            body.Box(0, new Vector3(-w / 2 + t, t, l / 2 - t), new Vector3(w / 2 - t, wall, l / 2));
            // 윗면 테이프가 앞뒤 면으로 내려온 부분.
            var drop = Mathf.Min(tapeDrop, h * 0.5f);
            body.Box(1, new Vector3(-tapeWidth / 2, h - drop, -l / 2 - Skin), new Vector3(tapeWidth / 2, h, -l / 2));
            body.Box(1, new Vector3(-tapeWidth / 2, h - drop, l / 2), new Vector3(tapeWidth / 2, h, l / 2 + Skin));
            if (mark != null) AddMarks(body, w, l, h);
            var bodyObject = Part("몸통", frame, Vector3.zero, body, mark != null ? new[] { kraft, tape, mark } : new[] { kraft, tape });
            if (partColliders)
            {
                AddCollider(bodyObject, new Vector3(-w / 2, 0f, -l / 2), new Vector3(w / 2, t, l / 2));
                AddCollider(bodyObject, new Vector3(-w / 2, 0f, -l / 2), new Vector3(-w / 2 + t, wall, l / 2));
                AddCollider(bodyObject, new Vector3(w / 2 - t, 0f, -l / 2), new Vector3(w / 2, wall, l / 2));
                AddCollider(bodyObject, new Vector3(-w / 2, 0f, -l / 2), new Vector3(w / 2, wall, -l / 2 + t));
                AddCollider(bodyObject, new Vector3(-w / 2, 0f, l / 2 - t), new Vector3(w / 2, wall, l / 2));
            }

            // 위 날개 둘. 경첩은 양쪽 벽 위 바깥 모서리에 있고, 날개 끝이 가운데에서 만난다. 날개 좌표는 경첩 기준이다.
            leftHinge = new GameObject("왼날개").transform;
            leftHinge.SetParent(frame, false);
            leftHinge.localPosition = new Vector3(-w / 2, wall, 0f);
            rightHinge = new GameObject("오른날개").transform;
            rightHinge.SetParent(frame, false);
            rightHinge.localPosition = new Vector3(w / 2, wall, 0f);
            var left = new MeshBuilder(textureMeters);
            left.Box(0, new Vector3(0f, 0f, -l / 2), new Vector3(w / 2, t, l / 2));
            left.Box(1, new Vector3(w / 2 - tapeWidth / 2, t, -l / 2 - Skin), new Vector3(w / 2, t + Skin, l / 2 + Skin));
            var right = new MeshBuilder(textureMeters);
            right.Box(0, new Vector3(-w / 2, 0f, -l / 2), new Vector3(0f, t, l / 2));
            right.Box(1, new Vector3(-w / 2, t, -l / 2 - Skin), new Vector3(-w / 2 + tapeWidth / 2, t + Skin, l / 2 + Skin));
            var leftObject = Part("판", leftHinge, Vector3.zero, left, new[] { kraft, tape });
            var rightObject = Part("판", rightHinge, Vector3.zero, right, new[] { kraft, tape });
            if (partColliders)
            {
                AddCollider(leftObject, new Vector3(0f, 0f, -l / 2), new Vector3(w / 2, t, l / 2));
                AddCollider(rightObject, new Vector3(-w / 2, 0f, -l / 2), new Vector3(0f, t, l / 2));
            }
        }

        // 긴 옆면 두 곳의 오른쪽 아래 구석에 취급주의 인쇄를 찍는다.
        private void AddMarks(MeshBuilder body, float w, float l, float h)
        {
            var fit = Mathf.Min(1f, (l - markMargin * 2f) / markSize.x, (h - markMargin * 2f) / markSize.y);
            if (fit <= 0f) return;
            var mw = markSize.x * fit;
            var mh = markSize.y * fit;
            var y0 = markMargin;
            // 오른쪽 면(+x)을 보면 오른쪽이 +z, 왼쪽 면(-x)을 보면 오른쪽이 -z다.
            var zRight = l / 2 - markMargin;
            body.Quad(2, new Vector3(w / 2 + Skin, y0, zRight - mw), new Vector3(0f, 0f, mw), new Vector3(0f, mh, 0f), false);
            body.Quad(2, new Vector3(-w / 2 - Skin, y0, -zRight + mw), new Vector3(0f, 0f, -mw), new Vector3(0f, mh, 0f), true);
        }

        private GameObject Part(string partName, Transform parent, Vector3 localPosition, MeshBuilder builder, Material[] materials)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var mesh = builder.ToMesh(partName, materials.Length);
            meshes.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return go;
        }

        // min, max는 붙일 오브젝트 기준 좌표다.
        private void AddCollider(GameObject target, Vector3 min, Vector3 max)
        {
            var box = target.AddComponent<BoxCollider>();
            box.center = (min + max) * 0.5f;
            box.size = max - min;
        }

        private void Clear()
        {
            if (frame != null) Destroy(frame.gameObject);
            foreach (var m in meshes) Destroy(m);
            meshes.Clear();
        }

        private void OnDestroy()
        {
            foreach (var m in meshes) Destroy(m);
        }

        // 상자 면과 사각형을 모아 서브메시별로 메시를 만든다. UV는 m 단위 좌표를 textureMeters로 나눈 값이라 크기와 상관없이 결이 같다.
        private class MeshBuilder
        {
            private readonly float tile;
            private readonly List<Vector3> verts = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int>[] tris = { new List<int>(), new List<int>(), new List<int>() };

            public MeshBuilder(float tile) => this.tile = tile;

            public void Box(int sub, Vector3 min, Vector3 max)
            {
                var s = max - min;
                Face(sub, new Vector3(min.x, min.y, min.z), new Vector3(s.x, 0, 0), new Vector3(0, s.y, 0), Vector3.back);
                Face(sub, new Vector3(max.x, min.y, max.z), new Vector3(-s.x, 0, 0), new Vector3(0, s.y, 0), Vector3.forward);
                Face(sub, new Vector3(min.x, min.y, max.z), new Vector3(0, 0, -s.z), new Vector3(0, s.y, 0), Vector3.left);
                Face(sub, new Vector3(max.x, min.y, min.z), new Vector3(0, 0, s.z), new Vector3(0, s.y, 0), Vector3.right);
                Face(sub, new Vector3(min.x, max.y, min.z), new Vector3(s.x, 0, 0), new Vector3(0, 0, s.z), Vector3.up);
                Face(sub, new Vector3(min.x, min.y, max.z), new Vector3(s.x, 0, 0), new Vector3(0, 0, -s.z), Vector3.down);
            }

            // corner에서 u, v 방향으로 펼친 면. 바깥(normal)에서 보면 u가 오른쪽, v가 위다. UV는 m 단위로 이어진다.
            private void Face(int sub, Vector3 corner, Vector3 u, Vector3 v, Vector3 normal)
            {
                var i = verts.Count;
                var cu = Vector3.Dot(corner, u.normalized);
                var cv = Vector3.Dot(corner, v.normalized);
                var lu = u.magnitude;
                var lv = v.magnitude;
                Add(corner, normal, new Vector2(cu, cv));
                Add(corner + u, normal, new Vector2(cu + lu, cv));
                Add(corner + u + v, normal, new Vector2(cu + lu, cv + lv));
                Add(corner + v, normal, new Vector2(cu, cv + lv));
                Tri(sub, i, i + 2, i + 1);
                Tri(sub, i, i + 3, i + 2);
            }

            // 인쇄 판. UV가 0~1이고 바깥에서 글씨가 바로 읽힌다.
            public void Quad(int sub, Vector3 corner, Vector3 u, Vector3 v, bool facesLeft)
            {
                var i = verts.Count;
                var n = facesLeft ? Vector3.left : Vector3.right;
                verts.Add(corner); verts.Add(corner + u); verts.Add(corner + u + v); verts.Add(corner + v);
                for (var k = 0; k < 4; k++) normals.Add(n);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
                Tri(sub, i, i + 2, i + 1);
                Tri(sub, i, i + 3, i + 2);
            }

            private void Add(Vector3 p, Vector3 n, Vector2 uvMeters)
            {
                verts.Add(p);
                normals.Add(n);
                uvs.Add(uvMeters / tile);
            }

            private void Tri(int sub, int a, int b, int c)
            {
                tris[sub].Add(a);
                tris[sub].Add(b);
                tris[sub].Add(c);
            }

            public Mesh ToMesh(string meshName, int subCount)
            {
                var mesh = new Mesh { name = meshName };
                mesh.SetVertices(verts);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.subMeshCount = subCount;
                for (var s = 0; s < subCount; s++) mesh.SetTriangles(tris[s], s);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                return mesh;
            }
        }
    }
}
