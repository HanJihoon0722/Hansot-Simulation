// 조준한 음식(없으면 손에 든 음식)의 온도와 익힘을 화면 오른쪽에 체온계와 글씨로 보여 주는 HUD 패널
using Dosirak.Cooking;
using Dosirak.Data;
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
        [Tooltip("체온계 눈금. Filled Vertical, 아래에서 위로 찬다. 위가 빨강, 아래가 파랑인 그림을 쓴다.")]
        [SerializeField] private Image thermoFill;
        [SerializeField] private TMP_Text temperatureText;
        [SerializeField] private TMP_Text donenessText;
        [SerializeField] private Color frozenColor = new Color(0.45f, 0.75f, 1f);
        [SerializeField] private Color normalColor = Color.white;

        private void LateUpdate()
        {
            var item = controller.IsActive ? Pick() : null;
            var show = item != null && Fill(item);
            if (panel.activeSelf != show) panel.SetActive(show);
        }

        // 조준한 물건이 음식이나 음식 용기면 그것을, 아니면 손에 든 것을 보여 준다.
        private Item Pick()
        {
            var target = interactor.Target != null ? interactor.Target.GetComponent<Item>() : null;
            if (IsFood(target)) return target;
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

        // 용기는 담긴 것 중 가장 차가운 것의 온도와 개수를, 낱개는 그 하나를 보여 준다.
        private bool Fill(Item item)
        {
            Item coldest;
            string name;
            string doneness;
            if (item.TryGetComponent<PieceContainer>(out var c))
            {
                coldest = c.Pieces[0];
                var same = true;
                foreach (var p in c.Pieces)
                {
                    if (p.Temperature < coldest.Temperature) coldest = p;
                    if (p.Doneness != c.Pieces[0].Doneness) same = false;
                }
                name = $"{c.Last.Data.DisplayName} {c.Count}개";
                doneness = !c.Last.IsCookable ? "" : same ? Label(c.Pieces[0].Doneness) : "익힘 섞임";
            }
            else
            {
                coldest = item;
                name = item.Data.DisplayName;
                doneness = item.IsCookable ? Label(item.Doneness) : "";
            }
            title.text = name;
            thermoFill.fillAmount = coldest.Temperature;
            temperatureText.text = coldest.Frozen ? "얼어붙음" : $"온도 {Mathf.RoundToInt(coldest.Temperature * 100f)}%";
            temperatureText.color = coldest.Frozen ? frozenColor : normalColor;
            donenessText.text = doneness;
            return true;
        }

        private static string Label(Doneness d) => d == Doneness.Raw ? "덜 익음" : d == Doneness.Good ? "잘 익음" : "탐";
    }
}
