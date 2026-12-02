// 내려놓을 자리에 든 물건의 모양과 색을 그대로 복제해 반투명하게 미리 보여 주는 컴포넌트
using System.Collections.Generic;
using Dosirak.Cooking;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dosirak.Player
{
    public class PlacementPreview : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float alpha = 0.35f;

        private Transform root;
        private Item source;
        private int sourceRendererCount;
        private readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        private readonly List<Material> materials = new List<Material>();

        public void Show(Item item, Pose pose)
        {
            if (root == null) root = new GameObject("내려놓기 미리보기").transform;
            CollectVisibleRenderers(item);
            // 든 물건이 바뀌거나 봉지 안 내용물처럼 보이는 렌더러 수가 바뀌면 다시 만든다.
            if (item != source || renderers.Count != sourceRendererCount) Rebuild(item);
            root.SetPositionAndRotation(pose.position, pose.rotation);
            root.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (root != null) root.gameObject.SetActive(false);
        }

        private void CollectVisibleRenderers(Item item)
        {
            item.GetComponentsInChildren(false, renderers);
            renderers.RemoveAll(r => !r.enabled);
        }

        private void Rebuild(Item item)
        {
            Clear();
            var itemTransform = item.transform;
            var itemScale = itemTransform.lossyScale;
            foreach (var r in renderers)
            {
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;

                var go = new GameObject(r.name);
                var t = go.transform;
                t.SetParent(root, false);
                t.localPosition = itemTransform.InverseTransformPoint(r.transform.position);
                t.localRotation = Quaternion.Inverse(itemTransform.rotation) * r.transform.rotation;
                var s = r.transform.lossyScale;
                t.localScale = new Vector3(s.x / itemScale.x, s.y / itemScale.y, s.z / itemScale.z);

                go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var ghost = go.AddComponent<MeshRenderer>();
                ghost.shadowCastingMode = ShadowCastingMode.Off;
                ghost.receiveShadows = false;
                var sourceMaterials = r.sharedMaterials;
                var ghostMaterials = new Material[sourceMaterials.Length];
                for (var i = 0; i < sourceMaterials.Length; i++)
                {
                    ghostMaterials[i] = Transparent(sourceMaterials[i]);
                    materials.Add(ghostMaterials[i]);
                }
                ghost.sharedMaterials = ghostMaterials;
            }
            source = item;
            sourceRendererCount = renderers.Count;
        }

        // URP Lit 재질을 복제해 투명(알파 블렌드)으로 바꾸고 알파만 낮춘다. 색과 텍스처는 그대로다.
        private Material Transparent(Material original)
        {
            var m = new Material(original);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("ShadowCaster", false);
            var color = m.GetColor("_BaseColor");
            color.a = alpha;
            m.SetColor("_BaseColor", color);
            return m;
        }

        private void Clear()
        {
            if (root != null)
                for (var i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
            foreach (var m in materials) Destroy(m);
            materials.Clear();
            source = null;
        }

        private void OnDestroy()
        {
            Clear();
            if (root != null) Destroy(root.gameObject);
        }
    }
}
