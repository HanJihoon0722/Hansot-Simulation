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

        private BoxCollider box;
        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private CookProfileData profile;
        private float hotTimer;

        public ItemData Data => data;
        public float CookSeconds { get; private set; }
        public float Temperature { get; private set; }
        public bool IsCookable => profile != null;
        public Doneness Doneness => profile != null ? profile.Evaluate(CookSeconds) : Doneness.Good;
        // 보온 기구 안에 있는 동안 켜진다. 켜져 있으면 온도가 떨어지지 않는다.
        public bool KeepWarm { get; set; }
        // 원래 자리 (튀김기 칸의 바구니). 내용물을 전부 옮기면 이곳으로 돌아간다.
        public IItemReceiver Home { get; set; }
        // 다른 물건을 담는 용기(봉지, 바구니, 보울 등)가 아니면 낱개다.
        public bool IsPiece => GetComponent<IItemReceiver>() == null;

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
            RefreshColor();
        }

        public void Hold(Transform holdPoint)
        {
            transform.SetParent(holdPoint, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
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
            meshFilter.sharedMesh = itemData.Mesh;
            visual.localScale = itemData.Scale;
            var bounds = itemData.Mesh.bounds;
            box.center = Vector3.Scale(bounds.center, itemData.Scale);
            box.size = Vector3.Scale(bounds.size, itemData.Scale);
            RefreshColor();
        }

        private void RefreshColor()
        {
            meshRenderer.material.color = profile != null ? profile.ColorAt(CookSeconds) : data.Color;
        }
    }
}
