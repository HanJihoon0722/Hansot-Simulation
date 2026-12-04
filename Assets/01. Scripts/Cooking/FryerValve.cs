// 튀김기 아래 통 안의 배유 밸브. E로 열고 닫는다
using Dosirak.Interaction;
using UnityEngine;

namespace Dosirak.Cooking
{
    public class FryerValve : MonoBehaviour, IInteractable
    {
        [SerializeField] private FryerOil oil;

        public string UseLabel => oil.ValveLabel;

        public void Use() => oil.ToggleValve();
    }
}
