// 가게 안 PC. 보고 E를 누르면 PC 화면을 켠다
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Shop
{
    public class ShopTerminal : MonoBehaviour, IInteractable
    {
        [SerializeField] private PcDesktop desktop;

        public string UseLabel => "PC 켜기";

        public void Use() => desktop.Open();
    }
}
