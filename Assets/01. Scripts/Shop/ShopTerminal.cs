// 가게 안 PC. 보고 E를 누르면 구매 창을 연다
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Shop
{
    public class ShopTerminal : MonoBehaviour, IInteractable
    {
        [SerializeField] private ShopWindow window;

        public string UseLabel => "PC로 구매하기";

        public void Use() => window.Open();
    }
}
