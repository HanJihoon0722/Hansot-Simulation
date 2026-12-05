// 다 쓴 봉지 같은 쓰레기와 음식 낱개를 받아 없애고, 받을 때 회전 뚜껑을 흔드는 쓰레기통
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class TrashBin : MonoBehaviour, IItemReceiver
    {
        [Tooltip("회전 뚜껑. 로컬 X축이 회전축이다.")]
        [SerializeField] private Transform flap;
        [Tooltip("버릴 때 뚜껑이 안쪽으로 젖혀지는 최대 각도(도).")]
        [SerializeField] private float swingAngle = 40f;
        [Tooltip("뚜껑이 흔들리다 멈추기까지 걸리는 시간(초).")]
        [SerializeField] private float swingSeconds = 0.9f;
        [Tooltip("흔들리는 동안 왕복하는 횟수.")]
        [SerializeField] private float swingCount = 2.5f;

        private Quaternion flapRest;
        private float swingTimer;

        private void Awake() => flapRest = flap.localRotation;

        private void Update()
        {
            if (swingTimer <= 0f) return;
            swingTimer = Mathf.Max(0f, swingTimer - Time.deltaTime);
            // 처음에 가장 크게 젖혀지고, 줄어들며 몇 번 흔들리다 멈춘다.
            var t = 1f - swingTimer / swingSeconds;
            var angle = swingAngle * (1f - t) * Mathf.Cos(t * swingCount * Mathf.PI * 2f);
            flap.localRotation = flapRest * Quaternion.Euler(angle, 0f, 0f);
        }

        public bool CanReceive(Item item) => item.Data != null && (item.Data.IsTrash || (item.IsPiece && item.Data.IsFood));

        public void Receive(Item item)
        {
            Destroy(item.gameObject);
            swingTimer = swingSeconds;
        }
    }
}
