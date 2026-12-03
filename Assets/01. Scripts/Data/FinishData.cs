// 바닥재나 벽지 한 종류의 이름, 머티리얼, 칠하는 면을 정의하는 데이터
using UnityEngine;

namespace Dosirak.Data
{
    public enum FinishTarget
    {
        // 바닥 전체.
        Floor,
        // 벽 한쪽 면 전체.
        Wall,
    }

    [CreateAssetMenu(menuName = "Dosirak/Finish")]
    public class FinishData : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private Material material;
        [SerializeField] private FinishTarget target;

        public string DisplayName => displayName;
        public Material Material => material;
        public FinishTarget Target => target;
    }
}
