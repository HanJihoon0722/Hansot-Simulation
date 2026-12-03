// 옮길 수 있는 기구와 인테리어 표시. 옮기는 방식(가구, 조리 기구, 통째로 드는 것, 벽 장식, 깔개)과 크기를 알려 준다
using Dosirak.Cooking;
using UnityEngine;

namespace Dosirak.Placement
{
    public enum MoveKind
    {
        // 바닥에 그리드로 놓는 가구 (테이블, 선반, 냉장고). F 길게 누르기로 든다.
        Furniture,
        // 손에 들고 자유 배치하는 조리 기구 (밥솥, 튀김기). F 길게 누르기로 든다.
        Appliance,
        // 봉지처럼 오른쪽 클릭으로 통째로 드는 것 (디스펜서, 종이 박스, 주걱 홈).
        Pack,
        // 벽에 그리드로 붙이는 벽 장식 (시계, 액자, 후드). 앞(+Z)이 벽 바깥을 보고, 돌리지 않는다.
        Wall,
        // 바닥에 그리드로 까는 깔개 (매트, 러그). 충돌체는 트리거라 사람과 가구가 위에 올라간다.
        Rug,
    }

    public class Movable : MonoBehaviour
    {
        [SerializeField] private MoveKind kind = MoveKind.Appliance;

        public MoveKind Kind => kind;
        public bool IsPack => kind == MoveKind.Pack;
        // 들면 제자리에서 숨기고 그리드 미리보기로 놓는 것.
        public bool UsesGrid => kind == MoveKind.Furniture || kind == MoveKind.Wall || kind == MoveKind.Rug;
        // R로 돌릴 수 있는 것. 벽 장식은 벽을 보는 방향으로 고정이고, 통째로 드는 것은 돌리지 않는다.
        public bool CanRotate => kind == MoveKind.Furniture || kind == MoveKind.Rug || kind == MoveKind.Appliance;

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
