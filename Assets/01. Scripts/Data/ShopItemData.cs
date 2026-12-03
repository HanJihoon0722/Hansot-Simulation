// PC 구매 목록 한 줄. 이름, 아이콘, 가격, 분류와 택배 상자에서 나올 것(기구 하나 또는 봉지 여러 개)을 정의하는 데이터
using Dosirak.Cooking;
using Dosirak.Placement;
using UnityEngine;

namespace Dosirak.Data
{
    public enum ShopCategory
    {
        Equipment,
        Interior,
        Finish,
        Ingredient,
    }

    [CreateAssetMenu(menuName = "Dosirak/Shop Item")]
    public class ShopItemData : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private Texture2D icon;
        [SerializeField] private int price;
        [Tooltip("아직 쓰지 않는다.")]
        [SerializeField] private int unlockLevel;
        [SerializeField] private ShopCategory category;

        [Header("기구와 장식. 채우면 상자를 풀 때 이 프리팹이 나온다")]
        [SerializeField] private Movable fixturePrefab;

        [Header("봉지로 파는 것. bagBox 상자 하나에 bagsPerBox봉지")]
        [Tooltip("봉지 모양에 맞는 상자 프리팹. 납작한 봉지는 2층, 롤이 선 봉투는 1층으로 담는다.")]
        [SerializeField] private CardboardBox bagBox;
        [SerializeField] private Item bagPrefab;
        [SerializeField] private ItemData bagKind;
        [SerializeField] private ItemData fillKind;
        [SerializeField] private Item piecePrefab;
        [SerializeField] private int bagsPerBox = 4;

        public string DisplayName => displayName;
        public Texture2D Icon => icon;
        public int Price => price;
        public int UnlockLevel => unlockLevel;
        public ShopCategory Category => category;
        public Movable FixturePrefab => fixturePrefab;
        public bool IsFixture => fixturePrefab != null;
        public CardboardBox BagBox => bagBox;
        public Item BagPrefab => bagPrefab;
        public ItemData BagKind => bagKind;
        public ItemData FillKind => fillKind;
        public Item PiecePrefab => piecePrefab;
        public int BagsPerBox => bagsPerBox;
    }
}
