// 밧드에 담긴 썬 치킨을 낱개 조각으로 흩어 쌓아 보여 주는 컴포넌트. 조각 자리는 미리 물리로 떨어뜨려 구워 둔다
using System.Collections.Generic;
using Dosirak.Data;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class PiecePile : MonoBehaviour
    {
        [Tooltip("이 종류가 담기면 물건 대신 조각 더미로 보인다.")]
        [SerializeField] private ItemData kind;
        [SerializeField] private Mesh[] pieceMeshes;
        [Tooltip("물건 1개가 보여 주는 조각 수. 썬 치킨 1개는 약 7조각이다.")]
        [SerializeField] private int piecesPerItem = 7;
        [Header("구운 자리 (용기 루트 기준). 더미 여러 개를 이어 붙였고, 한 더미 안은 아래에 깔린 조각부터 순서대로다")]
        [SerializeField] private int pileCount;
        [SerializeField] private Vector3[] positions;
        [SerializeField] private Quaternion[] rotations;
        [SerializeField] private int[] meshIndex;

        private readonly List<GameObject> shown = new List<GameObject>();
        private readonly List<MeshRenderer> shownRenderers = new List<MeshRenderer>();
        private IReadOnlyList<Item> source;
        private int pile;

        public bool Handles(ItemData data) => data != null && data == kind && pileCount > 0;

        // 담긴 물건 순서대로 조각을 채운다. 나중에 담긴 물건이 위에 쌓이고, 꺼낼 때도 위에서부터 사라진다.
        public void Show(IReadOnlyList<Item> items)
        {
            source = items;
            var perPile = pileCount > 0 ? positions.Length / pileCount : 0;
            var target = Mathf.Min(items.Count * piecesPerItem, perPile);
            // 빈 밧드에 처음 담길 때 더미 모양 하나를 고른다.
            if (shown.Count == 0 && target > 0) pile = Random.Range(0, pileCount);
            while (shown.Count > target)
            {
                Destroy(shown[shown.Count - 1]);
                shown.RemoveAt(shown.Count - 1);
                shownRenderers.RemoveAt(shownRenderers.Count - 1);
            }
            for (var j = shown.Count; j < target; j++)
            {
                var k = pile * perPile + j;
                var go = new GameObject("조각");
                go.transform.SetParent(transform, false);
                go.transform.SetLocalPositionAndRotation(positions[k], rotations[k]);
                go.AddComponent<MeshFilter>().sharedMesh = pieceMeshes[meshIndex[k]];
                // 담긴 물건의 머티리얼(튀김옷 익힘 색, 속살)을 그대로 쓴다.
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = items[j / piecesPerItem].GetComponentInChildren<MeshRenderer>().sharedMaterials;
                shown.Add(go);
                shownRenderers.Add(r);
            }
        }

        // 밧드에 담긴 채 식어 얼어붙으면 조각도 서리빛으로 바꾼다.
        private void LateUpdate()
        {
            if (source == null) return;
            for (var j = 0; j < shownRenderers.Count && j / piecesPerItem < source.Count; j++)
            {
                var mats = source[j / piecesPerItem].GetComponentInChildren<MeshRenderer>().sharedMaterials;
                if (mats.Length > 0 && shownRenderers[j].sharedMaterial != mats[0]) shownRenderers[j].sharedMaterials = mats;
            }
        }
    }
}
