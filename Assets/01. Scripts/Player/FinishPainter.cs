// 바닥재나 벽지 묶음을 든 동안 바를 면 전체를 반투명으로 미리 보여 주고, 바르면 잠깐 반짝여 바뀐 면을 알려 주는 컴포넌트
using System.Collections.Generic;
using Dosirak.Data;
using Dosirak.Placement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dosirak.Player
{
    public class FinishPainter : MonoBehaviour
    {
        // 미리보기는 거의 투명(previewAlphaMin)과 반투명(previewAlpha) 사이를 pulseSeconds 주기로 오가며 깜빡인다.
        [SerializeField, Range(0f, 1f)] private float previewAlpha = 0.85f;
        [SerializeField, Range(0f, 1f)] private float previewAlphaMin = 0.1f;
        [SerializeField] private float pulseSeconds = 1f;
        [SerializeField] private Color flashColor = new Color(1f, 1f, 1f, 0.6f);
        [SerializeField] private float flashSeconds = 0.5f;
        // 같은 면으로 묶는 평면 거리 오차(m). 문과 창구로 나뉜 벽 조각도 같은 평면이면 한 면이다.
        [SerializeField] private float planeTolerance = 0.01f;
        // 미리보기와 반짝임 판을 원래 면에서 띄우는 거리(m). 같은 깊이면 원래 면에 가려진다.
        [SerializeField] private float drawOffset = 0.003f;

        private struct Face
        {
            public FinishSurface Surface;
            public int Index;
        }

        private readonly List<Face> group = new List<Face>();
        private readonly List<FinishSurface> surfaces = new List<FinishSurface>();
        // 면마다 하나씩 띄우는 얇은 판. 미리보기용과 반짝임용을 따로 둔다.
        private readonly List<MeshRenderer> previewQuads = new List<MeshRenderer>();
        private readonly List<MeshRenderer> flashQuads = new List<MeshRenderer>();
        private Transform quadRoot;
        private Mesh quadMesh;
        private Material preview;
        private Material previewSource;
        private Material flash;
        private float flashTimer;
        private int previewFrame = -1;

        // 시선이 닿은 면과 같은 평면에 있는 면을 모두 찾아 이번 프레임에 반투명으로 보여 준다. 바를 수 있으면 true.
        public bool Preview(Ray ray, float reach, FinishData finish)
        {
            group.Clear();
            if (!Physics.Raycast(ray, out var hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            if (!hit.collider.TryGetComponent<FinishSurface>(out var surface) || surface.Target != finish.Target) return false;
            if (!surface.TryGetFace(hit.normal, out var face)) return false;

            Collect(surface, face);
            // 이미 같은 재질이면 바를 것이 없다.
            if (group.TrueForAll(f => f.Surface.GetFaceMaterial(f.Index) == finish.Material))
            {
                group.Clear();
                return false;
            }
            var material = PreviewMaterial(finish.Material);
            var color = material.GetColor("_BaseColor");
            var wave = 0.5f - 0.5f * Mathf.Cos(Time.time * 2f * Mathf.PI / pulseSeconds);
            color.a = Mathf.Lerp(previewAlphaMin, previewAlpha, wave);
            material.SetColor("_BaseColor", color);
            ShowQuads(previewQuads, material);
            previewFrame = Time.frameCount;
            return true;
        }

        // 마지막 Preview가 찾은 면 전체에 바르고, 그 면을 잠깐 반짝인다.
        public void Apply(FinishData finish)
        {
            foreach (var f in group) f.Surface.SetFaceMaterial(f.Index, finish.Material);
            if (flash == null) flash = FlashMaterial();
            ShowQuads(flashQuads, flash);
            flashTimer = flashSeconds;
        }

        private void LateUpdate()
        {
            // 이번 프레임에 미리보기를 부르지 않았으면 숨긴다.
            if (previewFrame != Time.frameCount) HideQuads(previewQuads);

            if (flashTimer <= 0f) return;
            flashTimer -= Time.deltaTime;
            var color = flashColor;
            color.a *= Mathf.Clamp01(flashTimer / flashSeconds);
            flash.SetColor("_BaseColor", color);
            if (flashTimer <= 0f) HideQuads(flashQuads);
        }

        // 기준 면과 법선이 같고 같은 평면에 있는 면을 모두 모은다.
        private void Collect(FinishSurface surface, int face)
        {
            // 처음이거나 새로 생긴 면(가벽 등)이 맞으면 다시 찾는다.
            surfaces.RemoveAll(s => s == null);
            if (!surfaces.Contains(surface))
            {
                surfaces.Clear();
                surfaces.AddRange(FindObjectsByType<FinishSurface>());
            }

            surface.GetFacePlane(face, out var normal, out var point);
            foreach (var s in surfaces)
            {
                if (s.Target != surface.Target) continue;
                for (var i = 0; i < s.FaceCount; i++)
                {
                    if (!s.CanFinish(i)) continue;
                    s.GetFacePlane(i, out var n, out var p);
                    if (Vector3.Dot(n, normal) > 0.99f && Mathf.Abs(Vector3.Dot(p - point, normal)) < planeTolerance)
                        group.Add(new Face { Surface = s, Index = i });
                }
            }
        }

        // group의 면마다 판을 하나씩 맞춰 놓고, 남는 판은 숨긴다.
        private void ShowQuads(List<MeshRenderer> pool, Material material)
        {
            for (var i = 0; i < group.Count; i++)
            {
                if (i == pool.Count) pool.Add(CreateQuad());
                var quad = pool[i];
                group[i].Surface.GetFaceRect(group[i].Index, out var center, out var rotation, out var size);
                quad.transform.SetPositionAndRotation(center + rotation * Vector3.back * drawOffset, rotation);
                quad.transform.localScale = new Vector3(size.x, size.y, 1f);
                quad.sharedMaterial = material;
                quad.enabled = true;
            }
            for (var i = group.Count; i < pool.Count; i++) pool[i].enabled = false;
        }

        private static void HideQuads(List<MeshRenderer> pool)
        {
            foreach (var quad in pool) quad.enabled = false;
        }

        private MeshRenderer CreateQuad()
        {
            if (quadRoot == null) quadRoot = new GameObject("바닥재 벽지 미리보기").transform;
            if (quadMesh == null) quadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var go = new GameObject("면");
            go.transform.SetParent(quadRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = quadMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        private Material PreviewMaterial(Material source)
        {
            if (preview != null && previewSource == source) return preview;
            if (preview != null) Destroy(preview);
            preview = PlacementPreview.MakeTransparent(source, previewAlpha);
            previewSource = source;
            return preview;
        }

        private static Material FlashMaterial()
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        private void OnDestroy()
        {
            if (quadRoot != null) Destroy(quadRoot.gameObject);
            if (preview != null) Destroy(preview);
            if (flash != null) Destroy(flash);
        }
    }
}
