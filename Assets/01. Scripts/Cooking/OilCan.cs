// 18L 식용유 통. 가득 찬 통을 튀김기에 부으면 같은 자리에 빈 통이 남는다
using Dosirak.Data;
using UnityEngine;

namespace Dosirak.Cooking
{
    [RequireComponent(typeof(Item))]
    public class OilCan : MonoBehaviour
    {
        [SerializeField] private ItemData emptyKind;
        [Tooltip("부을 때 보이는 기름 줄기. 원점이 통 입구이고 아래로 1m 뻗은 모델이다.")]
        [SerializeField] private Transform stream;

        private Item item;

        public Item Item => item;
        public bool IsFull => item.Data != emptyKind;

        private void Awake()
        {
            item = GetComponent<Item>();
            stream.gameObject.SetActive(false);
        }

        // 통이 기울어 있어도 줄기는 곧장 아래로, 입구에서 surfaceY 높이까지 뻗는다.
        public void ShowStream(float surfaceY)
        {
            var length = stream.position.y - surfaceY;
            stream.gameObject.SetActive(length > 0f);
            if (length <= 0f) return;
            stream.rotation = Quaternion.identity;
            stream.localScale = new Vector3(1f, length / stream.parent.lossyScale.y, 1f);
        }

        public void HideStream() => stream.gameObject.SetActive(false);

        public void Empty()
        {
            HideStream();
            item.ChangeData(emptyKind);
        }
    }
}
