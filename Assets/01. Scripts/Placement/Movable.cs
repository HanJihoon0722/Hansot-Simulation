// 옮길 수 있는 기구 표시. 가구(그리드 배치)인지 작은 기구(손에 들고 자유 배치)인지와 기구 크기를 알려 준다
using Dosirak.Cooking;
using UnityEngine;

namespace Dosirak.Placement
{
    public class Movable : MonoBehaviour
    {
        // 켜져 있으면 바닥에 그리드로 놓는 가구, 꺼져 있으면 손에 들고 물건처럼 놓는 작은 기구다.
        [SerializeField] private bool isFurniture;

        public bool IsFurniture => isFurniture;

        // 루트 위치와 방향 기준 기구 크기(m 단위, 루트 크기 배율은 적용된 값). 루트 아래 BoxCollider 중
        // 담긴 물건(Item)이나 올려 둔 다른 기구(Movable)에 속하지 않은 것을 합친다.
        public Bounds LocalBox
        {
            get
            {
                var root = transform;
                var toLocal = Quaternion.Inverse(root.rotation);
                var bounds = new Bounds();
                var first = true;
                foreach (var box in GetComponentsInChildren<BoxCollider>(true))
                {
                    if (box.GetComponentInParent<Item>(true) != null || box.GetComponentInParent<Movable>(true) != this) continue;
                    var t = box.transform;
                    var half = box.size * 0.5f;
                    for (var i = 0; i < 8; i++)
                    {
                        var corner = box.center + new Vector3((i & 1) == 0 ? -half.x : half.x, (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z);
                        var local = toLocal * (t.TransformPoint(corner) - root.position);
                        if (first) bounds = new Bounds(local, Vector3.zero);
                        else bounds.Encapsulate(local);
                        first = false;
                    }
                }
                return bounds;
            }
        }
    }
}
