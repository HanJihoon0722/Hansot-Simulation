// 산 물건을 잠깐 뒤 뒷마당 택배 존의 빈자리에 택배 상자로 내려놓는 컴포넌트. 상자에 상품 아이콘을 붙인다
using System.Collections.Generic;
using Dosirak.Cooking;
using Dosirak.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dosirak.Shop
{
    public class DeliveryZone : MonoBehaviour
    {
        // 주문하고 상자가 도착하기까지 걸리는 시간(초).
        [SerializeField] private float deliverySeconds = 5f;
        // 택배 존 크기(m). 이 오브젝트 위치가 가운데, 앞(+Z)이 세로 방향이다.
        [SerializeField] private Vector2 size = new Vector2(4f, 2f);
        // 빈자리를 찾는 간격(m)과 상자 사이 여유(m).
        [SerializeField] private float searchStep = 0.1f;
        [SerializeField] private float gap = 0.05f;
        [SerializeField] private DeliveryBox fixtureBoxPrefab;
        // 상자 면에 붙이는 아이콘 크기(면의 짧은 변에 대한 비율).
        [SerializeField, Range(0.1f, 1f)] private float iconScale = 0.7f;

        private struct Pending
        {
            public ShopItemData Item;
            public float ArriveTime;
        }

        private readonly List<Pending> pending = new List<Pending>();
        private readonly Dictionary<Texture2D, Material> iconMaterials = new Dictionary<Texture2D, Material>();
        private Mesh quadMesh;

        public void Order(ShopItemData item) =>
            pending.Add(new Pending { Item = item, ArriveTime = Time.time + deliverySeconds });

        // 도착할 때가 된 주문을 순서대로 내려놓는다. 자리가 없으면 다음 프레임에 다시 본다.
        private void Update()
        {
            while (pending.Count > 0 && pending[0].ArriveTime <= Time.time)
            {
                if (!Deliver(pending[0].Item)) break;
                pending.RemoveAt(0);
            }
        }

        private bool Deliver(ShopItemData item)
        {
            if (item.IsFixture)
            {
                var box = Instantiate(fixtureBoxPrefab);
                box.Init(item);
                return Settle(box.gameObject, box.Size, item.Icon, true);
            }
            var bagBox = Instantiate(item.BagBox);
            bagBox.Init(item.BagPrefab, item.BagKind, item.FillKind, item.PiecePrefab, item.BagsPerBox);
            // 봉지 상자는 위 날개가 열리므로 윗면에는 붙이지 않는다.
            return Settle(bagBox.gameObject, BoxSize(bagBox.transform), item.Icon, false);
        }

        // 빈자리를 찾아 상자를 놓고 아이콘을 붙인다. 자리가 없으면 상자를 없애고 false.
        private bool Settle(GameObject box, Vector3 boxSize, Texture2D icon, bool iconOnTop)
        {
            box.SetActive(false);
            if (!TryFindSpot(boxSize, out var position))
            {
                Destroy(box);
                return false;
            }
            box.transform.SetPositionAndRotation(position, transform.rotation);
            if (icon != null) AttachIcons(box.transform, boxSize, icon, iconOnTop);
            box.SetActive(true);
            return true;
        }

        // 택배 존 안을 뒤쪽(-Z) 왼쪽부터 훑으며 상자(바닥 중앙 기준)가 다른 것과 겹치지 않는 자리를 찾는다.
        private bool TryFindSpot(Vector3 boxSize, out Vector3 position)
        {
            position = default;
            var half = boxSize * 0.5f + new Vector3(gap, 0f, gap);
            var rangeX = size.x * 0.5f - half.x;
            var rangeZ = size.y * 0.5f - half.z;
            if (rangeX < 0f || rangeZ < 0f) return false;
            var t = transform;
            // 바닥에 닿은 것이 겹침으로 잡히지 않게 조금 띄운다.
            var lift = Vector3.up * (half.y + 0.02f);
            for (var z = -rangeZ; z <= rangeZ + 0.001f; z += searchStep)
            for (var x = -rangeX; x <= rangeX + 0.001f; x += searchStep)
            {
                var spot = t.TransformPoint(new Vector3(x, 0f, z));
                if (Physics.CheckBox(spot + lift, half - Vector3.up * 0.02f, t.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                position = spot;
                return true;
            }
            return false;
        }

        // 루트 아래 충돌체를 모두 감싸는 크기. 봉지 상자는 루트 원점이 바닥 중앙이다.
        private static Vector3 BoxSize(Transform root)
        {
            var colliders = root.GetComponentsInChildren<BoxCollider>(true);
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var c in colliders)
            {
                if (c.GetComponentInParent<Item>(true) != null) continue;
                var center = root.InverseTransformPoint(c.transform.TransformPoint(c.center));
                bounds.Encapsulate(new Bounds(center, Vector3.Scale(c.size, c.transform.lossyScale)));
            }
            return bounds.size;
        }

        // 옆면 네 곳(과 iconOnTop이면 윗면)에 아이콘 판을 붙인다. 충돌체가 없어 시선을 막지 않는다.
        private void AttachIcons(Transform box, Vector3 boxSize, Texture2D icon, bool iconOnTop)
        {
            var material = IconMaterial(icon);
            const float offset = 0.002f;
            var y = boxSize.y * 0.5f;
            if (iconOnTop)
                AddIcon(box, material, new Vector3(0f, boxSize.y + offset, 0f), Quaternion.Euler(90f, 0f, 0f), Mathf.Min(boxSize.x, boxSize.z) * iconScale);
            var front = Mathf.Min(boxSize.x, boxSize.y) * iconScale;
            AddIcon(box, material, new Vector3(0f, y, -boxSize.z * 0.5f - offset), Quaternion.identity, front);
            AddIcon(box, material, new Vector3(0f, y, boxSize.z * 0.5f + offset), Quaternion.Euler(0f, 180f, 0f), front);
            var side = Mathf.Min(boxSize.z, boxSize.y) * iconScale;
            AddIcon(box, material, new Vector3(-boxSize.x * 0.5f - offset, y, 0f), Quaternion.Euler(0f, 90f, 0f), side);
            AddIcon(box, material, new Vector3(boxSize.x * 0.5f + offset, y, 0f), Quaternion.Euler(0f, -90f, 0f), side);
        }

        private void AddIcon(Transform box, Material material, Vector3 localPosition, Quaternion localRotation, float length)
        {
            if (quadMesh == null) quadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var go = new GameObject("아이콘");
            var t = go.transform;
            t.SetParent(box, false);
            t.localPosition = localPosition;
            t.localRotation = localRotation;
            t.localScale = new Vector3(length, length, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = quadMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private Material IconMaterial(Texture2D icon)
        {
            if (iconMaterials.TryGetValue(icon, out var material)) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetTexture("_BaseMap", icon);
            // 아이콘 배경이 투명하므로 알파를 잘라 상자 색이 비치게 한다.
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            iconMaterials[icon] = material;
            return material;
        }

        private void OnDestroy()
        {
            foreach (var material in iconMaterials.Values) Destroy(material);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(size.x, 0.01f, size.y));
        }
    }
}
