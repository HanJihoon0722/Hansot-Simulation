// 내려놓을 자리에 든 물건의 모양과 색을 그대로 복제해 반투명하게 미리 보여 주는 컴포넌트
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dosirak.Player
{
    public class PlacementPreview : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float alpha = 0.35f;
        // 놓을 수 없는 자리에서 미리보기에 입히는 색(알파 포함).
        [SerializeField] private Color blockedColor = new Color(1f, 0.15f, 0.1f, 0.45f);

        private Transform root;
        private Transform source;
        private int sourceRendererCount;
        private readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        private readonly List<Material> materials = new List<Material>();
        // materials의 원래 색. 빨간색에서 되돌릴 때 쓴다.
        private readonly List<Color> colors = new List<Color>();
        private bool shownBlocked;

        // target은 놓을 대상의 루트(물건 또는 기구)다. 자식으로 딸린 것까지 함께 보여 준다. blocked면 놓을 수 없는 자리라 빨갛게 보인다.
        public void Show(Transform target, Pose pose, bool blocked = false)
        {
            if (root == null) root = new GameObject("내려놓기 미리보기").transform;
            CollectVisibleRenderers(target);
            // 대상이 바뀌거나 봉지 안 내용물처럼 보이는 렌더러 수가 바뀌면 다시 만든다.
            if (target != source || renderers.Count != sourceRendererCount) Rebuild(target);
            if (blocked != shownBlocked) Tint(blocked);
            root.SetPositionAndRotation(pose.position, pose.rotation);
            root.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (root != null) root.gameObject.SetActive(false);
        }

        // 숨겨 둔 가구(forceRenderingOff)도 복제한다. 꺼진 렌더러(봉지 안 내용물 등)만 뺀다.
        private void CollectVisibleRenderers(Transform target)
        {
            target.GetComponentsInChildren(false, renderers);
            renderers.RemoveAll(r => !r.enabled);
        }

        private void Rebuild(Transform target)
        {
            Clear();
            var itemTransform = target;
            var toItem = Quaternion.Inverse(itemTransform.rotation);
            foreach (var r in renderers)
            {
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;

                var go = new GameObject(r.name);
                var t = go.transform;
                t.SetParent(root, false);
                // 미리보기 루트는 크기 배율이 1이다. 대상 루트에 배율이 걸린 상자(냉장고 임시 상자 등)도 실제 크기로 보이도록
                // 위치는 배율 없이 회전만 되돌리고, 크기는 렌더러의 실제 크기(lossyScale)를 그대로 쓴다.
                t.localPosition = toItem * (r.transform.position - itemTransform.position);
                t.localRotation = toItem * r.transform.rotation;
                t.localScale = r.transform.lossyScale;

                go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var ghost = go.AddComponent<MeshRenderer>();
                ghost.shadowCastingMode = ShadowCastingMode.Off;
                ghost.receiveShadows = false;
                var sourceMaterials = r.sharedMaterials;
                var ghostMaterials = new Material[sourceMaterials.Length];
                for (var i = 0; i < sourceMaterials.Length; i++)
                {
                    ghostMaterials[i] = MakeTransparent(sourceMaterials[i], alpha);
                    materials.Add(ghostMaterials[i]);
                    colors.Add(ghostMaterials[i].GetColor("_BaseColor"));
                }
                ghost.sharedMaterials = ghostMaterials;
            }
            source = target;
            sourceRendererCount = renderers.Count;
            shownBlocked = false;
        }

        private void Tint(bool blocked)
        {
            for (var i = 0; i < materials.Count; i++) materials[i].SetColor("_BaseColor", blocked ? blockedColor : colors[i]);
            shownBlocked = blocked;
        }

        // URP Lit 재질을 복제해 투명(알파 블렌드)으로 바꾸고 알파만 낮춘다. 색과 텍스처는 그대로다.
        // 바닥재와 벽지 미리보기(FinishPainter)도 쓴다.
        public static Material MakeTransparent(Material original, float alpha)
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
            colors.Clear();
            source = null;
        }

        private void OnDestroy()
        {
            Clear();
            if (root != null) Destroy(root.gameObject);
        }
    }
}
