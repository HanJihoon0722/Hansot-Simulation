// 조준한 음식(없으면 손에 든 음식)의 종류 아이콘, 온도, 익힘을 화면 오른쪽에 보여 주는 HUD 패널. 튀김기 안 바구니는 튀김 진행 게이지를, 택배 상자는 내용물 이름과 아이콘을 보여 준다
using Dosirak.Cooking;
using Dosirak.Data;
using Dosirak.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dosirak.Player
{
    public class FoodStatusPanel : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerController controller;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text title;
        [Tooltip("담긴 종류의 아이콘(ItemData.icon). 아이콘이 없으면 숨긴다.")]
        [SerializeField] private RawImage icon;
        [Header("온도와 익힘")]
        [SerializeField] private GameObject temperatureGroup;
        [Tooltip("체온계 눈금. Filled Vertical, 아래에서 위로 찬다. 위가 빨강, 아래가 파랑인 그림을 쓴다.")]
        [SerializeField] private Image thermoFill;
        [SerializeField] private TMP_Text temperatureText;
        [SerializeField] private TMP_Text donenessText;
        [SerializeField] private Color frozenColor = new Color(0.45f, 0.75f, 1f);
        [SerializeField] private Color normalColor = Color.white;
        [Header("튀김 진행 게이지 (튀김기 안 바구니)")]
        [SerializeField] private GameObject fryGroup;
        [Tooltip("Filled Horizontal. 조리 프로필의 gaugeSeconds에 가득 찬다.")]
        [SerializeField] private Image fryFill;
        [Tooltip("잘 익기 시작하는 자리와 타기 시작하는 자리에 긋는 선. 게이지 막대의 자식이고 가로 앵커로 자리를 잡는다.")]
        [SerializeField] private RectTransform goodLine;
        [SerializeField] private RectTransform burntLine;
        [SerializeField] private TMP_Text fryText;
        [Tooltip("이름과 아이콘만 보일 때(택배 상자)의 패널 높이.")]
        [SerializeField] private float labelHeight = 80f;

        private RectTransform panelRect;
        // 음식을 보여 줄 때의 높이. 씬에 정한 패널 높이다.
        private float fullHeight;

        private void Awake()
        {
            panelRect = (RectTransform)panel.transform;
            fullHeight = panelRect.sizeDelta.y;
        }

        private void LateUpdate()
        {
            var show = false;
            if (controller.IsActive)
            {
                var label = PickLabel();
                if (label != null) show = FillLabel(label);
                else
                {
                    var item = Pick();
                    show = item != null && Fill(item);
                }
            }
            if (panel.activeSelf != show) panel.SetActive(show);
        }

        // 물건이 아닌 곳(택배 상자 벽)을 조준했고 그 위에 내용물을 알려 주는 대상이 있으면 그것.
        private IContentsLabel PickLabel()
        {
            var target = interactor.Target;
            if (target == null || target.GetComponent<Item>() != null) return null;
            return target.GetComponentInParent<IContentsLabel>();
        }

        // 상자는 이름과 아이콘만 보여 준다.
        private bool FillLabel(IContentsLabel label)
        {
            title.text = label.ContentsName;
            icon.texture = label.ContentsIcon;
            icon.gameObject.SetActive(label.ContentsIcon != null);
            fryGroup.SetActive(false);
            temperatureGroup.SetActive(false);
            SetHeight(labelHeight);
            return true;
        }

        // 조준한 물건이 음식이나 음식 용기면 그것을, 아니면 손에 든 것을 보여 준다.
        private Item Pick()
        {
            var target = interactor.Target != null ? interactor.Target.GetComponent<Item>() : null;
            if (IsFood(target)) return target;
            // 기름에 내린 바구니는 시선을 받지 않으므로, 튀김기 칸을 보면 그 칸의 바구니를 보여 준다.
            var slot = interactor.Target != null ? interactor.Target.GetComponentInParent<FryerSlot>() : null;
            if (slot != null && IsFood(slot.Basket)) return slot.Basket;
            if (IsFood(interactor.HeldWhole)) return interactor.HeldWhole;
            var held = interactor.HeldPieces;
            return held.Count > 0 && IsFood(held[held.Count - 1]) ? held[held.Count - 1] : null;
        }

        private static bool IsFood(Item item)
        {
            if (item == null) return false;
            if (item.TryGetComponent<PieceContainer>(out var c)) return c.Count > 0 && c.Last.Data.UsesTemperature;
            return item.Data != null && item.Data.UsesTemperature;
        }

        // 용기는 담긴 것 중 가장 차가운 것의 온도를, 낱개는 그 하나를 보여 준다.
        private bool Fill(Item item)
        {
            var c = item.GetComponent<PieceContainer>();
            var kind = c != null ? c.Last.Data : item.Data;
            title.text = kind.DisplayName;
            icon.texture = kind.Icon;
            icon.gameObject.SetActive(kind.Icon != null);

            // 튀김기에 걸린 바구니는 익힘 글씨 없이 진행 게이지만 보여 준다. 선 두 개 사이에서 건지면 잘 익는다.
            var inFryer = c != null && item.transform.parent != null && item.transform.parent.GetComponentInParent<FryerSlot>() != null;
            var profile = kind.CookProfile;
            var fry = inFryer && profile != null;
            fryGroup.SetActive(fry);
            temperatureGroup.SetActive(!fry);
            SetHeight(fullHeight);
            if (fry)
            {
                var seconds = 0f;
                foreach (var p in c.Pieces) seconds += p.CookSeconds;
                seconds /= c.Count;
                var progress = Mathf.Clamp01(seconds / profile.GaugeSeconds);
                fryFill.fillAmount = progress;
                SetLine(goodLine, profile.GoodFrom / profile.GaugeSeconds);
                SetLine(burntLine, profile.BurntFrom / profile.GaugeSeconds);
                fryText.text = $"{Mathf.RoundToInt(progress * 100f)}%";
                return true;
            }

            var coldest = item;
            var doneness = item.IsCookable ? Label(item.Doneness) : "";
            if (c != null)
            {
                coldest = c.Pieces[0];
                var same = true;
                foreach (var p in c.Pieces)
                {
                    if (p.Temperature < coldest.Temperature) coldest = p;
                    if (p.Doneness != c.Pieces[0].Doneness) same = false;
                }
                doneness = !c.Last.IsCookable ? "" : same ? Label(c.Pieces[0].Doneness) : "익힘 섞임";
            }
            thermoFill.fillAmount = coldest.Temperature;
            temperatureText.text = coldest.Frozen ? "얼어붙음" : $"온도 {Mathf.RoundToInt(coldest.Temperature * 100f)}%";
            temperatureText.color = coldest.Frozen ? frozenColor : normalColor;
            donenessText.text = doneness;
            return true;
        }

        private void SetHeight(float height) => panelRect.sizeDelta = new Vector2(panelRect.sizeDelta.x, height);

        private static void SetLine(RectTransform line, float at)
        {
            line.anchorMin = new Vector2(at, 0f);
            line.anchorMax = new Vector2(at, 1f);
            line.anchoredPosition = Vector2.zero;
        }

        private static string Label(Doneness d) => d == Doneness.Raw ? "덜 익음" : d == Doneness.Good ? "잘 익음" : "탐";
    }
}
