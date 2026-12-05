// 튀김기 기름통의 기름 양과 더러움. 식용유 통을 부어 채우고, 튀긴 만큼 더러워지며, 배유 밸브를 열어 뺀다
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class FryerOil : MonoBehaviour, IInfoSource
    {
        [SerializeField] private string displayName = "튀김기";
        [Header("부품")]
        [Tooltip("기름 덩어리. 원점이 기름통 바닥이고 y 배율 1이 가득 찬 높이다.")]
        [SerializeField] private Transform oil;
        [SerializeField] private Renderer oilRenderer;
        [Tooltip("부을 때 식용유 통이 떠서 기우는 자리. 통 바닥 가운데가 이 점에 온다.")]
        [SerializeField] private Transform pourPoint;
        [Tooltip("배유 밸브 손잡이. 원점이 회전축이다.")]
        [SerializeField] private Transform valve;
        [Header("동작 값")]
        [SerializeField] private float pourSeconds = 3f;
        [Tooltip("부을 때 통을 기울이는 각도(도)와 축(pourPoint 기준). 통 입구 모서리가 아래로 가게 정한다.")]
        [SerializeField] private float pourTilt = 110f;
        [SerializeField] private Vector3 tiltAxis = new Vector3(1f, 0f, -1f);
        [Tooltip("붓는 시간 중 앞부분은 통을 기울이기만 하고 기름은 그 뒤부터 찬다(0~1).")]
        [SerializeField] private float tiltPortion = 0.15f;
        [Tooltip("가득 찬 기름을 배유 밸브로 다 빼는 데 걸리는 시간(초).")]
        [SerializeField] private float drainSeconds = 4f;
        [Tooltip("튀김 1개를 넣고 바구니를 내릴 때마다 더러워지는 양. 1이 되면 바구니를 내릴 수 없다.")]
        [SerializeField] private float dirtPerPiece = 0.01f;
        [Tooltip("기름 색. 알파가 낮으면 잠긴 튀김의 익는 색이 비쳐 보인다.")]
        [SerializeField] private Color cleanColor = new Color(1f, 0.86f, 0.42f, 0.2f);
        [SerializeField] private Color dirtyColor = new Color(0.22f, 0.11f, 0.04f, 0.9f);
        [Tooltip("배유 밸브를 열 때 돌리는 각도(도). 수평이 닫힘이고 아래를 향하면 열림이다.")]
        [SerializeField] private float valveOpenAngle = 90f;

        private OilCan pouring;
        private MaterialPropertyBlock block;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        // 0이면 비었고 1이면 가득이다.
        public float Level { get; private set; }
        // 0이면 새 기름이고 1이면 더 튀길 수 없을 만큼 더럽다. 다 빼면 0으로 돌아간다.
        public float Dirt { get; private set; }
        public bool ValveOpen { get; private set; }
        public float PourSeconds => pourSeconds;

        public void Describe(InfoSheet sheet)
        {
            sheet.Title = displayName;
            var state = ValveOpen ? "빼는 중" : !HasOil ? "없음" : Dirt >= 1f ? "갈아야 함" : $"깨끗함 {Mathf.RoundToInt((1f - Dirt) * 100f)}%";
            sheet.AddRow(null, "기름", state);
        }
        // 가득 차 있으면 튀긴다. 바구니를 새로 내리려면 기름이 덜 더러워야 한다.
        public bool HasOil => Level >= 1f;
        public bool CanLower => HasOil && Dirt < 1f;
        // 비어 있고 밸브가 닫혀 있어야 새 기름을 붓는다.
        public bool CanPour => Level <= 0f && !ValveOpen;
        public string ValveLabel => ValveOpen ? "배유 밸브 닫기" : "배유 밸브 열기";

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            RefreshOil();
        }

        private void Update()
        {
            if (!ValveOpen || Level <= 0f || pouring != null) return;
            Level = Mathf.Max(0f, Level - Time.deltaTime / drainSeconds);
            if (Level <= 0f) Dirt = 0f;
            RefreshOil();
        }

        public void ToggleValve()
        {
            ValveOpen = !ValveOpen;
            valve.localRotation = Quaternion.Euler(0f, 0f, ValveOpen ? valveOpenAngle : 0f);
        }

        public void AddDirt(int pieces)
        {
            Dirt = Mathf.Min(1f, Dirt + pieces * dirtPerPiece);
            RefreshOil();
        }

        // 손에 든 통을 붓는 자리로 띄운다. 이후 progress(0~1)로 기울기와 기름 양을 정한다.
        public void BeginPour(OilCan can)
        {
            pouring = can;
            can.Item.PutInto(pourPoint, Vector3.zero);
        }

        public void SetPour(float progress)
        {
            var tilt = Mathf.Clamp01(progress / tiltPortion);
            pouring.transform.localRotation = Quaternion.AngleAxis(pourTilt * tilt, tiltAxis.normalized);
            Level = Mathf.Clamp01((progress - tiltPortion) / (1f - tiltPortion));
            RefreshOil();
            if (progress > tiltPortion) pouring.ShowStream(Level > 0f ? oilRenderer.bounds.max.y : oil.position.y);
            else pouring.HideStream();
        }

        // 끝까지 부으면 가득 찬 새 기름이 되고 통은 빈 통이 된다.
        public void FinishPour()
        {
            Level = 1f;
            Dirt = 0f;
            RefreshOil();
            pouring.Empty();
            pouring = null;
        }

        // 다 붓기 전에 손을 떼면 붓지 않은 것으로 되돌린다.
        public void CancelPour()
        {
            Level = 0f;
            RefreshOil();
            pouring.HideStream();
            pouring = null;
        }

        private void RefreshOil()
        {
            oil.gameObject.SetActive(Level > 0f);
            oil.localScale = new Vector3(1f, Mathf.Max(Level, 0.001f), 1f);
            oilRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColor, Color.Lerp(cleanColor, dirtyColor, Dirt));
            oilRenderer.SetPropertyBlock(block);
        }
    }
}
