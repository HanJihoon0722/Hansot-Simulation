// 재료, 용기, 수저 같은 물건 한 종류의 이름, 모양, 온도 규칙을 정의하는 데이터
using UnityEngine;

namespace Dosirak.Data
{
    [CreateAssetMenu(menuName = "Dosirak/Item")]
    public class ItemData : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private Mesh mesh;
        [Tooltip("비어 있지 않으면 물건을 만들 때마다 이 중 하나를 무작위로 쓴다 (가라아게 5종 등).")]
        [SerializeField] private Mesh[] meshVariants;
        [SerializeField] private Vector3 scale = Vector3.one * 0.1f;
        [SerializeField] private Color color = Color.white;
        [Tooltip("비어 있지 않으면 프리팹 머티리얼 대신 이 머티리얼들을 메시의 서브메시 순서대로 쓰고, 색은 바꾸지 않는다 (투명 창이 있는 봉지 등).")]
        [SerializeField] private Material[] materials;
        [Tooltip("설명 패널에 보이는 종류 아이콘. 비워 두면 아이콘 없이 보인다.")]
        [SerializeField] private Texture2D icon;
        [SerializeField] private bool usesTemperature;
        [SerializeField] private bool startsHot;
        [SerializeField] private float holdSeconds = 60f;
        [SerializeField] private float coolPerSecond = 0.05f;
        [SerializeField] private CookProfileData cookProfile;
        [SerializeField] private ItemData slicedResult;
        [SerializeField] private int perBag = 1;
        [Tooltip("바닥재와 벽지 낱개만. 들고 바닥이나 벽에 쓰면 이 재질로 바뀐다.")]
        [SerializeField] private FinishData finish;
        [Tooltip("쓰레기통에 버리는 쓰레기 (다 쓴 봉지).")]
        [SerializeField] private bool trash;
        [Tooltip("냉장 보관이 필요한 재료. 설명 패널 이름 옆에 눈송이가 뜬다.")]
        [SerializeField] private bool needsFridge;

        public string DisplayName => displayName;
        public Mesh Mesh => mesh;
        public Mesh PickMesh() => meshVariants != null && meshVariants.Length > 0 ? meshVariants[Random.Range(0, meshVariants.Length)] : mesh;
        public Vector3 Scale => scale;
        public Color Color => color;
        public Material[] Materials => materials;
        public Texture2D Icon => icon;
        public bool UsesTemperature => usesTemperature;
        public bool StartsHot => startsHot;
        public float HoldSeconds => holdSeconds;
        public float CoolPerSecond => coolPerSecond;
        public CookProfileData CookProfile => cookProfile;
        public ItemData SlicedResult => slicedResult;
        // 1봉지에 든 개수. 튀김 바구니와 워머 트레이의 최대량도 이 값이다.
        public int PerBag => Mathf.Max(1, perBag);
        public FinishData Finish => finish;
        public bool IsTrash => trash;
        public bool NeedsFridge => needsFridge;
        // 쓰레기통에 버릴 수 있는 음식 (조리하거나 온도를 쓰는 것).
        public bool IsFood => usesTemperature || cookProfile != null;
    }
}
