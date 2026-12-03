// PC 구매 창. 분류 탭과 상품 줄을 보여 주고, 사면 돈을 내고 택배 존에 주문을 넘긴다
using System.Collections.Generic;
using Dosirak.Data;
using Dosirak.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Dosirak.Shop
{
    public class ShopWindow : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private PlayerController controller;
        [SerializeField] private Wallet wallet;
        [SerializeField] private DeliveryZone delivery;
        [SerializeField] private List<ShopItemData> items = new List<ShopItemData>();
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text moneyText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button closeButton;
        // 탭 버튼과 상품 줄의 본. 꺼 둔 채로 두고 복제해 쓴다.
        // 상품 줄은 자식 "아이콘"(RawImage), "이름", "가격"(TMP), "구매"(Button)를 가진다.
        [SerializeField] private Button tabTemplate;
        [SerializeField] private GameObject rowTemplate;
        [SerializeField] private Color tabColor = new Color(0.85f, 0.82f, 0.76f);
        [SerializeField] private Color selectedTabColor = new Color(1f, 0.78f, 0.35f);

        private InputAction closeMenu;
        private ShopCategory current;
        private readonly Dictionary<ShopCategory, Button> tabs = new Dictionary<ShopCategory, Button>();
        private readonly List<(ShopItemData Item, Button Buy)> rows = new List<(ShopItemData, Button)>();

        public bool IsOpen => panel.activeSelf;

        private void Awake()
        {
            closeMenu = actions.FindActionMap("Player", true).FindAction("CloseMenu", true);
            panel.SetActive(false);
            tabTemplate.gameObject.SetActive(false);
            rowTemplate.SetActive(false);
            closeButton.onClick.AddListener(Close);
            wallet.Changed += Refresh;

            var first = true;
            foreach (ShopCategory category in System.Enum.GetValues(typeof(ShopCategory)))
            {
                if (!items.Exists(i => i.Category == category)) continue;
                var tab = Instantiate(tabTemplate, tabTemplate.transform.parent);
                tab.gameObject.SetActive(true);
                tab.GetComponentInChildren<TMP_Text>().text = CategoryName(category);
                tab.onClick.AddListener(() => Show(category));
                tabs[category] = tab;
                if (first) current = category;
                first = false;
            }
        }

        private void OnDestroy()
        {
            if (wallet != null) wallet.Changed -= Refresh;
        }

        private void Update()
        {
            if (IsOpen && closeMenu.WasPressedThisFrame()) Close();
        }

        public void Open()
        {
            panel.SetActive(true);
            controller.MenuOpen = true;
            statusText.text = "";
            Show(current);
        }

        public void Close()
        {
            panel.SetActive(false);
            controller.MenuOpen = false;
        }

        private void Show(ShopCategory category)
        {
            current = category;
            foreach (var pair in tabs) pair.Value.image.color = pair.Key == category ? selectedTabColor : tabColor;

            foreach (var row in rows) Destroy(row.Buy.transform.parent.gameObject);
            rows.Clear();
            foreach (var item in items)
            {
                if (item.Category != category) continue;
                var row = Instantiate(rowTemplate, rowTemplate.transform.parent);
                row.SetActive(true);
                var t = row.transform;
                t.Find("아이콘").GetComponent<RawImage>().texture = item.Icon;
                t.Find("이름").GetComponent<TMP_Text>().text = item.IsFixture ? item.DisplayName : $"{item.DisplayName} ({item.BagsPerBox}봉지)";
                t.Find("가격").GetComponent<TMP_Text>().text = Wallet.Format(item.Price);
                var buy = t.Find("구매").GetComponent<Button>();
                buy.onClick.AddListener(() => Buy(item));
                rows.Add((item, buy));
            }
            Refresh();
        }

        private void Buy(ShopItemData item)
        {
            if (!wallet.TrySpend(item.Price)) return;
            delivery.Order(item);
            statusText.text = $"{item.DisplayName}을(를) 주문했습니다. 곧 뒷마당 택배 존에 도착합니다.";
        }

        // 돈 표시와, 돈이 모자란 상품의 구매 버튼을 갱신한다.
        private void Refresh()
        {
            moneyText.text = $"가진 돈 {Wallet.Format(wallet.Money)}";
            foreach (var row in rows) row.Buy.interactable = row.Item.Price <= wallet.Money;
        }

        private static string CategoryName(ShopCategory category) => category switch
        {
            ShopCategory.Equipment => "기구",
            ShopCategory.Interior => "인테리어",
            ShopCategory.Finish => "바닥재와 벽지",
            _ => "재료",
        };
    }
}
