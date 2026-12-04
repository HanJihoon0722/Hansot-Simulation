// 손에 들 수 있는 물건 하나의 상태(익힘 시간, 온도)와 위치 이동을 관리하는 컴포넌트
using Dosirak.Data;
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    [RequireComponent(typeof(BoxCollider))]
    public class Item : MonoBehaviour
    {
        [SerializeField] private ItemData data;
        [SerializeField] private Transform visual;
        [Tooltip("켜져 있으면 프리팹에 정한 충돌 상자를 그대로 쓴다. 꺼져 있으면 모델 크기로 맞춘다. 손잡이를 빼고 몸통만 잡는 튀김 바구니에 쓴다.")]
        [SerializeField] private bool keepBox;
        [Tooltip("손에 들 때 손 위치에서 더 옮기는 거리(m)와 돌리는 각도(도). 튀김 바구니는 손잡이가 몸 쪽으로 오게 180도 돌리고 앞으로 민다.")]
        [SerializeField] private Vector3 holdOffset;
        [SerializeField] private float holdYaw;

        private BoxCollider box;
        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private CookProfileData profile;
        private float hotTimer;
        // 지금 보이는 익힘 단계. 단계가 바뀌면 fromDoneness에서 섞기 시작한다 (blend 0에서 1).
        private Doneness shownDoneness;
        private Doneness fromDoneness;
        private float blend = 1f;
        private Material blendMaterial;

        public ItemData Data => data;
        public float CookSeconds { get; private set; }
        public float Temperature { get; private set; }
        public bool IsCookable => profile != null;
        public Doneness Doneness => profile != null ? profile.Evaluate(CookSeconds) : Doneness.Good;
        // 보온 기구 안에 있는 동안 켜진다. 켜져 있으면 온도가 떨어지지 않는다.
        public bool KeepWarm { get; set; }
        // 원래 자리 (튀김기 칸의 바구니). 내용물을 전부 옮기면 이곳으로 돌아간다.
        public IItemReceiver Home { get; set; }
        // 다른 물건을 담는 용기(봉지, 바구니, 보울 등)나 식용유 통이 아니면 낱개다.
        public bool IsPiece => GetComponent<IItemReceiver>() == null && GetComponent<OilCan>() == null;

        private void Awake()
        {
            box = GetComponent<BoxCollider>();
            meshFilter = visual.GetComponent<MeshFilter>();
            meshRenderer = visual.GetComponent<MeshRenderer>();
            if (data != null) Init(data);
        }

        public void Init(ItemData itemData)
        {
            CookSeconds = 0f;
            hotTimer = 0f;
            Temperature = itemData.StartsHot ? 1f : 0f;
            profile = itemData.CookProfile;
            ApplyData(itemData);
        }

        // 슬라이스처럼 종류만 바뀔 때 쓴다. 익힘과 온도는 그대로 유지한다.
        public void ChangeData(ItemData itemData)
        {
            if (itemData.CookProfile != null) profile = itemData.CookProfile;
            ApplyData(itemData);
        }

        public void Cook(float deltaTime)
        {
            CookSeconds += deltaTime;
            Temperature = 1f;
            hotTimer = 0f;
            var now = Doneness;
            if (now == shownDoneness) return;
            // 익힘 단계가 바뀌는 순간에만 겉모습을 바꾼다. 서서히 바꾸면 언제 익었는지 눈으로 알 수 없다.
            fromDoneness = shownDoneness;
            shownDoneness = now;
            blend = 0f;
            RefreshLook();
        }

        public void Hold(Transform holdPoint)
        {
            transform.SetParent(holdPoint, false);
            transform.localPosition = holdOffset;
            transform.localRotation = Quaternion.Euler(0f, holdYaw, 0f);
            box.enabled = false;
        }

        // 루트 기준 충돌 상자. 내려놓을 자리를 계산할 때 쓴다.
        public Bounds LocalBox => new Bounds(box.center, box.size);

        // pose는 PlaceSurface.TryGetPose가 계산한 루트 위치와 회전이다.
        public void PlaceAt(Pose pose)
        {
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
            box.enabled = true;
        }

        // hittable이면 넣은 뒤에도 시선에 맞아 다시 집을 수 있다 (튀김기 칸의 바구니, 워머 칸의 트레이).
        public void PutInto(Transform parent, Vector3 localPosition, bool hittable = false)
        {
            transform.SetParent(parent, false);
            transform.localPosition = localPosition;
            transform.localRotation = Quaternion.identity;
            box.enabled = hittable;
        }

        public void SetHittable(bool hittable) => box.enabled = hittable;

        public void HideAll() => SetVisible(false);

        public void ShowAll() => SetVisible(true);

        private void SetVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = visible;
        }

        private void Update()
        {
            if (blend < 1f)
            {
                blend = profile.BlendSeconds > 0f ? Mathf.Min(1f, blend + Time.deltaTime / profile.BlendSeconds) : 1f;
                RefreshLook();
            }
            if (data == null || !data.UsesTemperature || Temperature <= 0f) return;
            if (KeepWarm)
            {
                hotTimer = 0f;
                return;
            }
            hotTimer += Time.deltaTime;
            if (hotTimer > data.HoldSeconds)
                Temperature = Mathf.Max(0f, Temperature - data.CoolPerSecond * Time.deltaTime);
        }

        private void ApplyData(ItemData itemData)
        {
            data = itemData;
            name = itemData.DisplayName;
            var mesh = itemData.PickMesh();
            meshFilter.sharedMesh = mesh;
            visual.localScale = itemData.Scale;
            if (!keepBox)
            {
                var bounds = mesh.bounds;
                box.center = Vector3.Scale(bounds.center, itemData.Scale);
                box.size = Vector3.Scale(bounds.size, itemData.Scale);
            }
            shownDoneness = Doneness;
            blend = 1f;
            RefreshLook();
        }

        // 조리하지 않는 물건은 데이터 머티리얼(없으면 데이터 색), 조리하는 물건은 익힘 단계의 머티리얼(없으면 색)로 보인다.
        // 단계가 바뀌는 동안만 임시 머티리얼로 두 단계를 섞고, 끝나면 공유 머티리얼로 돌아간다.
        private void RefreshLook()
        {
            if (profile == null)
            {
                if (data.Materials != null && data.Materials.Length > 0) meshRenderer.sharedMaterials = data.Materials;
                else meshRenderer.material.color = data.Color;
                return;
            }
            var to = profile.MaterialOf(shownDoneness);
            if (to == null)
            {
                meshRenderer.material.color = Color.Lerp(profile.ColorOf(fromDoneness), profile.ColorOf(shownDoneness), blend);
                return;
            }
            var from = profile.MaterialOf(fromDoneness);
            if (blend >= 1f || from == null)
            {
                if (blendMaterial != null) Destroy(blendMaterial);
                blendMaterial = null;
                SetCookedMaterial(to);
                return;
            }
            if (blendMaterial == null)
            {
                blendMaterial = new Material(to);
                SetCookedMaterial(blendMaterial);
            }
            blendMaterial.Lerp(from, to, blend);
        }

        // 익힘 머티리얼은 첫 서브메시(튀김옷)에만 쓴다. 썬 치킨의 속살 단면처럼 나머지 서브메시는 data.Materials를 그대로 쓴다.
        private void SetCookedMaterial(Material cooked)
        {
            var mats = data.Materials;
            if (mats == null || mats.Length < 2)
            {
                meshRenderer.sharedMaterial = cooked;
                return;
            }
            var result = (Material[])mats.Clone();
            result[0] = cooked;
            meshRenderer.sharedMaterials = result;
        }

        private void OnDestroy()
        {
            if (blendMaterial != null) Destroy(blendMaterial);
        }
    }
}
