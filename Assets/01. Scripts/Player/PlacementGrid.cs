// 가구를 드는 동안 시선이 닿은 바닥 주변에 놓는 칸과 같은 기준의 그리드 선을 보여 주는 컴포넌트
using Dosirak.Placement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dosirak.Player
{
    public class PlacementGrid : MonoBehaviour
    {
        [SerializeField] private Color lineColor = new Color(1f, 1f, 1f, 0.5f);
        // 시선이 닿은 점에서 사방으로 보여 줄 칸 수.
        [SerializeField] private int radiusCells = 12;
        // 텍스처 한 칸의 픽셀 수와 선 두께(픽셀).
        [SerializeField] private int texturePixels = 64;
        [SerializeField] private int linePixels = 3;
        // 바닥과 겹쳐 깜빡이지 않도록 띄우는 높이.
        [SerializeField] private float lift = 0.003f;

        private Transform quad;
        private Material material;
        private Texture2D texture;

        public void Show(PlaceSurface surface, Vector3 point, float cell)
        {
            if (quad == null) Build();
            var t = surface.transform;
            var right = t.right;
            var forward = t.forward;
            var corner = surface.TopCorner;
            var offset = point - corner;
            // 칸 경계에 맞춘 시작점. 선이 가구가 놓이는 칸 경계와 겹친다.
            var startU = (Mathf.Floor(Vector3.Dot(offset, right) / cell) - radiusCells) * cell;
            var startV = (Mathf.Floor(Vector3.Dot(offset, forward) / cell) - radiusCells) * cell;
            var cells = radiusCells * 2 + 1;
            var size = cells * cell;

            quad.position = corner + right * (startU + size * 0.5f) + forward * (startV + size * 0.5f) + t.up * lift;
            quad.rotation = Quaternion.LookRotation(forward, t.up) * Quaternion.Euler(90f, 0f, 0f);
            quad.localScale = new Vector3(size, size, 1f);
            material.mainTextureScale = new Vector2(cells, cells);
            quad.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (quad != null) quad.gameObject.SetActive(false);
        }

        private void Build()
        {
            // 밉맵을 쓰면 멀리서 얇은 선이 투명한 칸과 섞여 사라지므로 밉맵 없이 만든다.
            texture = new Texture2D(texturePixels, texturePixels, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[texturePixels * texturePixels];
            var half = linePixels / 2;
            for (var y = 0; y < texturePixels; y++)
            for (var x = 0; x < texturePixels; x++)
            {
                // 칸 경계(0 픽셀)를 가운데로 선을 그린다. 반복되면 이웃 칸의 선과 이어진다.
                var onLine = x < linePixels - half || x >= texturePixels - half || y < linePixels - half || y >= texturePixels - half;
                pixels[y * texturePixels + x] = onLine ? (Color32)Color.white : new Color32(255, 255, 255, 0);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);

            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("DepthOnly", false);
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.mainTexture = texture;
            material.color = lineColor;

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "가구 배치 그리드";
            // 같은 프레임의 시선 레이캐스트에 맞지 않도록 바로 지운다.
            DestroyImmediate(go.GetComponent<Collider>());
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            quad = go.transform;
        }

        private void OnDestroy()
        {
            if (quad != null) Destroy(quad.gameObject);
            if (material != null) Destroy(material);
            if (texture != null) Destroy(texture);
        }
    }
}
